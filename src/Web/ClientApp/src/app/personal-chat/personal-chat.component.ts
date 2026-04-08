import {
  Component,
  computed,
  DestroyRef,
  HostListener,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { ChatWindowComponent } from '../shared/chat/chat-window/chat-window.component';
import { CreateGroupDialogComponent } from './create-group-dialog/create-group-dialog.component';
import { GroupSettingsDialogComponent } from './group-settings-dialog/group-settings-dialog.component';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';
import {
  ChatMessageResponse,
  ConversationMessagesClient,
  ConversationParticipantsClient,
  ConversationResponse,
  ConversationsClient,
  MarkAsReadCommand,
  SendMessageCommand,
  ConversationUsersClient,
  BlockUserCommand,
  UnblockUserCommand,
  UsersClient,
  ConversationType,
  DeleteConversationCommand,
} from '../web-api-client';
import { catchError, filter, finalize, map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, EMPTY, merge, shareReplay, Subject, Subscription, takeUntil } from 'rxjs';
import { LanguageSupportService } from '../core/services/language-support.service';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { LoaderComponent } from '../shared/loader/loader.component';
import { HubService } from '../core/services/hub.service';
import { UnreadMessagesService } from '../core/services/unread-messages.service';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { SnackbarService } from '../core/services/snackbar.service';
import { ChatSystemMessagePipe } from '../shared/chat/pipes/chat-system-message.pipe';
import { ChatTranslationService } from '../shared/chat/services/chat-translation.service';
import { MatTooltip } from '@angular/material/tooltip';
import { AppConstants } from '../core/constants/app.constants';

@Component({
  selector: 'app-personal-chat',
  standalone: true,
  imports: [
    CommonModule,
    MatIconModule,
    FormsModule,
    ReactiveFormsModule,
    MatButtonModule,
    ChatWindowComponent,
    LoaderComponent,
    TranslatePipe,
    MatTooltip,
    ChatSystemMessagePipe,
  ],
  templateUrl: './personal-chat.component.html',
  styleUrl: './personal-chat.component.scss',
})
export class PersonalChatComponent implements OnInit, OnDestroy {
  #activatedRoute = inject(ActivatedRoute);
  #router = inject(Router);
  #conversationParticipantsClient = inject(ConversationParticipantsClient);
  #conversationsClient = inject(ConversationsClient);
  #conversationMessagesClient = inject(ConversationMessagesClient);
  #conversationUsersClient = inject(ConversationUsersClient);
  #language = inject(LanguageSupportService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #hub = inject(HubService);
  #unreadService = inject(UnreadMessagesService);
  #destroyRef = inject(DestroyRef);
  #user = inject(UsersClient);
  #dialog = inject(MatDialog);
  #chatTranslationService = inject(ChatTranslationService);

  @ViewChild('chatWindow') chatWindow!: ChatWindowComponent;

  // Pagination for conversations list
  pageNumberConversations = 1;
  pageSizeConversations = 15;
  loadingConversations = signal<boolean>(true);
  hasNextPageConversations = signal<boolean>(false);

  // Pagination for messages
  pageNumberMessages = 1;
  pageSizeMessages = 15;
  loadingMessages = signal<boolean>(false);
  hasNextPageMessages = signal<boolean>(false);

  // Global state
  error = signal<boolean>(false);
  isSubmitting = signal<boolean>(false);

  supportConversationId = signal<string | null>(null);

  // "activeConversationId" indicates the currently opened chat by conversation ID
  // If we open a chat with a user that doesn't have a conversation yet, this will be null
  activeConversationId = signal<string | null>(null);

  // "activeRecipientId" indicates the user we are chatting with (if it's a 1-on-1)
  activeRecipientId = signal<string | null>(null);

  // Active Chat details for UI
  activeChatTitle = signal<string>('');
  activeChatAvatarUrl = signal<string | null>(null);
  activeChatParticipantCount = signal<number>(0);
  isActiveChatAdmin = signal<boolean>(false);
  isActiveChatLeft = signal<boolean>(false);
  isActiveChatGroup = signal<boolean>(false);
  supportConversationFull = signal<ConversationResponse | null>(null);
  isNewSupportChat = signal<boolean>(false);

  // Data
  conversations = signal<ConversationResponse[]>([]);
  messages = signal<ChatMessageResponse[]>([]);

  // Search
  searchCtrl = new FormControl('');
  searchResults = signal<ConversationResponse[]>([]);
  isSearchMode = signal(false);
  searchInProgress = signal(false);

  private messagesSub?: Subscription;

  @HostListener('document:keydown.escape', ['$event'])
  onKeydownHandler(event: KeyboardEvent) {
    if (this.activeConversationId() || this.activeRecipientId() || this.isNewSupportChat()) {
      this.backToList();
    }
  }

  private _onDestroy = new Subject<void>();

  private user$ = computed(() => this.#user.users_GetUserInfo(this.#language.currentLanguageEnum));
  currentUser = toSignal(this.user$(), { initialValue: null });

  get currentUserId(): string | null {
    return this.currentUser()?.id || null;
  }

  private receiveMessage$ = this.#hub
    .listenToEvent$('ReceiveMessage')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  private receiveConversationUpdate$ = this.#hub
    .listenToEvent$('ReceiveConversationUpdate')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  private receiveConversationDeleted$ = this.#hub
    .listenToEvent$('ReceiveConversationDeleted')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  private receiveGroupBlocked$ = this.#hub
    .listenToEvent$('ReceiveGroupBlocked')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  private receiveGroupUnblocked$ = this.#hub
    .listenToEvent$('ReceiveGroupUnblocked')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  ngOnInit() {
    this.getSupportConversationId();
    this.getConversations();

    // Setup Search
    const searchTrigger$ = merge(
      this.searchCtrl.valueChanges.pipe(debounceTime(300)),
      this.#translate.onLangChange.pipe(map(() => this.searchCtrl.value)),
    );
    searchTrigger$
      .pipe(
        map((v) => v?.trim() ?? ''),
        tap((v) => {
          if (!v) {
            this.searchResults.set([]);
            this.isSearchMode.set(false);
          } else {
            this.isSearchMode.set(true);
          }
        }),
        filter((v) => v.length > 0),
        tap(() => this.searchInProgress.set(true)),
        switchMap((v) =>
          this.#conversationsClient
            .conversations_GetConversationWithUser(v, this.#language.currentLanguageEnum)
            .pipe(finalize(() => this.searchInProgress.set(false))),
        ),
        takeUntilDestroyed(this.#destroyRef),
      )
      .subscribe((results) => {
        this.searchResults.set(results);
      });

    // Handle group blocking
    this.receiveGroupBlocked$.pipe(takeUntilDestroyed(this.#destroyRef)).subscribe((id: string) => {
      this.conversations.update((list) =>
        list.map((c) =>
          c.id === id
            ? (Object.assign({}, c, { status: 2, isBlocked: true }) as ConversationResponse)
            : c,
        ),
      );
    });

    this.receiveGroupUnblocked$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((id: string) => {
        this.conversations.update((list) =>
          list.map((c) =>
            c.id === id
              ? (Object.assign({}, c, { status: 1, isBlocked: false }) as ConversationResponse)
              : c,
          ),
        );
      });

    // Handle incoming messages
    this.receiveMessage$.pipe(takeUntilDestroyed(this.#destroyRef)).subscribe((msg: any) => {
      const isSupportMessage = msg.message?.isEmployee === true;

      if (isSupportMessage) {
        if (!this.supportConversationId()) {
          this.supportConversationId.set(msg.conversationId);
        }

        // If the user was in "New Support Chat" mode, transition to the real conversation
        if (this.isNewSupportChat()) {
          this.activeConversationId.set(msg.conversationId);
          this.isNewSupportChat.set(false);
          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
            queryParams: { conversationId: msg.conversationId },
            queryParamsHandling: 'merge',
          });
        }

        // Update support chat preview in the sidebar
        this.supportConversationFull.update((curr) => {
          const isActive = this.activeConversationId() === msg.conversationId;
          const newUnreadCount = isActive ? 0 : (curr?.unreadMessagesCount || 0) + 1;

          // Also increment global counter if not active
          if (!isActive) {
            this.#unreadService.unreadCount.update((v) => v + 1);
          }

          if (!curr) {
            return ConversationResponse.fromJS({
              id: msg.conversationId,
              lastMessage: msg.message,
              unreadMessagesCount: newUnreadCount,
              type: ConversationType.Support,
            });
          }

          return ConversationResponse.fromJS({
            ...curr,
            lastMessage: msg.message,
            unreadMessagesCount: newUnreadCount,
          });
        });
      }

      // ALWAYS parse system messages for ADD / REMOVE / LEFT to update main conversation list
      if (msg.message?.isSystemMessage && typeof msg.message.body === 'string') {
        const bodyStr = msg.message.body;
        try {
          const parsed = JSON.parse(bodyStr);
          if (
            parsed.key === 'SYS_MSG_USER_REMOVED' &&
            parsed.params?.targetId === this.currentUserId
          ) {
            this.conversations.update((list) =>
              list.map((c) =>
                c.id === msg.conversationId
                  ? (Object.assign({}, c, { isLeft: true }) as ConversationResponse)
                  : c,
              ),
            );
            if (this.activeConversationId() === msg.conversationId) {
              this.isActiveChatLeft.set(true);
            }
          } else if (
            parsed.key === 'SYS_MSG_USER_ADDED' &&
            parsed.params?.targetId === this.currentUserId
          ) {
            this.conversations.update((list) =>
              list.map((c) =>
                c.id === msg.conversationId
                  ? (Object.assign({}, c, { isLeft: false }) as ConversationResponse)
                  : c,
              ),
            );
            if (this.activeConversationId() === msg.conversationId) {
              this.isActiveChatLeft.set(false);
            }
          }
        } catch (e) {}
      }

      // If the message belongs to the active conversation
      const activeId = this.activeConversationId();
      if (activeId && String(msg.conversationId).toLowerCase() === activeId.toLowerCase()) {
        this.messages.update((list) => {
          // Robust duplicate check: compare by ID (case-insensitive)
          const messageId = String(msg.message.id).toLowerCase();
          if (list.some((m) => m && m.id && String(m.id).toLowerCase() === messageId)) return list;
          return [...list, msg.message];
        });
        this.markAsRead();
        setTimeout(() => {
          this.chatWindow?.scrollToBottom();
        });

        // Update participant count if a member was added, removed, or left
        if (msg.message.isSystemMessage && typeof msg.message.body === 'string') {
          const bodyStr = msg.message.body;

          if (
            bodyStr.includes('SYS_MSG_USER_ADDED') ||
            bodyStr.includes('SYS_MSG_USER_REMOVED') ||
            bodyStr.includes('SYS_MSG_USER_LEFT')
          ) {
            if (!this.isActiveChatLeft()) {
              this.fetchGroupParticipantCount(msg.conversationId);
            }
          }
        }
      }
    });

    // Handle conversation updates (Sidebar)
    this.receiveConversationUpdate$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((updatedConv: ConversationResponse) => {
        // Update support chat preview if it's the support chat
        if (
          updatedConv.id === this.supportConversationId() ||
          (updatedConv.type as any) === ConversationType.Support ||
          updatedConv.lastMessage?.isEmployee === true
        ) {
          // If we didn't have a support ID yet, set it now
          if (!this.supportConversationId()) {
            this.supportConversationId.set(updatedConv.id!);
          }

          const isActive = this.activeConversationId() === this.supportConversationId();

          // If the user was in "New Support Chat" mode, transition to the real conversation
          if (this.isNewSupportChat()) {
            this.activeConversationId.set(updatedConv.id!);
            this.isNewSupportChat.set(false);
            this.#router.navigate([], {
              relativeTo: this.#activatedRoute,
              queryParams: { conversationId: updatedConv.id },
              queryParamsHandling: 'merge',
            });
          }

          if (isActive) {
            if (updatedConv.unreadMessagesCount && updatedConv.unreadMessagesCount > 0) {
              this.#unreadService.unreadCount.update((v) =>
                Math.max(0, v - updatedConv.unreadMessagesCount!),
              );
            }
            this.supportConversationFull.set(
              ConversationResponse.fromJS({
                ...updatedConv,
                unreadMessagesCount: 0,
              }),
            );
          } else {
            this.supportConversationFull.update((curr) => {
              // Trust the server if it's higher, otherwise keep our local increment (might be more recent than server broadcast)
              const totalUnread = Math.max(
                curr?.unreadMessagesCount || 0,
                updatedConv.unreadMessagesCount || 0,
              );
              return ConversationResponse.fromJS({
                ...updatedConv,
                unreadMessagesCount: totalUnread,
              });
            });
          }
        }

        // Keep active chat UI synced with realtime title/avatar updates
        if (
          updatedConv.id === this.activeConversationId() &&
          updatedConv.id !== this.supportConversationId()
        ) {
          const currentConv = this.conversations().find((c) => c.id === updatedConv.id);
          this.activeChatTitle.set(
            this.getConversationTitle(updatedConv) ||
              this.getConversationTitle(currentConv as any) ||
              'Unknown',
          );

          const avatarUrl =
            updatedConv.type === 3
              ? updatedConv.groupPhoto?.copyPath || currentConv?.groupPhoto?.copyPath || null
              : updatedConv.participant?.profilePhoto?.copyPath ||
                currentConv?.participant?.profilePhoto?.copyPath ||
                null;

          this.activeChatAvatarUrl.set(avatarUrl);
        }

        // We do not show support chat in the regular list, it's pinned manually
        if (
          updatedConv.id === this.supportConversationId() ||
          (updatedConv.type as any) === ConversationType.Support ||
          updatedConv.lastMessage?.isEmployee === true ||
          (updatedConv.displayName === 'Support Chat' &&
            (updatedConv.type as any) === ConversationType.Support)
        )
          return;

        this.conversations.update((currentList) => {
          const index = currentList.findIndex((c) => c.id === updatedConv.id);

          if (index === -1) {
            return [updatedConv, ...currentList];
          }

          const conv = currentList[index];
          const totalUnread =
            (conv.unreadMessagesCount || 0) + (updatedConv.unreadMessagesCount || 0);
          const isActive = conv.id === this.activeConversationId();
          let finalConv: ConversationResponse;

          if (isActive) {
            if (updatedConv.unreadMessagesCount && updatedConv.unreadMessagesCount > 0) {
              this.#unreadService.unreadCount.update((v) => v - updatedConv.unreadMessagesCount!);
            }
            finalConv = {
              ...updatedConv,
              unreadMessagesCount: 0,
              isGroupAdmin: conv.isGroupAdmin,
              isLeft: conv.isLeft,
              groupPhoto: updatedConv.groupPhoto || conv.groupPhoto,
              participant: updatedConv.participant || conv.participant,
            } as ConversationResponse;
          } else {
            finalConv = {
              ...updatedConv,
              unreadMessagesCount: totalUnread,
              isGroupAdmin: conv.isGroupAdmin,
              isLeft: conv.isLeft,
              groupPhoto: updatedConv.groupPhoto || conv.groupPhoto,
              participant: updatedConv.participant || conv.participant,
            } as ConversationResponse;
          }

          // Move the updated conversation to the top
          const remainingList = currentList.filter((c) => c.id !== updatedConv.id);
          return [finalConv, ...remainingList];
        });
      });

    // Handle conversation deletion
    this.receiveConversationDeleted$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((deletedId: string) => {
        if (!deletedId) return;

        const activeId = this.activeConversationId();
        const supportId = this.supportConversationId();

        // If the active conversation was deleted, exit it
        if (activeId && String(deletedId).toLowerCase() === activeId.toLowerCase()) {
          this.backToList();
          this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
        }

        // Remove from the main list
        this.conversations.update((list) => {
          return list.filter((c) => String(c.id).toLowerCase() !== String(deletedId).toLowerCase());
        });

        // Handle support chat removal
        if (supportId && String(deletedId).toLowerCase() === supportId.toLowerCase()) {
          this.supportConversationId.set(null);
          this.supportConversationFull.set(null);
        }

        // Always reload unread count to be safe
        this.#unreadService.reload();
      });

    this.#activatedRoute.queryParams
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((params) => {
        const queryConvId = params['conversationId'];
        if (queryConvId && queryConvId !== this.activeConversationId()) {
          this.error.set(false);
          if (this.supportConversationId() && queryConvId === this.supportConversationId()) {
            this.selectSupportChat();
          } else {
            const conv = this.conversations().find((c) => c.id === queryConvId);
            if (conv) {
              this.selectConversation(conv);
            } else {
              this.activeConversationId.set(queryConvId);
              this.activeChatTitle.set('');
              this.activeChatAvatarUrl.set(null);
              this.isActiveChatAdmin.set(false);
              this.isActiveChatLeft.set(false);
              this.isActiveChatGroup.set(false);
              this.activeChatParticipantCount.set(0);
              this.messages.set([]);
              this.pageNumberMessages = 1;
              this.hasNextPageMessages.set(false);
              this.loadingMessages.set(true);
              this.loadMessages();
              this.markAsRead();
            }
          }
        } else if (!queryConvId && this.activeConversationId()) {
          this.activeConversationId.set(null);
          this.activeRecipientId.set(null);
          this.isNewSupportChat.set(false);
          this.isActiveChatAdmin.set(false);
        }
      });

    // Route data handling for openSupport: true
    if (
      this.#activatedRoute.snapshot.data['openSupport'] === true &&
      this.supportConversationId() &&
      !this.#activatedRoute.snapshot.queryParams['conversationId']
    ) {
      this.selectSupportChat();
    }

    this.#unreadService.event$.subscribe((data) => {
      const conv = this.conversations().find((x: any) => x.id === data);
      if (conv?.unreadMessagesCount) {
        const count = conv.unreadMessagesCount;
        conv.unreadMessagesCount = 0;
        this.#unreadService.unreadCount.update((value) => value - count);
      }
    });

    // Handle language shifts to force re-fetch of localized display names
    this.#translate.onLangChange.pipe(takeUntilDestroyed(this.#destroyRef)).subscribe(() => {
      this.pageNumberConversations = 1;
      this.conversations.set([]);
      this.loadingConversations.set(true);
      this.getConversations();
    });
  }

  ngOnDestroy() {
    this._onDestroy.next();
    this._onDestroy.complete();
    this.messagesSub?.unsubscribe();
    this.activeConversationId.set(null);
  }

  getConversationTitle(conv: ConversationResponse | undefined | null): string {
    if (!conv) return '';
    if (conv.type === ConversationType.Group) return conv.displayName || 'Unnamed Group';

    return this.#chatTranslationService.getTranslatedName(
      conv.displayNameTranslations,
      conv.displayName || conv.participant?.phoneNumber || 'Unknown',
    );
  }

  getSupportConversationId() {
    this.#conversationsClient
      .conversations_GetSupportConversationId()
      .pipe(
        takeUntil(this._onDestroy),
        tap((conversationId) => {
          this.supportConversationId.set(conversationId);

          const queryConvId = this.#activatedRoute.snapshot.queryParams['conversationId'];

          // Auto-open support if routed with data openSupport: true
          if (this.#activatedRoute.snapshot.data['openSupport'] === true && !queryConvId) {
            this.selectSupportChat();
          } else if (
            queryConvId &&
            queryConvId === conversationId &&
            queryConvId !== this.activeConversationId()
          ) {
            this.selectSupportChat();
          }
        }),
        catchError((_) => {
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  private conversationsSub: any;

  getConversations() {
    if (this.conversationsSub) {
      this.conversationsSub.unsubscribe();
    }

    this.conversationsSub = this.#conversationsClient
      .conversations_GetPaginated(
        this.#language.currentLanguageEnum,
        this.pageNumberConversations,
        this.pageSizeConversations,
      )
      .pipe(
        takeUntil(this._onDestroy),
        tap((data) => {
          console.log('conversations____________--');
          console.log(data);
          this.hasNextPageConversations.set(data.hasNextPage || false);

          const suppConv = (data.items || []).find((c) => c.id === this.supportConversationId());
          if (suppConv) {
            this.supportConversationFull.set(suppConv);
          }

          // Filter out support conversation from the general list
          const items = (data.items || []).filter(
            (c) =>
              c.id !== this.supportConversationId() &&
              (c.type as any) !== ConversationType.Support &&
              c.lastMessage?.isEmployee !== true,
          );

          if (this.pageNumberConversations === 1) {
            this.conversations.set(items);
          } else {
            this.conversations.update((list) => {
              const existingIds = new Set(list.map((c) => c.id));
              const newItems = items.filter((c) => !existingIds.has(c.id));
              return [...list, ...newItems];
            });
          }

          // Update active chat title if the conversation list just reloaded (e.g. from a language change)
          if (
            this.activeConversationId() &&
            this.activeConversationId() !== this.supportConversationId()
          ) {
            const currentActiveConv = this.conversations().find(
              (c) => c.id === this.activeConversationId(),
            );
            if (currentActiveConv) {
              this.activeChatTitle.set(this.getConversationTitle(currentActiveConv));
              const avatarUrl =
                currentActiveConv.type === 3
                  ? currentActiveConv.groupPhoto?.copyPath
                    ? `${currentActiveConv.groupPhoto.copyPath}?t=${new Date().getTime()}`
                    : null
                  : currentActiveConv.participant?.profilePhoto?.copyPath || null;
              this.activeChatAvatarUrl.set(avatarUrl);
              this.isActiveChatAdmin.set(currentActiveConv.isGroupAdmin || false);
              this.isActiveChatLeft.set(currentActiveConv.isLeft || false);
              this.isActiveChatGroup.set(currentActiveConv.type === 3);

              if (currentActiveConv.participant) {
                this.activeRecipientId.set(currentActiveConv.participant.userId || null);
              } else {
                this.activeRecipientId.set(null);
              }

              if (currentActiveConv.type === 3 && this.activeChatParticipantCount() === 0) {
                if (!currentActiveConv.isLeft) {
                  this.fetchGroupParticipantCount(currentActiveConv.id!);
                }
              }
            }
          }
        }),
        finalize(() => this.loadingConversations.set(false)),
        catchError((_) => {
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  onSidebarScrollEvent(event: any) {
    const el = event.target;
    const isNearBottom = el.scrollTop + el.clientHeight >= el.scrollHeight - 50;
    if (isNearBottom && !this.loadingConversations() && this.hasNextPageConversations()) {
      this.loadingConversations.set(true);
      this.pageNumberConversations++;
      this.getConversations();
    }
  }

  // selection logic
  selectSupportChat() {
    this.error.set(false);
    const suppId = this.supportConversationId();

    if (suppId) {
      this.#router.navigate([], {
        relativeTo: this.#activatedRoute,
        queryParams: { conversationId: suppId },
        queryParamsHandling: 'merge',
      });
    }

    this.activeConversationId.set(suppId);
    this.activeRecipientId.set(null);
    this.isNewSupportChat.set(!suppId);
    this.messages.set([]); // clear
    this.pageNumberMessages = 1;
    this.hasNextPageMessages.set(false);

    this.activeChatTitle.set('');
    this.activeChatAvatarUrl.set('assets/images/applogo.svg');
    this.isActiveChatAdmin.set(false);
    this.isActiveChatLeft.set(false);
    this.isActiveChatGroup.set(false);
    this.activeChatParticipantCount.set(0);

    if (suppId) {
      this.loadingMessages.set(true);
      this.loadSupportMessages();
      this.markAsRead();
      this.supportConversationFull.update((current) => {
        if (!current) return current;

        current.unreadMessagesCount = 0;
        return current;
      });
    } else {
      this.loadingMessages.set(false);
    }
  }

  selectConversation(conv: ConversationResponse) {
    this.error.set(false);
    this.isNewSupportChat.set(false);

    // Support chat click fallback
    if (conv.id === this.supportConversationId()) {
      this.isSearchMode.set(false);
      this.searchCtrl.setValue('', { emitEvent: false });
      this.selectSupportChat();
      return;
    }

    const convId = conv.id && conv.id !== AppConstants.GuidEmpty ? conv.id : null;

    // Explicitly clear search if we have a real conversation, or keep it open if it's a new user preview
    if (convId) {
      this.#router.navigate([], {
        relativeTo: this.#activatedRoute,
        queryParams: { conversationId: convId },
        queryParamsHandling: 'merge',
      });
      this.isSearchMode.set(false);
      this.searchCtrl.setValue('', { emitEvent: false });
    }
    this.activeConversationId.set(convId);
    this.activeChatTitle.set(this.getConversationTitle(conv));
    const avatarUrl =
      conv.type === 3
        ? conv.groupPhoto?.copyPath
          ? `${conv.groupPhoto.copyPath}?t=${new Date().getTime()}`
          : null
        : conv.participant?.profilePhoto?.copyPath || null;
    this.activeChatAvatarUrl.set(avatarUrl);
    this.isActiveChatAdmin.set(conv.isGroupAdmin || false);
    this.isActiveChatLeft.set(conv.isLeft || false);
    this.isActiveChatGroup.set(conv.type === 3);

    // If it's a person/user chat, participant should have an ID
    if (conv.participant) {
      this.activeRecipientId.set(conv.participant.userId || null);
    } else {
      this.activeRecipientId.set(null);
    }

    // clear unread
    if (conv.unreadMessagesCount && conv.unreadMessagesCount > 0) {
      this.#unreadService.unreadCount.update((v) => Math.max(0, v - conv.unreadMessagesCount!));
      this.conversations.update((list) =>
        list.map((c) => (c.id === conv.id ? Object.assign({}, c, { unreadMessagesCount: 0 }) : c)),
      );
    }

    this.messages.set([]); // clear
    this.pageNumberMessages = 1;
    this.hasNextPageMessages.set(false);
    this.activeChatParticipantCount.set(0);

    if (convId) {
      if (conv.type === 3) {
        // ConversationType.Group = 3
        console.log('this is group');
        if (!conv.isLeft) {
          this.fetchGroupParticipantCount(convId);
        }
      }

      this.loadingMessages.set(true);
      this.loadMessages();
      this.markAsRead();
    } else {
      // New chat. Wait for user to send the first message to create the conversation.
    }
  }

  fetchGroupParticipantCount(conversationId: string) {
    this.#conversationParticipantsClient
      .conversationParticipants_GetGroupParticipants(conversationId, undefined, 1, 999)
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((res) => {
        if (conversationId === this.activeConversationId()) {
          this.activeChatParticipantCount.set(res.items.length);
          const currentUserId = this.currentUserId;
          if (currentUserId && !res.items.some((p) => p.userId === currentUserId)) {
            this.isActiveChatLeft.set(true);
          } else if (currentUserId && res.items.some((p) => p.userId === currentUserId)) {
            this.isActiveChatLeft.set(false);
          }
        }
      });
  }

  clearSearch() {
    this.searchCtrl.setValue('', { emitEvent: true });
    this.searchResults.set([]);
    this.isSearchMode.set(false);
  }

  loadSupportMessages(previousScrollHeight?: number) {
    this.messagesSub?.unsubscribe();
    this.loadingMessages.set(true);
    this.messagesSub = this.#conversationMessagesClient
      .conversationMessages_GetAllSupportMessages(
        this.#language.currentLanguageEnum,
        this.pageNumberMessages,
        this.pageSizeMessages,
      )
      .pipe(
        tap((data) => {
          this.hasNextPageMessages.set(data.hasNextPage || false);
          const olderMessages = (data.items || []).reverse();
          this.messages.set([...olderMessages, ...this.messages()]);

          setTimeout(() => {
            if (previousScrollHeight !== undefined && this.chatWindow) {
              this.chatWindow.restoreScrollPosition(previousScrollHeight);
            } else if (this.chatWindow) {
              this.chatWindow.scrollToBottom();
            }
          });
        }),
        finalize(() => this.loadingMessages.set(false)),
        catchError((err) => {
          this.error.set(true);
          console.error('Chat error:', err);
          if (err.status === 401 || err.status === 403 || err.status === 404) {
            this.#router.navigate(['/chat-error']);
          }
          return EMPTY;
        }),
      )
      .subscribe();
  }

  loadMessages(previousScrollHeight?: number) {
    if (!this.activeConversationId()) return;

    this.messagesSub?.unsubscribe();
    this.loadingMessages.set(true);
    this.messagesSub = this.#conversationMessagesClient
      .conversationMessages_GetMessages(
        this.activeConversationId()!,
        this.#language.currentLanguageEnum,
        null,
        this.pageNumberMessages,
        this.pageSizeMessages,
      )
      .pipe(
        tap((data) => {
          this.hasNextPageMessages.set(data.hasNextPage || false);
          const olderMessages = (data.items || []).reverse();
          this.messages.set([...olderMessages, ...this.messages()]);

          setTimeout(() => {
            if (previousScrollHeight !== undefined && this.chatWindow) {
              this.chatWindow.restoreScrollPosition(previousScrollHeight);
            } else if (this.chatWindow) {
              this.chatWindow.scrollToBottom();
            }
          });
        }),
        finalize(() => this.loadingMessages.set(false)),
        catchError((err) => {
          this.error.set(true);
          console.error('Chat error:', err);
          if (err.status === 401 || err.status === 403 || err.status === 404) {
            this.#router.navigate(['/chat-error']);
          }
          return EMPTY;
        }),
      )
      .subscribe();
  }

  handleLoadMoreMessages(previousScrollHeight: number) {
    this.loadingMessages.set(true);
    this.pageNumberMessages++;

    if (this.activeConversationId() === this.supportConversationId()) {
      this.loadSupportMessages(previousScrollHeight);
    } else {
      this.loadMessages(previousScrollHeight);
    }
  }

  markAsRead() {
    if (!this.activeConversationId()) return;

    let cmd = new MarkAsReadCommand();
    cmd.conversationId = this.activeConversationId()!;
    this.#conversationMessagesClient
      .conversationMessages_MarkAsRead(cmd)
      .pipe(
        takeUntil(this._onDestroy),
        tap(() => {
          this.#unreadService.reload();
        }),
        catchError((_) => EMPTY),
      )
      .subscribe();
  }

  handleSendMessage(text: string) {
    if (!text || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    let cmd = new SendMessageCommand();
    cmd.body = text;

    // Use either conversationId if it exists, or recipientId if starting a new chat
    if (this.activeConversationId()) {
      cmd.conversationId = this.activeConversationId()!;
      cmd.recipientId = null;
    } else if (this.activeRecipientId()) {
      cmd.conversationId = null;
      cmd.recipientId = this.activeRecipientId()!;
    } else if (this.isNewSupportChat()) {
      cmd.conversationId = null;
      cmd.recipientId = null;
    }

    this.#conversationMessagesClient
      .conversationMessages_SendMessage(cmd)
      .pipe(
        takeUntil(this._onDestroy),
        tap((res: any) => {
          if (res.failed) {
            let msg = this.#translate.instant('supportChat.' + res.error.code);
            this.#snackbar.error(msg);
            this.isSubmitting.set(false);
            return;
          }

          this.isSubmitting.set(false);
          const msgResult = res.value || res;
          if (!msgResult || !msgResult.id) return;

          // Set active ID first if it was missing (new conversation)
          if (!this.activeConversationId() && msgResult.conversationId) {
            this.activeConversationId.set(msgResult.conversationId);

            if (this.isNewSupportChat()) {
              this.supportConversationId.set(msgResult.conversationId);
              this.isNewSupportChat.set(false);
            }

            this.#router.navigate([], {
              relativeTo: this.#activatedRoute,
              queryParams: { conversationId: msgResult.conversationId },
              queryParamsHandling: 'merge',
            });

            this.isSearchMode.set(false);
            this.searchCtrl.setValue('', { emitEvent: false });

            // Refresh conversations to get the newly created one
            this.pageNumberConversations = 1;
            this.conversations.set([]);
            this.getConversations();
          }

          // Add to our message list optimistically with robust duplicate check
          this.messages.update((list) => {
            const messageId = String(msgResult.id).toLowerCase();
            if (list.some((m) => m && m.id && String(m.id).toLowerCase() === messageId))
              return list;
            return [...list, msgResult];
          });

          setTimeout(() => this.chatWindow.scrollToBottom());
        }),
        catchError((x) => {
          this.isSubmitting.set(false);
          // status 0 means network/offline error handled by global interceptor
          if (x.status !== 0 && !x.errors)
            this.#snackbar.error(
              x.message || this.#translate.instant('messages.sendingMessageFailed'),
            );
          return EMPTY;
        }),
      )
      .subscribe();
  }

  backToList() {
    this.error.set(false);
    this.#router.navigate([], {
      relativeTo: this.#activatedRoute,
      queryParams: { conversationId: null },
      queryParamsHandling: 'merge',
    });
    this.activeConversationId.set(null);
    this.activeRecipientId.set(null);
    this.isNewSupportChat.set(false);
    this.isActiveChatAdmin.set(false);
  }

  get activeChatTitleI18nKey(): string {
    if (
      (this.activeConversationId() &&
        this.activeConversationId() === this.supportConversationId()) ||
      this.isNewSupportChat()
    ) {
      return 'supportChat.title';
    }
    return '';
  }

  openCreateGroupDialog() {
    const dialogRef = this.#dialog.open(CreateGroupDialogComponent, {
      width: '550px',
      panelClass: 'create-group-dialog-container',
      autoFocus: false,
      disableClose: true,
    });

    dialogRef.afterClosed().subscribe((result) => {
      if (result) {
        this.pageNumberConversations = 1;
        this.conversations.set([]);
        this.getConversations();
      }
    });
  }

  openGroupSettings() {
    const activeId = this.activeConversationId();
    if (!activeId) return;

    const activeConv = this.conversations().find((c) => c.id === activeId);
    if (!activeConv) return;
    console.log(activeConv);
    this.#dialog
      .open(GroupSettingsDialogComponent, {
        width: '550px',
        panelClass: 'group-settings-dialog-container',
        autoFocus: false,
        disableClose: true,
        data: {
          conversation: activeConv,
        },
      })
      .afterClosed()
      .subscribe((result) => {
        if (result === 'deleted' || result === 'left') {
          this.backToList();
          this.activeChatTitle.set('');
          this.activeChatAvatarUrl.set(null);
          this.isActiveChatAdmin.set(false);
          this.messages.set([]);
          this.pageNumberConversations = 1;
          this.conversations.set([]);
          this.getConversations();
        } else if (result) {
          this.pageNumberConversations = 1;
          this.conversations.set([]);
          this.getConversations();
        }
      });
  }

  isBlockedByMe(): boolean {
    const activeId = this.activeConversationId();
    if (!activeId) return false;
    const activeConv = this.conversations().find((c) => c.id === activeId);
    return activeConv?.participant?.isBlockedByMe || false;
  }

  isBlocked(): boolean {
    const activeId = this.activeConversationId();
    if (!activeId) return false;
    const activeConv = this.conversations().find((c) => c.id === activeId);
    return activeConv?.isBlocked || false;
  }

  toggleBlockUser() {
    const activeId = this.activeConversationId();
    if (!activeId) return;
    const activeConv = this.conversations().find((c) => c.id === activeId);
    const participantUserId = activeConv?.participant?.userId;
    if (!participantUserId) return;

    const isBlocking = !this.isBlockedByMe();
    const translationKey = isBlocking
      ? 'supportChat.confirmBlockUser'
      : 'supportChat.confirmUnblockUser';

    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(translationKey, {
      name: this.activeChatTitle(),
    });

    dialogRef.afterClosed().subscribe((res) => {
      if (!res) return;

      this.isSubmitting.set(true);

      if (!isBlocking) {
        const cmd = new UnblockUserCommand();
        cmd.userId = participantUserId;
        this.#conversationUsersClient
          .conversationUsers_UnblockUser(cmd)
          .pipe(
            takeUntilDestroyed(this.#destroyRef),
            tap(() => {
              this.isSubmitting.set(false);
              if (activeConv && activeConv.participant) {
                activeConv.participant.isBlockedByMe = false;
              }
            }),
            catchError((err) => {
              this.isSubmitting.set(false);
              if (err.status !== 0) {
                // Handle non-network errors if needed
              }
              return EMPTY;
            }),
          )
          .subscribe();
      } else {
        const cmd = new BlockUserCommand();
        cmd.userId = participantUserId;
        this.#conversationUsersClient
          .conversationUsers_BlockUser(cmd)
          .pipe(
            takeUntilDestroyed(this.#destroyRef),
            tap(() => {
              this.isSubmitting.set(false);
              if (activeConv && activeConv.participant) {
                activeConv.participant.isBlockedByMe = true;
              }
            }),
            catchError((err) => {
              this.isSubmitting.set(false);
              if (err.status !== 0) {
                // Handle non-network errors if needed
              }
              return EMPTY;
            }),
          )
          .subscribe();
      }
    });
  }

  deleteActiveGroup() {
    const activeId = this.activeConversationId();
    if (!activeId) return;

    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant('supportChat.confirmDeleteGroup');

    dialogRef.afterClosed().subscribe((res) => {
      if (!res) return;

      const cmd = new DeleteConversationCommand();
      cmd.conversationId = activeId;

      this.isSubmitting.set(true);
      this.#conversationsClient
        .conversations_DeleteConversation(cmd)
        .pipe(
          takeUntilDestroyed(this.#destroyRef),
          tap(() => {
            this.isSubmitting.set(false);
            this.backToList();
            this.activeChatTitle.set('');
            this.activeChatAvatarUrl.set(null);
            this.isActiveChatAdmin.set(false);
            this.messages.set([]);
            this.pageNumberConversations = 1;
            this.conversations.set([]);
            this.getConversations();
          }),
          catchError((err) => {
            this.isSubmitting.set(false);
            if (err.status !== 0) {
              // Handle non-network errors if needed
            }
            return EMPTY;
          }),
        )
        .subscribe();
    });
  }
}
