import {
  Component,
  DestroyRef,
  HostListener,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { MatFormFieldModule, MatPrefix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatSelectionList } from '@angular/material/list';
import { ActivatedRoute, NavigationEnd, Router, RouterOutlet } from '@angular/router';
import {
  ConversationMessagesClient,
  ConversationResponse,
  ConversationsClient,
  PaginatedListOfChatMessageResponse,
  UserConversationStatus,
} from '../../web-api-client';
import { catchError, filter, finalize, map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, EMPTY, shareReplay, Subject, takeUntil } from 'rxjs';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { HubService } from '../../core/services/hub.service';
import { DatePipePipe } from '../../core/pipes/date-pipe.pipe';
import { UnreadMessagesService } from '../../core/services/unread-messages.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AppConstants } from '../../core/constants/app.constants';
import { PeopleService } from '../people/people.service';
import { ChatTranslationService } from '../../shared/chat/services/chat-translation.service';

@Component({
  selector: 'app-chat-support',
  standalone: true,
  imports: [
    MatFormFieldModule,
    MatIcon,
    MatInput,
    MatPrefix,
    RouterOutlet,
    ReactiveFormsModule,
    FormsModule,
    LoaderComponent,
    TranslatePipe,
    DatePipePipe,
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css',
})
export class ChatSupportComponent implements OnInit, OnDestroy {
  activeLink: string | null = null;
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #conversationsService = inject(ConversationsClient);
  #conversationMessagesService = inject(ConversationMessagesClient);
  #language = inject(LanguageSupportService);
  #hub = inject(HubService);
  #unreadService = inject(UnreadMessagesService);
  #destroyRef = inject(DestroyRef);
  #translateService = inject(TranslateService);
  #peopleService = inject(PeopleService);
  #chatTranslationService = inject(ChatTranslationService);

  pageNumber = 1;
  pageSize = 10;

  @ViewChild('conversationsList') conversationsList: MatSelectionList;

  readonly loading = signal<boolean>(true);
  readonly searchInProgress = signal<boolean>(true);
  readonly error = signal<boolean>(false);
  hasNextPage = signal<boolean>(false);
  activeConversationId = signal<string | null>(null);
  activeUserId = signal<string | null>(null);

  messages = signal<PaginatedListOfChatMessageResponse | null>(null);
  conversations = signal<ConversationResponse[] | []>([]);

  searchResults = signal<ConversationResponse[]>([]);
  isSearchMode = signal(false);

  searchCtrl = new FormControl('');
  private _onDestroy = new Subject<void>();

  private receiveConversationUpdate$ = this.#hub
    .listenToEvent$('ReceiveConversationUpdate')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  ngOnInit() {
    this.getConversations();

    this.activeConversationId.set(this.getActiveIdFromRoute());
    this.activeUserId.set(this.getActiveUserIdFromExternalRoute());
    this.#router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntil(this._onDestroy),
      )
      .subscribe(() => {
        this.activeConversationId.set(this.getActiveIdFromRoute());
        this.activeUserId.set(this.getActiveUserIdFromExternalRoute());
      });

    this.receiveConversationUpdate$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((updatedConv: ConversationResponse) => {
        const normalizedId = this.normalizeId(updatedConv.id);
        const isActive = normalizedId === this.activeConversationId();

        this.conversations.update((currentList) => {
          const index = currentList.findIndex((c: any) => this.normalizeId(c.id) === normalizedId);
          const totalUnread =
            index !== -1
              ? currentList[index].unreadMessagesCount + (updatedConv.unreadMessagesCount || 0)
              : updatedConv.unreadMessagesCount;

          const existingConv = currentList.find(
            (c: any) =>
              this.normalizeId(c.id) === normalizedId ||
              c.participant?.userId === updatedConv.participant?.userId,
          );

          let finalConv = {
            ...updatedConv,
            displayName: existingConv?.displayName || updatedConv.displayName,
            unreadMessagesCount: isActive ? 0 : totalUnread,
          } as ConversationResponse;

          // If we are currently on a "new chat" page (null ID) and receive an update for a conversation, 
          // we should proactively set it as active to ensure highlighting.
          if (!this.activeConversationId() && updatedConv.id) {
            const userId = this.#activatedRoute.snapshot.firstChild?.queryParams?.userId;
            if (userId === updatedConv.participant?.userId) {
              this.activeConversationId.set(normalizedId);
            }
          }

          // If it's a new entry for our sidebar and matches the current active user,
          // fetch localized metadata to avoid English-name pollution from the broadcast.
          if (!existingConv && updatedConv.participant?.userId === this.activeUserId()) {
            const personId = this.#activatedRoute.snapshot.firstChild?.queryParams?.personId;

            if (personId) {
              this.#peopleService
                .getPersonNameAndPhoto(personId, this.#language.currentLanguageEnum)
                .pipe(takeUntilDestroyed(this.#destroyRef))
                .subscribe((data) => {
                  this.conversations.update((list) => {
                    return list.map((c: any) =>
                      this.normalizeId(c.id) === normalizedId
                        ? { ...c, displayName: data.fullName }
                        : c,
                    );
                  });
                });
            }
          }

          if (isActive && updatedConv.unreadMessagesCount > 0) {
            this.#unreadService.unreadCount.update((v: number) =>
              Math.max(0, v - updatedConv.unreadMessagesCount),
            );
          }

          // Filter out existing entries with the same ID or UserID to prevent duplicates
          const remainingList = currentList.filter(
            (c: any) =>
              this.normalizeId(c.id) !== normalizedId &&
              c.participant?.userId !== updatedConv.participant?.userId,
          );
          return [finalConv, ...remainingList];
        });
      });

    this.#unreadService.event$.subscribe((data) => {
      const conv = this.conversations().find((x: any) => x.id === data);
      if (conv) {
        const count = conv.unreadMessagesCount;
        conv.unreadMessagesCount = 0;
        this.#unreadService.unreadCount.update((value) => value - count);
      }
    });

    this.searchCtrl.valueChanges
      .pipe(
        debounceTime(300),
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
          this.#conversationsService
            .conversations_GetConversationWithUser(v, this.#language.currentLanguageEnum)
            .pipe(finalize(() => this.searchInProgress.set(false))),
        ),
        takeUntilDestroyed(this.#destroyRef),
      )
      .subscribe((results) => {
        this.searchResults.set(results);
      });

    this.#translateService.onLangChange.pipe(takeUntilDestroyed(this.#destroyRef)).subscribe(() => {
      this.pageNumber = 1;

      if (this.isSearchMode() && this.searchCtrl.value) {
        // Trigger search again to update results language
        this.searchCtrl.setValue(this.searchCtrl.value);
      }

      this.#conversationsService
        .conversations_GetPaginated(
          this.#language.currentLanguageEnum,
          this.pageNumber,
          this.pageSize,
        )
        .pipe(
          takeUntil(this._onDestroy),
          tap((data) => {
            this.hasNextPage.set(data.hasNextPage);
            this.conversations.set(data.items || []);

            // If there's an active conversation, re-navigate to update the query params with translated data
            const activeId = this.activeConversationId();
            if (activeId) {
              const activeConv = this.conversations().find(
                (c: { id: string }) => c.id === activeId,
              );
              if (activeConv) {
                this.openConversation(activeConv);
              }
            }
          }),
          finalize(() => this.loading.set(false)),
          catchError((_) => {
            this.error.set(true);
            return EMPTY;
          }),
        )
        .subscribe();
    });
  }

  ngOnDestroy() {
    this.activeConversationId.set(null);
  }

  getConversations() {
    this.#conversationsService
      .conversations_GetPaginated(
        this.#language.currentLanguageEnum,
        this.pageNumber,
        this.pageSize,
      )
      .pipe(
        takeUntil(this._onDestroy),
        tap((data) => {
          this.hasNextPage.set(data.hasNextPage);
          // Handle page 1 replace vs pagination append
          if (this.pageNumber === 1) {
            this.conversations.set(data.items || []);
          } else {
            this.conversations.update((list) => {
              const existingIds = new Set(list.map((c) => c.id));
              const newItems = (data.items || []).filter((c) => !existingIds.has(c.id));
              return [...list, ...newItems];
            });
          }
        }),
        finalize(() => this.loading.set(false)),
        catchError((_) => {
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  openConversation(conversation: ConversationResponse) {
    const convId = this.normalizeId(conversation.id);
    if (convId !== this.activeConversationId()) {
      this.activeConversationId.set(convId);
    }

    const queryParams: any = { conversation: JSON.stringify(conversation) };
    if (!convId) {
      queryParams.userId = conversation.participant?.userId;
      this.activeUserId.set(conversation.participant?.userId);
    }

    this.#router.navigate([conversation.id], {
      relativeTo: this.#activatedRoute,
      queryParams,
    });
  }

  onSearchSelect(conversation: ConversationResponse): void {
    const userId = conversation.participant?.userId;
    const existingConv = this.conversations().find((c: any) => c.participant?.userId === userId);

    // If search result is missing data but we have an existing conversation for this user, preserve the existing data
    if (existingConv) {
      if (!conversation.id || conversation.id === AppConstants.GuidEmpty) {
        conversation.id = existingConv.id;
      }
      if (!conversation.lastMessage && existingConv.lastMessage) {
        conversation.lastMessage = existingConv.lastMessage;
      }
      if (conversation.unreadMessagesCount === 0 && existingConv.unreadMessagesCount > 0) {
        conversation.unreadMessagesCount = existingConv.unreadMessagesCount;
      }
    }

    this.searchCtrl.setValue('', { emitEvent: false });
    this.isSearchMode.set(false);

    // Update conversations list: add/move the selected search result to the top
    this.conversations.update((list) => {
      const remainingList = list.filter((c: any) => c.participant?.userId !== userId);
      return [conversation, ...remainingList];
    });

    this.openConversation(conversation);
  }

  clearSearch() {
    this.searchCtrl.setValue('', { emitEvent: true });
    this.searchResults.set([]);
    this.isSearchMode.set(false);
  }

  @HostListener('scroll', ['$event']) onScroll(event: any) {
    const el = event.target;
    const isNearBottom = el.scrollTop + el.clientHeight >= el.scrollHeight - 50;
    if (isNearBottom && !this.loading() && this.hasNextPage()) {
      this.loading.set(true);
      this.pageNumber++;
      this.getConversations();
    }
  }

  private getActiveIdFromRoute(): string | null {
    let route = this.#router.routerState.snapshot.root;
    while (route.firstChild) {
      route = route.firstChild;
    }
    return this.normalizeId(route.paramMap.get('id'));
  }

  private getActiveUserIdFromExternalRoute(): string | null {
    let route = this.#router.routerState.snapshot.root;
    while (route.firstChild) {
      route = route.firstChild;
    }
    return route.queryParamMap.get('userId');
  }

  protected normalizeId(id: string | null | undefined): string | null {
    if (
      !id ||
      id === 'null' ||
      id.toLowerCase() === AppConstants.GuidEmpty.toLowerCase()
    )
      return null;
    return id.toLowerCase();
  }

  getConversationTitle(conv: ConversationResponse | undefined | null): string {
    if (!conv) return '';
    if (conv.type === 3) return conv.displayName || 'Unnamed Group';

    return this.#chatTranslationService.getTranslatedName(
      conv.displayNameTranslations,
      conv.displayName || conv.participant?.phoneNumber || 'Unknown',
    );
  }

  protected readonly UserConversationStatus = UserConversationStatus;
}
