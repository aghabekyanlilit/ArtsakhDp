import {
  AfterViewInit,
  Component,
  computed,
  ElementRef,
  HostListener,
  inject, OnDestroy,
  OnInit,
  signal,
  ViewChild
} from '@angular/core';
import {ActivatedRoute} from "@angular/router";
import {MatIconModule} from "@angular/material/icon";
import {MessageComponent} from "../../../shared/chat/message/message.component";
import {catchError, finalize, tap} from "rxjs/operators";
import {EMPTY, shareReplay, Subject, takeUntil} from "rxjs";
import {
  ChatMessageResponse, ConversationResponse,
  ConversationsClient, MarkAsReadCommand, PersonNamePhotoResponse, SendMessageCommand
} from "../../../web-api-client";
import {LanguageSupportService} from "../../../core/services/language-support.service";
import {MatFormFieldModule} from "@angular/material/form-field";
import {toSignal} from "@angular/core/rxjs-interop";
import {UsersClient} from "../../../auth-api-client";
import {HubService} from "../../../core/services/hub.service";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {SnackbarService} from "../../../core/services/snackbar.service";
import {MatSelectionList} from "@angular/material/list";
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatInput} from "@angular/material/input";
import {MatButtonModule, MatMiniFabButton} from "@angular/material/button";
import {LoaderComponent} from "../../../shared/loader/loader.component";
import {PeopleService} from "../../people/people.service";
import {UnreadMessagesService} from "../../../core/services/unread-messages.service";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {NgIf} from "@angular/common";

@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [MatIconModule, MatButtonModule, MessageComponent, MatFormFieldModule, MatInput, MatMiniFabButton,
    ReactiveFormsModule,
    FormsModule, TranslatePipe, LoaderComponent, MatProgressSpinner, NgIf],
  templateUrl: './chat.component.html',
  styleUrl: './chat.component.css'
})
export class ChatComponent implements OnInit, AfterViewInit, OnDestroy {

  #route = inject(ActivatedRoute);
  #user = inject(UsersClient);
  #conversationsService = inject(ConversationsClient);
  #language = inject(LanguageSupportService);
  #hub = inject(HubService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #peopleService = inject(PeopleService);
  #fb = inject(FormBuilder);
  #unreadService = inject(UnreadMessagesService);

  private _onDestroy = new Subject<void>();

