import {Injectable, signal} from "@angular/core";
import {Subject} from "rxjs";

@Injectable({ providedIn: 'root' })
export class UnreadMessagesService {
  unreadCount = signal(0);

  increment() {
    this.unreadCount.update(v => v + 1);
  }

  set(count: number) {
    this.unreadCount.set(count);
  }

  reset() {
    this.unreadCount.set(0);
  }

  private eventSubject = new Subject<any>();
  event$ = this.eventSubject.asObservable();

  emitEvent(data: any) {
    this.eventSubject.next(data);
  }
}
