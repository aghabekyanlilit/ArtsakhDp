import { ResolveFn } from '@angular/router';
import { inject } from '@angular/core';
import {
  ActionHistoryService,
  GetActionHistoryQuery,
} from '../../../admin/action-history/action-history.service';
import {
  PaginatedListOfActionHistoryResponse,
  PaginatedListOfPersonalNotificationResponse,
} from '../../../web-api-client';
import { AppConstants } from '../../../core/constants/app.constants';
import {
  GetUserNotificationsForUserQuery,
  NotificationService,
} from '../../../admin/notifications/notification.service';

export const personalNotificationResolver: ResolveFn<
  PaginatedListOfPersonalNotificationResponse
> = (route, state) => {
  let query = new GetUserNotificationsForUserQuery();
  query.userId = route.queryParams['userId'];
  query.firstName = route.queryParams['firstName'];
  query.lastName = route.queryParams['lastName'];
  query.socialCard = route.queryParams['socialCard'];
  query.isRead = route.queryParams['isRead'];
  query.fromCreated = route.queryParams['fromCreated'];
  query.toCreated = route.queryParams['toCreated'];
  query.pageNumber = !!route.queryParams['pageNumber']
    ? Number(route.queryParams['pageNumber'])
    : 1;
  query.pageSize = !!route.queryParams['pageSize']
    ? Number(route.queryParams['pageSize'])
    : AppConstants.DefaultPageSize;

  return inject(NotificationService).getPersonalNotifications(query);
};
