import { inject, Injectable } from '@angular/core';
import { AuditsClient, NotificationsClient } from '../../web-api-client';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { GetActionHistoryQuery } from '../action-history/action-history.service';
import { Language } from '@ngx-translate/core';

export class PaginatedQuery {
  pageNumber?: number;
  pageSize?: number;
}

export class GetTechnicalNotificationsQuery extends PaginatedQuery {
  pageNumber: number;
  pageSize: number;
}

export class GetUserNotificationsForUserQuery extends PaginatedQuery {
  language!: Language;
  userId?: string;
  firstName?: string;
  lastName?: string;
  middleName?: string;
  socialCard?: string;
  isRead?: boolean;
  fromCreated?: string;
  toCreated?: string;
}

@Injectable({
  providedIn: 'root',
})
export class NotificationService {
  #service = inject(NotificationsClient);
  #languageService = inject(LanguageSupportService);

  getTechnicalNotifications(query: GetTechnicalNotificationsQuery) {
    return this.#service.notifications_GetTechnicalNotifications(
      null,
      query.pageNumber,
      query.pageSize,
    );
  }

  getPersonalNotifications(query: GetUserNotificationsForUserQuery) {
    return this.#service.notifications_GetPersonalNotifications(
      this.#languageService.currentLanguageEnum,
      query.userId,
      query.firstName,
      query.lastName,
      query.middleName,
      query.socialCard,
      query.isRead,
      query.fromCreated,
      query.toCreated,
      query.pageNumber,
      query.pageSize,
    );
  }
}
