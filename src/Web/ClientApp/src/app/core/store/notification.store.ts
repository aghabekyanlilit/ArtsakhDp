import {
  DestroyRef,
  Injectable,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { of, tap } from 'rxjs';

import {
  NotificationFilterType,
  NotificationsClient,
  UserNotificationResponse,
} from '../../web-api-client';
import { HubService } from '../services/hub.service';
import { catchError } from 'rxjs/operators';

@Injectable({ providedIn: 'root' })
export class NotificationStore {
  readonly #notificationApi = inject(NotificationsClient);
  readonly #destroyRef = inject(DestroyRef);
  readonly #hub = inject(HubService);

  readonly #notifications = signal<UserNotificationResponse[]>([]);
  readonly #pageNumber = signal(1);
  readonly #pageSize = 10;
  readonly #isLoading = signal(false);
  readonly #totalCount = signal(0);
  readonly #hubReceivedCount = signal(0);

  // FILTER
  readonly #filterType = signal<NotificationFilterType>(
    NotificationFilterType.Unread,
  );
  readonly currentFilter = this.#filterType.asReadonly();

  // UNREAD COUNT (badge)
  readonly #unreadCount = signal<number>(0);
  readonly unreadCount = this.#unreadCount.asReadonly();

  // PUBLIC
  readonly notifications = this.#notifications.asReadonly();
  readonly isLoading = this.#isLoading.asReadonly();

  readonly hasMore = computed(
    () => this.#notifications().length < this.#totalCount(),
  );

  constructor() {
    this.refreshUnreadCount(); // ✅ load unread count from backend
    this.initializeHubListener();
  }

  private initializeHubListener() {
    this.#hub
      .listenToEvent$<UserNotificationResponse>('ReceiveNotification')
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((newNotif) => {
          // always increase unread badge count
          this.#unreadCount.update((c) => c + 1);

          // used for skipCount calculation
          this.#hubReceivedCount.update((c) => c + 1);

          // totalCount for current filter list
          if (this.#filterType() === NotificationFilterType.Unread) {
            this.#totalCount.update((total) => total + 1);
          }

          // only show it immediately if user is in UNREAD tab
          if (this.#filterType() !== NotificationFilterType.Unread) return;

          this.#notifications.update((current) => {
            if (current.some((n) => n.id === newNotif.id)) return current;
            return [newNotif, ...current];
          });
        }),
      )
      .subscribe();
  }

  refreshUnreadCount() {
    this.#notificationApi
      .notifications_GetUnreadCount()
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((count) => {
          this.#unreadCount.set(count ?? 0);
        }),
        catchError((_) => {
          this.#unreadCount.set(0);
          return of(null);
        }),
      )
      .subscribe();
  }

  loadPage(isInitial = false) {
    if (this.#isLoading()) return;
    if (!isInitial && this.#totalCount() > 0 && !this.hasMore()) return;

    if (isInitial) {
      this.#pageNumber.set(1);
      this.#hubReceivedCount.set(0);
      this.#notifications.set([]);
      this.#totalCount.set(0);
    }

    this.#isLoading.set(true);

    const skipCount =
      (this.#pageNumber() - 1) * this.#pageSize + this.#hubReceivedCount();

    this.#notificationApi
      .notifications_GetUserNotifications(
        skipCount,
        this.#filterType(),
        1,
        this.#pageSize,
      )
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((response) => {
          const newItems = response.items ?? [];

          this.#notifications.update((prev) => {
            const unique = newItems.filter(
              (x) => !prev.some((p) => p.id === x.id),
            );
            return [...prev, ...unique];
          });

          this.#totalCount.set(response.totalCount ?? 0);
          this.#pageNumber.update((p) => p + 1);
          this.#isLoading.set(false);
        }),
        catchError((err) => {
          console.error('Notification Load Failed', err);
          this.#isLoading.set(false);
          return of(null);
        }),
      )
      .subscribe();
  }

  setFilter(type: NotificationFilterType) {
    if (this.#filterType() === type) return;

    this.#filterType.set(type);
    this.loadPage(true);
  }

  /** Mark a single notification as read */
  markAsRead(id: string) {
    const notif = this.#notifications().find((n) => n.id === id);
    if (!notif || notif.isRead) return;

    this.#notificationApi
      .notifications_MarkAsRead(id)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap(() => {
          // update unread count
          this.#unreadCount.update((c) => Math.max(0, c - 1));

          // update list: if in UNREAD tab, remove it; else just mark as read
          this.#notifications.update((list) =>
            list
              .map((n) =>
                n.id === id
                  ? ({ ...n, isRead: true } as UserNotificationResponse)
                  : n,
              )
              .filter(
                (n) =>
                  this.#filterType() !== NotificationFilterType.Unread ||
                  !n.isRead,
              ),
          );
        }),
      )
      .subscribe();
  }

  markAllAsRead() {
    this.#notificationApi
      .notifications_MarkAllAsRead()
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((_) => {
          this.#unreadCount.set(0);

          // if in unread tab -> clear list
          if (this.#filterType() === NotificationFilterType.Unread) {
            this.#notifications.set([]);
            this.#totalCount.set(0);
          }
        }),
      )
      .subscribe();
  }
}