  private user$ = computed(() =>
    this.#user.users_GetUserInfo(this.#language.currentLanguageEnum)
  );
  private receiveMessage$ = this.#hub.listenToEvent$('ReceiveMessage').pipe(
    shareReplay({bufferSize: 1, refCount: true})
  );

  readonly error = signal<boolean>(false);
  protected readonly isLoading = signal(true);
  user = toSignal(this.user$(), {initialValue: null});
  startingScrollHeight = signal<number>(0);
  hasNextPage = signal<boolean>(false);
  conversationId = signal<string>(null);
  conversation = signal<ConversationResponse>(null);
  messages = signal<ChatMessageResponse[] | []>([]);
  personNameAndPhoto = signal<PersonNamePhotoResponse>(null);
  receiptId = signal<string>(null);
  isSubmitting = signal<boolean>(false);

  @ViewChild('chatBody') chatBody!: ElementRef;
  @ViewChild('conversationsList') conversationsList: MatSelectionList;

  formGroup: FormGroup;
  pageNumber = 1;
  pageSize = 10;

  ngOnInit() {

    this.buildForm();
    this.conversationId.set(null);

    this.#route.paramMap.subscribe(params => {
      const conversationParam = this.#route.snapshot.queryParams?.conversation;

      if (conversationParam) {
        this.conversation.set(
          conversationParam ? JSON.parse(conversationParam) : null
        );
      } else {
        this.getPersonData();
        this.receiptId.set(this.#route.snapshot.queryParams.userId);
      }

      this.messages.set([]);
      this.#unreadService.emitEvent(params.get('id'));

      this.pageNumber = 1;
      this.conversationId.set(params.get('id'));
      this.getMessages(params.get('id'));

      if (this.conversationId() !== 'null') {
        console.log('mark as read 1:')
        this.markAsRead();
      }
    });

    this.receiveMessage$
      .pipe(takeUntil(this._onDestroy))
      .subscribe((msg: any) => {
        console.log('received', msg);
        // prevent duplicates if needed
        if (this.conversationId() === 'null' && this.#route.snapshot.queryParams.isNewChat
        && (this.#route.snapshot.queryParams.userId === msg?.participant?.userId
          || this.user()?.id === msg?.message?.senderId)) {
          console.log('new chat works');
          this.conversationId.set(msg.conversationId);
          //this.#unreadService.increment();
        }

        if (msg.conversationId === this.conversationId()) {
          console.log('mark as read 2:')
          this.markAsRead();
          this.#unreadService.emitEvent(this.conversationId());

          this.messages.update(list => [...list, msg.message]);
          setTimeout(() => {
            this.keepScrollAtBottom();
          })
        }

      });
  }

  ngOnDestroy() {
    this.conversationId.set(null);
  }
  markAsRead() {
    let cmd = new MarkAsReadCommand();
    cmd.conversationId = this.conversationId();
    this.#conversationsService.conversations_MarkAsRead(cmd).subscribe();
  }

  ngAfterViewInit() {
    // wait one tick to be 100% safe
    setTimeout(() => {
      this.keepScrollAtBottom();
    });
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      body: ['']
    })
  }

  onInput(event: Event) {
    this.autoResize(event);
    this.keepScrollAtBottom();
  }

  keepScrollAtBottom() {
    if (this.chatBody) {
      const el = this.chatBody.nativeElement;
      el.scrollTop = el.scrollHeight;
    }
  }

  autoResize(event: Event) {
    const textarea = event.target as HTMLTextAreaElement;
    textarea.style.height = 'auto';
    textarea.style.height = textarea.scrollHeight + 'px';
  }

  getMessages(conversationId: string) {
    this.#conversationsService.conversations_GetMessages(conversationId, this.#language.currentLanguageEnum, this.pageNumber, this.pageSize)
      .pipe(
        tap(data => {
          this.hasNextPage.set(data.hasNextPage);

          const olderMessages = data.items.reverse();
          const currentMessages = this.messages();

          // prepend older messages
          this.messages.set([...olderMessages, ...currentMessages]);

          setTimeout(() => {
            this.keepScrollAtBottom();

            // Use a timeout to wait for Angular to render new messages
            const newScrollHeight = this.chatBody.nativeElement.scrollHeight;
            // Restore scroll position
            this.chatBody.nativeElement.scrollTo(0, newScrollHeight - this.startingScrollHeight());
            //this.isLoading.set(false);
          });
        }),
        finalize(() => this.isLoading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

  sendMessage() {
    this.isSubmitting.set(true);

    const bodyControl = this.formGroup.get('body');
    // normalize input
    const trimmed = bodyControl?.value?.trim() ?? '';
    bodyControl?.setValue(trimmed, { emitEvent: false });

    if (this.formGroup.invalid || !trimmed) {
      this.formGroup.markAllAsTouched();
      this.isSubmitting.set(false);
      return;
    }

    let cmd =  new SendMessageCommand();
    cmd.body = trimmed;
    cmd.conversationId = this.conversationId() === 'null' ? null : this.conversationId();
    cmd.recipientId = this.conversation() ?
      this.conversation().participant.userId : this.receiptId();

    this.#conversationsService.conversations_SendMessage(cmd).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.formGroup.reset();
        this.isSubmitting.set(false);
        //this.#hub.listenToEvent$('ReceiveMessage');
      }),
      catchError(x => {
        if (!x.errors)
          this.#snackbar.error(x.message || this.#translate.instant('messages.sendingMessageFailed'));
        return EMPTY
      })
    ).subscribe();
  }

  @HostListener('scroll', ['$event']) onScroll(event: any) {
    // Check if the user has scrolled to the top
    if (event.target.scrollTop === 0 && !this.isLoading() && this.hasNextPage()) {
      this.isLoading.set(true);
      this.startingScrollHeight.set(event.target.scrollHeight);

      this.pageNumber++;
      this.getMessages(this.conversationId());
    }
  }

  getPersonData() {
    this.#peopleService.getPersonNameAndPhoto(this.#route.snapshot.queryParams?.personId, this.#language.currentLanguageEnum).pipe(
      takeUntil(this._onDestroy),
      tap(data => {
        this.personNameAndPhoto.set(data);
      }),
      catchError(x => {
        return EMPTY
      })
    ).subscribe();
  }
}
