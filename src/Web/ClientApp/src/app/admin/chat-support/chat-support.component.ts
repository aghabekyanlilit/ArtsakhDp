import { Component, DestroyRef, HostListener, inject, OnDestroy, OnInit, signal, ViewChild } from '@angular/core';
import { MatFormFieldModule, MatPrefix } from "@angular/material/form-field";
import { MatIcon } from "@angular/material/icon";
import { MatInput } from "@angular/material/input";
import { MatSelectionList } from "@angular/material/list";
import { ActivatedRoute, NavigationEnd, Router, RouterOutlet } from "@angular/router";
import {
  ConversationMessagesClient,
  ConversationResponse,
  ConversationsClient,
  PaginatedListOfChatMessageResponse, UserConversationStatus
} from "../../web-api-client";
import { catchError, filter, finalize, map, switchMap, tap } from "rxjs/operators";
import { debounceTime, EMPTY, shareReplay, Subject, takeUntil } from "rxjs";
import { LanguageSupportService } from "../../core/services/language-support.service";
import { FormControl, FormsModule, ReactiveFormsModule } from "@angular/forms";
import { TranslatePipe } from "@ngx-translate/core";
import { LoaderComponent } from "../../shared/loader/loader.component";
import { HubService } from "../../core/services/hub.service";
import { DatePipePipe } from "../../core/pipes/date-pipe.pipe";
import { UnreadMessagesService } from "../../core/services/unread-messages.service";
import { takeUntilDestroyed } from "@angular/core/rxjs-interop";
import { ChatSystemMessagePipe } from "../../shared/chat/pipes/chat-system-message.pipe";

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
    ChatSystemMessagePipe
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css'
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

  pageNumber = 1;
  pageSize = 10;

  @ViewChild('conversationsList') conversationsList: MatSelectionList;

  readonly loading = signal<boolean>(true);
  readonly searchInProgress = signal<boolean>(true);
  readonly error = signal<boolean>(false);
  hasNextPage = signal<boolean>(false);
  activeConversationId = signal<string>(null);

  messages = signal<PaginatedListOfChatMessageResponse | null>(null);
  conversations = signal<ConversationResponse[] | []>([]);

  searchResults = signal<ConversationResponse[]>([]);
  isSearchMode = signal(false);

  searchCtrl = new FormControl('');
  private _onDestroy = new Subject<void>();

  private receiveConversationUpdate$ = this.#hub.listenToEvent$('ReceiveConversationUpdate').pipe(
    shareReplay({ bufferSize: 1, refCount: true })
  );

  ngOnInit() {
    this.getConversations();

    const child = this.#activatedRoute.firstChild;
    const id = child?.snapshot.paramMap.get('id') ?? null;
    this.activeConversationId.set(id);

    this.#router.events
      .pipe(
        filter(event => event instanceof NavigationEnd),
        takeUntil(this._onDestroy)
      )
      .subscribe(() => {
        const child = this.#activatedRoute.firstChild;
        const id = child?.snapshot.paramMap.get('id') ?? null;
        this.activeConversationId.set(id);
      });

    this.receiveConversationUpdate$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((updatedConv: ConversationResponse) => {
        this.conversations.update(currentList => {
          const index = currentList.findIndex((c: any) => c.id === updatedConv.id);

          if (index === -1) {
            return [...currentList, updatedConv];
          }

          return currentList.map((conv, i) => {
            if (i !== index) return conv;

            const totalUnread = conv.unreadMessagesCount + (updatedConv.unreadMessagesCount || 0);

            const isActive = conv.id === this.activeConversationId();

            if (isActive) {
              if (updatedConv.unreadMessagesCount > 0) {
                this.#unreadService.unreadCount.update(
                  (v: number) => v - updatedConv.unreadMessagesCount
                );
              }

              return { ...updatedConv, unreadMessagesCount: 0 };
            }

            return { ...updatedConv, unreadMessagesCount: totalUnread };
          });
        });
      });

    this.#unreadService.event$.subscribe(data => {
      const count = this.conversations().find((x: any) => x.id === data).unreadMessagesCount;
      this.conversations().find((x: any) => x.id === data).unreadMessagesCount = 0;
      this.#unreadService.unreadCount.update(value => value - count);
    });

    this.searchCtrl.valueChanges.pipe(
      debounceTime(300),
      map(v => v?.trim() ?? ''),
      tap(v => {
        if (!v) {
          this.searchResults.set([]);
          this.isSearchMode.set(false);
        } else {
          this.isSearchMode.set(true);
        }
      }),
      filter(v => v.length > 0),
      tap(() => this.searchInProgress.set(true)),
      switchMap(v =>
        this.#conversationsService.conversations_GetConversationWithUser(
          v,
          this.#language.currentLanguageEnum
        ).pipe(
          finalize(() => this.searchInProgress.set(false))
        )
      ),
      takeUntilDestroyed(this.#destroyRef)
    ).subscribe(results => {
      this.searchResults.set(results);
    });
  }

  ngOnDestroy() {
    this.activeConversationId.set(null);
  }

  getConversations() {
    this.#conversationsService.conversations_GetPaginated(this.#language.currentLanguageEnum, this.pageNumber, this.pageSize)
      .pipe(
        takeUntil(this._onDestroy),
        tap(data => {
          this.hasNextPage.set(data.hasNextPage);
          // prepend older conversations
          this.conversations.update(list => [
            ...list,
            ...data.items
          ]);
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

  openConversation(conversation: ConversationResponse) {
    if (conversation.id !== this.activeConversationId()) {
      this.activeConversationId.set(conversation.id);
    }
    if (conversation.id) {
      this.#router.navigate([conversation.id], {
        relativeTo: this.#activatedRoute,
        queryParams: { conversation: JSON.stringify(conversation) }
      })
    }

    // 2. Set the ID signal for UI selection stability
    this.activeConversationId.set(conversation.id);

    // 3. Clear unreads for this item in the local list signal
    this.conversations.update(list => list.map(c =>
      c.id === conversation.id ? { ...c, unreadMessagesCount: 0 } : c
    ));
  }

  onSearchSelect(conversation: ConversationResponse): void {
    this.searchCtrl.setValue('', { emitEvent: false });
    this.isSearchMode.set(false);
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

  protected readonly UserConversationStatus = UserConversationStatus;
}
