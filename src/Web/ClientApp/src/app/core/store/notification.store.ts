import { DestroyRef, Injectable, computed, inject, signal, effect } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { of, startWith, Subscription, switchMap, tap } from 'rxjs';

import {
  Language,
  NotificationFilterType,
  NotificationsClient,
  TechnicalNotificationResponse,
  UserNotificationResponse,
} from '../../web-api-client';
import { HubService } from '../services/hub.service';
import { catchError, take } from 'rxjs/operators';
import { LanguageSupportService } from '../services/language-support.service';
import { TranslateService } from '@ngx-translate/core';

@Injectable({ providedIn: 'root' })
export class NotificationStore {
  readonly #notificationApi = inject(NotificationsClient);
  readonly #destroyRef = inject(DestroyRef);
  readonly #hub = inject(HubService);
  readonly #languageSupport = inject(LanguageSupportService);
  readonly #translate = inject(TranslateService);

  readonly #notifications = signal<UserNotificationResponse[]>([]);
  readonly #pageNumber = signal(1);
  readonly #pageSize = 10;
  readonly #isLoading = signal(false);
  readonly #totalCount = signal(0);
  readonly #hubReceivedCount = signal(0);
  #loadSubscription?: Subscription;

  readonly #filterType = signal<NotificationFilterType>(NotificationFilterType.All);
  readonly currentFilter = this.#filterType.asReadonly();

  readonly #unreadCount = signal<number>(0);
  readonly unreadCount = this.#unreadCount.asReadonly();

  readonly notifications = this.#notifications.asReadonly();
  readonly isLoading = this.#isLoading.asReadonly();

  readonly hasMore = computed(() => this.#notifications().length < this.#totalCount());

  readonly #notificationsTec = signal<TechnicalNotificationResponse[]>([]);
  readonly notificationsTec = this.#notificationsTec.asReadonly();

  constructor() {
    this.refreshUnreadCount();
    this.#initializeHubListener();

    this.#syncInitialState();
    this.#initializeTechnicalNotListeners();

    this.#translate.onLangChange
      .pipe(
        startWith({ lang: this.#translate.currentLang }),
        tap(() => this.#isLoading.set(true)),
        switchMap(() =>
          this.#notificationApi
            .notifications_GetActiveTechnicalNotifications(
              this.#languageSupport.currentLanguageEnum,
            )
            .pipe(catchError(() => of([]))),
        ),
        takeUntilDestroyed(this.#destroyRef),
      )
      .subscribe((data) => {
        this.#notificationsTec.set(data ?? []);
        this.#isLoading.set(false);
      });
  }

  #syncInitialState() {
    this.#notificationApi
      .notifications_GetActiveTechnicalNotifications(this.#languageSupport.currentLanguageEnum)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((data) => {
          this.#notificationsTec.set(data ?? []);
        }),
      )
      .subscribe();
  }

  #fetchNotifications(lang: number) {
    this.#notificationApi
      .notifications_GetActiveTechnicalNotifications(lang)
      .pipe(
        // We use take(1) or takeUntilDestroyed here
        take(1),
        tap((data) => {
          this.#notificationsTec.set(data ?? []);
        }),
      )
      .subscribe();
  }

  #initializeTechnicalNotListeners() {
    this.#hub
      .listenToEvent$<TechnicalNotificationDto>('ReceiveTechnicalNotification')
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((newNotif: TechnicalNotificationDto) => {
          const translation = newNotif.translations.find(
            (x) => x.language === this.#languageSupport.currentLanguageEnum,
          );

          const rawData = {
            ...newNotif,
            title: translation?.title?.toString() ?? '',
            body: translation?.body ?? '',
          };

          const mappedNotif = TechnicalNotificationResponse.fromJS(rawData);
          this.#notificationsTec.update((list) => {
            const exists = list.some((n) => n.id === mappedNotif.id);
            return exists ? list : [mappedNotif, ...list];
          });
        }),
      )
      .subscribe();

    this.#hub
      .listenToEvent$<string | string[]>('TechnicalNotificationExpired')
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((data) => {
          const idsToRemove = Array.isArray(data) ? data : [data];

          this.#notificationsTec.update((list) => list.filter((n) => !idsToRemove.includes(n.id)));
        }),
      )
      .subscribe();
  }

  #initializeHubListener() {
    this.#hub
      .listenToEvent$<UserNotificationResponse>('ReceiveNotification')
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((newNotif) => {
          this.#unreadCount.update((c) => c + 1);

          this.#hubReceivedCount.update((c) => c + 1);

          if (this.#filterType() === NotificationFilterType.Unread) {
            this.#totalCount.update((total) => total + 1);
          }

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
    if (isInitial) {
      if (this.#loadSubscription) {
        this.#loadSubscription.unsubscribe();
      }
      this.#isLoading.set(false);
      this.#pageNumber.set(1);
      this.#hubReceivedCount.set(0);
      this.#notifications.set([]);
      this.#totalCount.set(0);
    } else {
      if (this.#isLoading()) return;
      if (this.#totalCount() > 0 && !this.hasMore()) return;
    }

    this.#isLoading.set(true);

    const skipCount = (this.#pageNumber() - 1) * this.#pageSize + this.#hubReceivedCount();

    this.#loadSubscription = this.#notificationApi
      .notifications_GetUserNotifications(skipCount, this.#filterType(), 1, this.#pageSize)
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        tap((response) => {
          const newItems = response.items ?? [];

          this.#notifications.update((prev) => {
            const unique = newItems.filter((x) => !prev.some((p) => p.id === x.id));
            return [...prev, ...unique];
          });

          this.#totalCount.set(response.totalCount ?? 0);
          this.#pageNumber.update((p) => p + 1);
          this.#isLoading.set(false);
          this.#loadSubscription = undefined;
        }),
        catchError((err) => {
          console.error('Notification Load Failed', err);
          this.#isLoading.set(false);
          this.#loadSubscription = undefined;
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
          this.#unreadCount.update((c) => Math.max(0, c - 1));

          this.#notifications.update((list) =>
            list
              .map((n) => (n.id === id ? ({ ...n, isRead: true } as UserNotificationResponse) : n))
              .filter((n) => this.#filterType() !== NotificationFilterType.Unread || !n.isRead),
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

          if (this.#filterType() === NotificationFilterType.Unread) {
            this.#notifications.set([]);
            this.#totalCount.set(0);
          }
        }),
      )
      .subscribe();
  }
}

export interface TechnicalNotificationDto {
  id: string;
  createdAt: string;
  startDate: string;
  endDate: string;
  translations: NotificationTranslationDto[];
}

export interface NotificationTranslationDto {
  language: Language;
  title: number;
  body: string;
}
