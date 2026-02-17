import { ResolveFn } from '@angular/router';
import { PaginatedListOfTechnicalNotificationResponse } from '../../../web-api-client';
import { AppConstants } from '../../../core/constants/app.constants';
import { inject } from '@angular/core';
import {
  GetTechnicalNotificationsQuery,
  NotificationService,
} from '../../../admin/notifications/notification.service';

export const technicalNotificationsResolver: ResolveFn<
  PaginatedListOfTechnicalNotificationResponse
> = (route, state) => {
  let query = new GetTechnicalNotificationsQuery();

  query.pageNumber = !!route.queryParams['pageNumber']
    ? Number(route.queryParams['pageNumber'])
    : 1;
  query.pageSize = !!route.queryParams['pageSize']
    ? Number(route.queryParams['pageSize'])
    : AppConstants.DefaultPageSize;

  return inject(NotificationService).getTechnicalNotifications(query);
};
