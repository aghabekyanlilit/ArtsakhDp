import {Component, DestroyRef, HostListener, inject, OnInit, signal, ViewChild} from '@angular/core';
import {MatFormField, MatPrefix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatListOption, MatSelectionList} from "@angular/material/list";
import {ActivatedRoute, Router, RouterOutlet} from "@angular/router";
import {
  ConversationResponse,
  ConversationsClient,
  PaginatedListOfChatMessageResponse
} from "../../web-api-client";
import {catchError, finalize, tap} from "rxjs/operators";
import {EMPTY, shareReplay, Subject, takeUntil} from "rxjs";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {FormControl, FormsModule, ReactiveFormsModule} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {LoaderComponent} from "../../shared/loader/loader.component";
import {HubService} from "../../core/services/hub.service";
import {DatePipePipe} from "../../core/pipes/date-pipe.pipe";
import {UnreadMessagesService} from "../../core/services/unread-messages.service";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";

@Component({
  selector: 'app-chat-support',
  standalone: true,
  imports: [
    MatFormField,
    MatIcon,
    MatInput,
    MatPrefix,
    MatSelectionList,
    MatListOption,
    RouterOutlet,
    ReactiveFormsModule,
    FormsModule,
    LoaderComponent,
    TranslatePipe,
    DatePipePipe
  ],
  templateUrl: './chat-support.component.html',
  styleUrl: './chat-support.component.css'
})
export class ChatSupportComponent implements OnInit {

  activeLink: string | null = null;
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #conversationsService = inject(ConversationsClient);
  #language = inject(LanguageSupportService);
  #hub = inject(HubService);
  #unreadService = inject(UnreadMessagesService);
  #destroyRef = inject(DestroyRef);

  pageNumber = 1;
  pageSize = 10;

  @ViewChild('conversationsList') conversationsList: MatSelectionList;

  readonly loading = signal<boolean>(true);
  readonly error = signal<boolean>(false);
  hasNextPage = signal<boolean>(false);
  activeConversationId = signal<string>(undefined);

  messages = signal<PaginatedListOfChatMessageResponse | null>(null);
  conversations = signal<ConversationResponse[] | []>([]);
  filteredConversations = signal<ConversationResponse[]>([]);

  selected: ConversationResponse;
  searchCtrl = new FormControl('');
  private _onDestroy = new Subject<void>();

  private receiveConversationUpdate$ = this.#hub.listenToEvent$('ReceiveConversationUpdate').pipe(
    shareReplay({bufferSize: 1, refCount: true})
  );
  ngOnInit() {
    this.getConversations();

    const conversationParam = this.#activatedRoute.snapshot.queryParams.conversation;
    const routeId =
      this.#activatedRoute.firstChild?.snapshot.paramMap.get('id');

    const conversationId =
      routeId ??
      (conversationParam ? JSON.parse(conversationParam).id : undefined);

    this.activeConversationId.set(conversationId);

    this.receiveConversationUpdate$
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe((conv: any) => {

        const index = this.conversations().findIndex((x:ConversationResponse) => x.id === conv.id);

        if(index !== -1) {
          const count = this.conversations()[index].unreadMessagesCount;
          this.conversations()[index] = conv;
          this.conversations()[index].unreadMessagesCount += count;
        } else {
          console.log('index is out')
          this.conversations.update(list =>
            [...list, conv.message]
          );
        }

        if (conv.id === this.activeConversationId()) {

          this.#unreadService.unreadCount.update(value => value - conv.unreadMessagesCount);
          this.conversations()[index].unreadMessagesCount = 0;

        } else {
          //this.#unreadService.set(unreadCount() + conv.unreadMessagesCount);
        }
      });

    this.#unreadService.event$.subscribe(data => {
      const count = this.conversations().find((x:any) => x.id === data).unreadMessagesCount;
      this.conversations().find((x:any) => x.id === data).unreadMessagesCount = 0;
      this.#unreadService.unreadCount.update(value => value - count);
    });

    /*    this.searchCtrl.valueChanges
          .pipe(
            debounceTime(400),
            distinctUntilChanged(),
            switchMap(query =>
              this.#conversationsService.conversations_GetConversationWithUser(query, this.#language.currentLanguageEnum)
            )
          )
          .subscribe(result => {
            this.filteredConversations.set([result]);
          });*/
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
          //this.filteredConversations.set(this.conversations());
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
  }

  openConversation(conversation: ConversationResponse) {
    if (conversation.id) {
      this.#router.navigate([conversation.id], {
        relativeTo: this.#activatedRoute,
        queryParams: {conversation: JSON.stringify(conversation)}
      })
    }
  }

  getConversationWithUser(search: string) {
    this.#conversationsService.conversations_GetConversationWithUser(search, this.#language.currentLanguageEnum)
      .pipe(
        tap(response => {
         // this.messages.set(response);
        }),
        finalize(() => this.loading.set(false)),
        catchError(_ => {
          this.error.set(true);
          return EMPTY;
        })
      ).subscribe();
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
}
