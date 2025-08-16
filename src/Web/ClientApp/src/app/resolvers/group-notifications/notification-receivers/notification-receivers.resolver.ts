import { ResolveFn } from '@angular/router';
import {GroupNotificationsService} from "../../../group-notifications/group-notifications.service";
import {inject} from "@angular/core";
import {PaginatedListOfPersonForNotificationResponse} from "../../../web-api-client";

export const notificationReceiversResolver: ResolveFn<PaginatedListOfPersonForNotificationResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;
  let id = route.params['id']

  return inject(GroupNotificationsService).getNotificationPeople(id, pageNumber, pageSize);
};
