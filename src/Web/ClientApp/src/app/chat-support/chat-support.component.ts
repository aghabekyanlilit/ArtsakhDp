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
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MessageComponent} from "../shared/chat/message/message.component";
import {NgForOf, NgIf} from "@angular/common";
import {MatMiniFabButton} from "@angular/material/button";
import {catchError, finalize, tap} from "rxjs/operators";
import {EMPTY, shareReplay, Subject, takeUntil} from "rxjs";
import {
  ChatMessageResponse,
  ConversationMessagesClient,
  ConversationsClient,
  MarkAsReadCommand,
  SendMessageCommand
} from "../web-api-client";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {SnackbarService} from "../core/services/snackbar.service";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import {UsersClient} from "../auth-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {MatProgressSpinner} from "@angular/material/progress-spinner";
import {LoaderComponent} from "../shared/loader/loader.component";
import {HubService} from "../core/services/hub.service";
import {UnreadMessagesService} from "../core/services/unread-messages.service";

@Component({
  selector: 'app-chat-support',
  standalone: true,
  imports: [
    MatFormFieldModule, MatInput, MatIcon, MessageComponent, NgForOf, MatMiniFabButton, ReactiveFormsModule, MatProgressSpinner, NgIf, LoaderComponent, TranslatePipe
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css'
})
export class ChatSupportComponent implements OnInit, AfterViewInit, OnDestroy {

  #language = inject(LanguageSupportService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #conversationsService = inject(ConversationsClient);
  #conversationMessagesService = inject(ConversationMessagesClient);
  #user = inject(UsersClient);
  #hub = inject(HubService);
  #unreadService = inject(UnreadMessagesService);

  messages = signal<ChatMessageResponse[] | []>([]);
  conversationId = signal<string | null>(null);
  isSubmitting = signal<boolean>(false);

  pageNumber = 1;
  pageSize = 10;

  readonly loading = signal<boolean>(true);
  readonly error = signal<boolean>(false);
  startingScrollHeight = signal<number>(0);
  hasNextPage = signal<boolean>(false);


  @ViewChild('chatBody') chatBody!: ElementRef;

  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  private _onDestroy = new Subject<void>();
  private user$ = computed(() =>
    this.#user.users_GetUserInfo(this.#language.currentLanguageEnum)
  );
  user = toSignal(this.user$(), {initialValue: null});
  private receiveMessage$ = this.#hub.listenToEvent$('ReceiveMessage').pipe(
    shareReplay({bufferSize: 1, refCount: true})
  );

  ngOnInit() {
    this.getSupportConversationId();
    this.buildForm();
    this.getMessages();

    this.receiveMessage$
      //.pipe(takeUntil(this._onDestroy))
      //.pipe(takeUntilDestroyed())
      .subscribe((msg: any) => {
        console.log('client received', msg);
        // prevent duplicates if needed
        //if (msg.conversationId !== this.conversationId()) return;

        //this.conversationId.set(msg.conversationId);
        this.messages.update(list =>
          [...list, msg.message]
        );

        if (msg.conversationId === this.conversationId()) {
          this.markAsRead();
        }

        setTimeout(() => {
          this.keepScrollAtBottom();
        });
      });
  }

  ngAfterViewInit() {
    // wait one tick to be 100% safe
    setTimeout(() => {
      this.keepScrollAtBottom();
    });
  }

  ngOnDestroy() {
    this.conversationId.set(null);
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

  getSupportConversationId() {
    this.#conversationsService.conversations_GetSupportConversationId().pipe(
      takeUntil(this._onDestroy),
      tap(conversationId => {
          this.conversationId.set(conversationId);
          this.markAsRead();
        }
      ),
      catchError(_ => {
        this.error.set(true);
        return EMPTY;
      })
    ).subscribe();
  }

  getMessages() {
    this.#conversationMessagesService.conversationMessages_GetAllSupportMessages(this.pageNumber, this.pageSize)
      .pipe(
        //map(response => response.items),
        tap(data => {
          this.hasNextPage.set(data.hasNextPage);
          //this.messages.set(data.items.reverse());
          const olderMessages = data.items.reverse();
          const currentMessages = this.messages();

          // prepend older messages
          this.messages.set([...olderMessages, ...currentMessages]);

          setTimeout(() => {
            this.keepScrollAtBottom();

            // Use a timeout to wait for Angular to render new messages
            const newScrollHeight = this.chatBody?.nativeElement?.scrollHeight;
            // Restore scroll position
            this.chatBody?.nativeElement?.scrollTo(0, newScrollHeight - this.startingScrollHeight());
            this.loading.set(false);
          });
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

  @HostListener('scroll', ['$event']) onScroll(event: any) {
    // Check if the user has scrolled to the top
    if (event.target.scrollTop === 0 && !this.loading() && this.hasNextPage()) {

      this.loading.set(true);
      this.startingScrollHeight.set(event.target.scrollHeight);

      this.pageNumber++;
      this.getMessages();
    }
  }

  markAsRead() {
    let cmd = new MarkAsReadCommand();
    cmd.conversationId = this.conversationId();
    this.#conversationMessagesService.conversationMessages_MarkAsRead(cmd).pipe(
      takeUntil(this._onDestroy),
      tap(() => {
      this.#unreadService.reload();
      }),
      catchError(_ => {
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

    let cmd = new SendMessageCommand();
    cmd.body = trimmed;
    cmd.conversationId = this.conversationId();
    cmd.recipientId = null;

    this.#conversationMessagesService.conversationMessages_SendMessage(cmd).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.formGroup.reset();
        this.isSubmitting.set(false);
      }),
      catchError(x => {
        if (!x.errors)
          this.#snackbar.error(x.message || this.#translate.instant('messages.sendingMessageFailed'));
        return EMPTY
      })
    ).subscribe();
  }

}
