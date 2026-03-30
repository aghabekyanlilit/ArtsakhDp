import {
  AfterViewInit,
  Component,
  computed,
  ElementRef,
  HostListener,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { MessageComponent } from '../../../shared/chat/message/message.component';
import { catchError, finalize, tap } from 'rxjs/operators';
import { combineLatest, EMPTY, Subject, Subscription, takeUntil } from 'rxjs';
import {
  ChatMessageResponse,
  ConversationMessagesClient,
  ConversationsClient,
  ConversationResponse,
  MarkAsReadCommand,
  PersonNamePhotoResponse,
  SendMessageCommand,
  UserConversationStatus,
  UsersClient,
} from '../../../web-api-client';
import { LanguageSupportService } from '../../../core/services/language-support.service';
import { MatFormFieldModule } from '@angular/material/form-field';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { MatSelectionList } from '@angular/material/list';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatInput } from '@angular/material/input';
import { MatButtonModule, MatMiniFabButton } from '@angular/material/button';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { PeopleService } from '../../people/people.service';
import { UnreadMessagesService } from '../../../core/services/unread-messages.service';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { NgIf } from '@angular/common';
import { AppConstants } from 'src/app/core/constants/app.constants';

@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [
    MatIconModule,
    MatButtonModule,
    MessageComponent,
    MatFormFieldModule,
    MatInput,
    MatMiniFabButton,
    ReactiveFormsModule,
    FormsModule,
    TranslatePipe,
    LoaderComponent,
    MatProgressSpinner,
    NgIf,
    MatDividerModule,
  ],
  templateUrl: './chat.component.html',
  styleUrl: './chat.component.css',
})
export class ChatComponent implements OnInit, AfterViewInit, OnDestroy {
  #route = inject(ActivatedRoute);
  #router = inject(Router);
  #user = inject(UsersClient);
  #conversationMessagesService = inject(ConversationMessagesClient);
  #language = inject(LanguageSupportService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #peopleService = inject(PeopleService);
  #fb = inject(FormBuilder);
  #unreadService = inject(UnreadMessagesService);
  #conversationsService = inject(ConversationsClient);

  private _onDestroy = new Subject<void>();

