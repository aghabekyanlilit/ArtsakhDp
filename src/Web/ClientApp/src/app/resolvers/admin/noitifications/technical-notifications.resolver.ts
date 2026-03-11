import { ResolveFn } from '@angular/router';
import { Language, PaginatedListOfTechnicalNotificationResponse } from '../../../web-api-client';
import { AppConstants } from '../../../core/constants/app.constants';
import { LanguageSupportService } from '../../../core/services/language-support.service';
import { inject } from '@angular/core';
import {
  GetTechnicalNotificationsQuery,
  NotificationService,
} from '../../../admin/notifications/notification.service';

export const technicalNotificationsResolver: ResolveFn<
  PaginatedListOfTechnicalNotificationResponse
> = (route, state) => {
  let query = new GetTechnicalNotificationsQuery();

  const languageService = inject(LanguageSupportService);

  query.startDate = route.queryParams['startDate'];
  query.endDate = route.queryParams['endDate'];

  query.pageNumber = !!route.queryParams['pageNumber']
    ? Number(route.queryParams['pageNumber'])
    : 1;
  query.pageSize = !!route.queryParams['pageSize']
    ? Number(route.queryParams['pageSize'])
    : AppConstants.DefaultPageSize;

  const langParam = route.queryParams['language'];
  if (langParam) {
    if (isNaN(Number(langParam))) {
      query.language = languageService.convertLangStrToEnum(langParam);
    } else {
      query.language = Number(langParam);
    }
  } else {
    query.language = Language.Hy;
  }

  return inject(NotificationService).getTechnicalNotifications(query);
};
