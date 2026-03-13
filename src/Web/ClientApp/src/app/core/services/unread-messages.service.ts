import {inject, Injectable, signal} from "@angular/core";
import {EMPTY, shareReplay, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {ConversationMessagesClient} from "../../web-api-client";
import {HubService} from "./hub.service";

@Injectable({ providedIn: 'root' })
export class UnreadMessagesService {

  #conversationMessagesService = inject(ConversationMessagesClient);
  #hub = inject(HubService);

  private _onDestroy = new Subject<void>();
  private readonly _count = signal<number>(0);
  readonly count = this._count.asReadonly();
  unreadCount = signal(0);

  increment() {
    this.unreadCount.update(v => v + 1);
  }

  decrement(count: number) {
    this.unreadCount.update(v => v - count);
  }

  set(count: number) {
    this.unreadCount.set(count);
  }


  init() {
    this.loadInitial();
    //this.listenSignalR();
  }

  private loadInitial() {
    this.#conversationMessagesService.conversationMessages_GetUnreadCount().pipe(
      takeUntil(this._onDestroy),
      tap(count => {
        this._count.set(count);
        this.unreadCount.set(count);
      }),
      catchError(_ => {
        return EMPTY;
      })
    ).subscribe()
  }

  constructor() {
    // this.#hub.listenToEvent$('ReceiveMessage')
    //   .subscribe(() => {
    //     console.log("constructor works")
    //     this.reload();
    //   });
    this.#hub.listenToEvent$('ReceiveMessage')
      .subscribe(msg => {
        console.log("constructor works");
        this.onMessageReceived(msg);
      });
  }

  private onMessageReceived(msg: any) {
    this.reload();
  }
  private listenSignalR() {
    this.#hub.listenToEvent$('ReceiveMessage')
      .pipe(takeUntil(this._onDestroy))
      .subscribe(() => this.reload());
  }

  reload() {
    this.#conversationMessagesService.conversationMessages_GetUnreadCount().pipe(
      takeUntil(this._onDestroy),
      tap(count => {
        this._count.set(count);
        this.unreadCount.set(count);
      }),
      catchError(_ => {
        return EMPTY;
      })
    ).subscribe()
  }

  reset() {
    this._count.set(0);
  }

  private eventSubject = new Subject<any>();
  event$ = this.eventSubject.asObservable();

  emitEvent(data: any) {
    this.eventSubject.next(data);
  }


  receiveMessage$ = this.#hub.listenToEvent$('ReceiveMessage').pipe(
    shareReplay({bufferSize: 1, refCount: true})
  );
}