  private user$ = computed(() => this.#user.users_GetUserInfo(this.#language.currentLanguageEnum));

  readonly error = signal<boolean>(false);
  protected readonly isLoading = signal(true);
  user = toSignal(this.user$(), { initialValue: null });
  startingScrollHeight = signal<number>(0);
  hasNextPage = signal<boolean>(false);
  conversationId = signal<string>(null);
  conversation = signal<ConversationResponse>(null);
  messages = signal<ChatMessageResponse[]>([]);
  personNameAndPhoto = signal<PersonNamePhotoResponse>(null);
  receiptId = signal<string>(null);
  isSubmitting = signal<boolean>(false);
  private drafts = new Map<string, string>();
  private messagesSub?: Subscription;

  @ViewChild('chatBody') chatBody!: ElementRef;
  @ViewChild('messageInput') messageInput!: ElementRef<HTMLTextAreaElement>;
  @ViewChild('conversationsList') conversationsList: MatSelectionList;

  formGroup: FormGroup;
  pageNumber = 1;
  pageSize = 10;

  ngOnInit() {
    this.buildForm();
    this.conversationId.set(null);

    combineLatest([this.#route.paramMap, this.#route.queryParams])
      .pipe(takeUntil(this._onDestroy))
      .subscribe(([params, queryParams]) => {
        const conversationParam = queryParams?.conversation;
        const queryUserId = queryParams?.userId;
        const queryPersonId = queryParams?.personId;

        // Reset metadata signals only if the target user has actually changed.
        // This prevents the header name from "disappearing" or reverting 
        // when transitioning from isNewChat=true to a real conversation.
        if (this.receiptId() !== queryUserId) {
          this.conversation.set(null);
          this.personNameAndPhoto.set(null);
          this.receiptId.set(queryUserId);
        }

        // Save draft for previous chat before switching
        const currentDraftKey = this.conversationId() || this.receiptId();
        if (currentDraftKey) {
          this.drafts.set(currentDraftKey, this.formGroup.get('body')?.value || '');
        }

        if (conversationParam) {
          const convData = JSON.parse(conversationParam);
          this.conversation.set(convData);
        } else if (queryUserId) {
          this.getPersonData(queryUserId, queryPersonId);
        }

        const newId = params.get('id') === 'null' ? null : params.get('id');
        const oldId = this.conversationId();

        this.conversationId.set(newId);
        this.messages.set([]);
        this.#unreadService.emitEvent(newId);
        this.pageNumber = 1;

        if (newId && newId !== AppConstants.GuidEmpty) {
          this.getMessages(newId);
          this.markAsRead();
        } else {
          this.isLoading.set(false);
          this.messages.set([]);
        }

        // Always fetch person data to ensure localized name is shown in the header
        this.getPersonData(queryUserId, queryPersonId);

        // Restore draft for new chat
        const newDraftKey = newId || this.receiptId();
        if (newDraftKey) {
          this.formGroup.get('body')?.setValue(this.drafts.get(newDraftKey) || '');
        } else {
          this.formGroup.get('body')?.setValue('');
        }
      });

    this.#unreadService.receiveMessage$.pipe(takeUntil(this._onDestroy)).subscribe((msg: any) => {
      console.log('received', msg);
      // prevent duplicates if needed
      const isEmptyGuid = this.conversationId() === AppConstants.GuidEmpty;
      if (
        (this.conversationId() === null || isEmptyGuid) &&
        this.#route.snapshot.queryParams.isNewChat &&
        (this.#route.snapshot.queryParams.userId === msg?.participant?.userId ||
          this.user()?.id === msg?.message?.senderId)
      ) {
        this.conversationId.set(msg.conversationId);
      }

      if (msg.conversationId === this.conversationId()) {
        this.markAsRead();
        this.#unreadService.emitEvent(this.conversationId());

        this.messages.update((list) => {
          if (list.some((m) => m.id === msg.message.id)) return list;
          return [...list, msg.message];
        });
        setTimeout(() => {
          this.keepScrollAtBottom();
        });
      }
    });

    this.#translate.onLangChange.pipe(takeUntil(this._onDestroy)).subscribe(() => {
      const id = this.conversationId();
      if (id && id !== AppConstants.GuidEmpty) {
        // Re-fetch messages to ensure system messages are translated
        this.getMessages(id);
      } else {
        const queryParams = this.#route.snapshot.queryParams;
        this.getPersonData(queryParams?.userId, queryParams?.personId);
      }
    });
  }

  ngOnDestroy() {
    this.messagesSub?.unsubscribe();
    this.conversationId.set(null);
  }

  markAsRead() {
    let cmd = new MarkAsReadCommand();
    cmd.conversationId = this.conversationId();
    this.#conversationMessagesService
      .conversationMessages_MarkAsRead(cmd)
      .pipe(
        takeUntil(this._onDestroy),
        tap(() => this.#unreadService.reload()),
        catchError((_) => {
          return EMPTY;
        }),
      )
      .subscribe();
  }

  ngAfterViewInit() {
    // wait one tick to be 100% safe
    setTimeout(() => {
      this.keepScrollAtBottom();
    });
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      body: [''],
    });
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
    const convId =
      conversationId && conversationId !== AppConstants.GuidEmpty ? conversationId : null;

    this.messagesSub?.unsubscribe();
    this.isLoading.set(true);
    this.messagesSub = this.#conversationMessagesService
      .conversationMessages_GetMessages(
        convId,
        this.#language.currentLanguageEnum,
        null,
        this.pageNumber,
        this.pageSize,
      )
      .pipe(
        tap((data) => {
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
            this.isLoading.set(false);
            this.focusInput();
          });
        }),
        finalize(() => this.isLoading.set(false)),
        catchError((_) => {
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  sendMessage() {
    if (
      this.isSubmitting() ||
      this.conversation()?.participant?.status === UserConversationStatus.Merged
    ) {
      return;
    }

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
    cmd.conversationId =
      this.conversationId() && this.conversationId() !== AppConstants.GuidEmpty
        ? this.conversationId()
        : null;
    cmd.recipientId = this.conversation()
      ? this.conversation().participant.userId
      : this.receiptId();

    this.#conversationMessagesService
      .conversationMessages_SendMessage(cmd)
      .pipe(
        takeUntil(this._onDestroy),
        tap((res: any) => {
          const msg = res.value || res;

          if (msg && msg.id) {
            // Add to our message list optimistically
            this.messages.update((list) => {
              if (list.some((m) => m.id === msg.id)) return list;
              return [...list, msg];
            });
          }

          if (
            msg &&
            msg.conversationId &&
            (!this.conversationId() || this.conversationId() === AppConstants.GuidEmpty)
          ) {
            this.conversationId.set(msg.conversationId);
            this.#router.navigate(['../', msg.conversationId], {
              relativeTo: this.#route,
              queryParamsHandling: 'merge',
            });
          }
          this.formGroup.reset();

          if (this.messageInput?.nativeElement) {
            this.messageInput.nativeElement.style.height = 'auto';
          }

          const draftKey = this.conversationId() || this.receiptId();
          if (draftKey) {
            this.drafts.delete(draftKey);
          }
          this.isSubmitting.set(false);
          setTimeout(() => this.keepScrollAtBottom());
        }),
        catchError((x) => {
          this.isSubmitting.set(false);
          if (x.status !== 0 && !x.errors)
            this.#snackbar.error(
              x.message || this.#translate.instant('messages.sendingMessageFailed'),
            );
          return EMPTY;
        }),
      )
      .subscribe();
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

  getPersonData(userId?: string, personId?: string) {
    const id = personId || userId || this.receiptId();
    if (!id) return;

    this.#peopleService
      .getPersonNameAndPhoto(id, this.#language.currentLanguageEnum)
      .pipe(
        takeUntil(this._onDestroy),
        tap((data) => {
          this.personNameAndPhoto.set(data);
        }),
        catchError(() => EMPTY),
      )
      .subscribe();
  }

  private focusInput() {
    setTimeout(() => {
      if (this.messageInput?.nativeElement) {
        this.messageInput.nativeElement.focus();
      }
    });
  }

  isDifferentDay(date1: Date | string | undefined, date2: Date | string | undefined): boolean {
    if (!date1) return true;
    if (!date2) return true;
    const d1 = new Date(date1);
    const d2 = new Date(date2);
    return (
      d1.getFullYear() !== d2.getFullYear() ||
      d1.getMonth() !== d2.getMonth() ||
      d1.getDate() !== d2.getDate()
    );
  }

  getDividerTitle(date: Date | string): string {
    const d = new Date(date);

    return new Intl.DateTimeFormat(this.#language.localeMappingValue, {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
    }).format(d);
  }

  protected readonly UserConversationStatus = UserConversationStatus;
}
