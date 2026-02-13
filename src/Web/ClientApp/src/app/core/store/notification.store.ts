import {
  Injectable,
  signal,
  computed,
  inject,
  DestroyRef,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs';

import {
  NotificationsClient,
  UserNotificationResponse,
} from '../../web-api-client';
import { HubService } from '../services/hub.service';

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

  readonly notifications = this.#notifications.asReadonly();
  readonly unreadCount = computed(
    () => this.#notifications().filter((n) => !n.isRead).length,
  );
  readonly isLoading = this.#isLoading.asReadonly();
  readonly hasMore = computed(
    () => this.#notifications().length < this.#totalCount(),
  );

  readonly #unreadCount = signal<number>(0);
  readonly #serverUnreadCount = toSignal(
    this.#notificationApi.notifications_GetUnreadCount(),
    { initialValue: 0 },
  );

  constructor() {
    // init unread from backend
    this.#unreadCount.set(this.#serverUnreadCount());

    this.initializeHubListener();
  }

  private initializeHubListener() {
    this.#hub
      .listenToEvent$<UserNotificationResponse>('ReceiveNotification')
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((newNotif) => {
          this.#notifications.update((current) => {
            if (current.some((n) => n.id === newNotif.id)) return current;
            this.#hubReceivedCount.update((c) => c + 1);
            return [newNotif, ...current];
          });
          this.#totalCount.update((total) => total + 1);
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
    }

    this.#isLoading.set(true);

    const skipCount =
      (this.#pageNumber() - 1) * this.#pageSize + this.#hubReceivedCount();

    this.#notificationApi
      .notifications_GetUserNotifications(skipCount, 1, this.#pageSize)
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe({
        next: (response) => {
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
        },
        error: (err) => {
          console.error('Notification Load Failed', err);
          this.#isLoading.set(false);
        },
      });
  }

  /** Mark a single notification as read */
  markAsRead(id: string) {
    const notif = this.#notifications().find((n) => n.id === id);
    if (!notif || notif.isRead) return;

    this.#notificationApi
      .notifications_MarkAsRead(id)
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe(() => {
        this.#unreadCount.update((c) => Math.max(0, c - 1));
        this.#notifications.update((list) =>
          list.map((n) =>
            n.id === id
              ? ({ ...n, isRead: true } as UserNotificationResponse)
              : n,
          ),
        );
      });
  }

  /** Mark all notifications as read */
  markAllAsRead() {
    this.#notificationApi
      .notifications_MarkAllAsRead()
      .pipe(takeUntilDestroyed(this.#destroyRef))
      .subscribe(() => {
        this.#unreadCount.set(0);
        this.#notifications.update((list) =>
          list.map((n) => ({ ...n, isRead: true }) as UserNotificationResponse),
        );
      });
  }
}
