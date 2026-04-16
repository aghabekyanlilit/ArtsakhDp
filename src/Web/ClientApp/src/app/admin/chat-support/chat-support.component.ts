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
import {
  catchError,
  debounceTime,
  EMPTY,
  filter,
  finalize,
  map,
  shareReplay,
  Subject,
  switchMap,
  takeUntil,
  tap,
} from 'rxjs';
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
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { MatProgressSpinner } from '@angular/material/progress-spinner';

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
    PageLoaderComponent,
    MatProgressSpinner,
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css',
})
export class ChatSupportComponent implements OnInit, OnDestroy {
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

  // ✅ loaders
  readonly pageLoading = signal(true);
  readonly conversationsLoading = signal(false);
  readonly searchInProgress = signal(false);
  readonly error = signal(false);

  hasNextPage = signal(false);
  activeConversationId = signal<string | null>(null);
  activeUserId = signal<string | null>(null);

  messages = signal<PaginatedListOfChatMessageResponse | null>(null);
  conversations = signal<ConversationResponse[]>([]);

  searchResults = signal<ConversationResponse[]>([]);
  isSearchMode = signal(false);

  searchCtrl = new FormControl('');
  private _onDestroy = new Subject<void>();

  private receiveConversationUpdate$ = this.#hub
    .listenToEvent$('ReceiveConversationUpdate')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));

  ngOnInit() {
    // ✅ page loader (1 sec only)
    this.pageLoading.set(true);
    setTimeout(() => this.pageLoading.set(false), 1000);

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

    // ✅ real-time updates
    this.receiveConversationUpdate$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((updatedConv: ConversationResponse) => {
        const normalizedId = this.normalizeId(updatedConv.id);

        this.conversations.update((list) => {
          const remaining = list.filter(
            (c: any) =>
              this.normalizeId(c.id) !== normalizedId &&
              c.participant?.userId !== updatedConv.participant?.userId,
          );

          return [updatedConv, ...remaining];
        });
      });

    // ✅ search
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
            this.searchInProgress.set(true);
          }
        }),
        filter((v) => v.length > 0),
        switchMap((v) =>
          this.#conversationsService
            .conversations_GetConversationWithUser(v, this.#language.currentLanguageEnum)
            .pipe(finalize(() => this.searchInProgress.set(false))),
        ),
        takeUntilDestroyed(this.#destroyRef),
      )
      .subscribe((results) => this.searchResults.set(results));

    // ✅ language change
    this.#translateService.onLangChange.pipe(takeUntilDestroyed(this.#destroyRef)).subscribe(() => {
      this.pageNumber = 1;
      this.getConversations();
    });
  }

  ngOnDestroy() {
    this._onDestroy.next();
    this._onDestroy.complete();
  }

  // ✅ conversations loader
  getConversations() {
    this.conversationsLoading.set(true);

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

          if (this.pageNumber === 1) {
            this.conversations.set(data.items || []);
          } else {
            this.conversations.update((list) => {
              const ids = new Set(list.map((c) => c.id));
              const newItems = (data.items || []).filter((c) => !ids.has(c.id));
              return [...list, ...newItems];
            });
          }
        }),
        finalize(() => this.conversationsLoading.set(false)),
        catchError(() => {
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  openConversation(conversation: ConversationResponse) {
    const convId = this.normalizeId(conversation.id);
    this.activeConversationId.set(convId);

    this.#router.navigate([conversation.id], {
      relativeTo: this.#activatedRoute,
      queryParams: { conversation: JSON.stringify(conversation) },
    });
  }

  clearSearch() {
    this.searchCtrl.setValue('');
    this.searchResults.set([]);
    this.isSearchMode.set(false);
  }

  @HostListener('scroll', ['$event'])
  onScroll(event: any) {
    const el = event.target;
    const isNearBottom = el.scrollTop + el.clientHeight >= el.scrollHeight - 50;

    if (isNearBottom && !this.conversationsLoading() && this.hasNextPage()) {
      this.pageNumber++;
      this.getConversations();
    }
  }

  private getActiveIdFromRoute(): string | null {
    let route = this.#router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return this.normalizeId(route.paramMap.get('id'));
  }

  private getActiveUserIdFromExternalRoute(): string | null {
    let route = this.#router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return route.queryParamMap.get('userId');
  }

  protected normalizeId(id: string | null | undefined): string | null {
    if (!id || id === 'null' || id.toLowerCase() === AppConstants.GuidEmpty.toLowerCase())
      return null;
    return id.toLowerCase();
  }

  getConversationTitle(conv: ConversationResponse | null): string {
    if (!conv) return '';

    return this.#chatTranslationService.getTranslatedName(
      conv.displayNameTranslations,
      conv.displayName || conv.participant?.phoneNumber || 'Unknown',
    );
  }

  onSearchSelect(conversation: ConversationResponse): void {
    const userId = conversation.participant?.userId;

    const existingConv = this.conversations().find((c: any) => c.participant?.userId === userId);

    // ✅ preserve existing data if needed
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

    // ✅ reset search state
    this.searchCtrl.setValue('', { emitEvent: false });
    this.searchResults.set([]);
    this.isSearchMode.set(false);

    // ✅ move selected conversation to top
    this.conversations.update((list) => {
      const remaining = list.filter((c: any) => c.participant?.userId !== userId);
      return [conversation, ...remaining];
    });

    // ✅ open conversation
    this.openConversation(conversation);
  }

  protected readonly UserConversationStatus = UserConversationStatus;
}
