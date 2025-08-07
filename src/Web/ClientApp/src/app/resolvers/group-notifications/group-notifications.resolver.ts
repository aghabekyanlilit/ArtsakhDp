import { ResolveFn } from '@angular/router';
import {GroupNotificationsService} from "../../group-notifications/group-notifications.service";
import {inject} from "@angular/core";
import {PaginatedListOfRepublicResponse} from "../../web-api-client";

export const groupNotificationsResolver: ResolveFn<PaginatedListOfRepublicResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;
  let dateStart = route.queryParams['createdStart'];
  let dateEnd = route.queryParams['createdEnd'];
  let title = route.queryParams['search'];

  return inject(GroupNotificationsService).getNotifications(title, dateStart, dateEnd, [], pageNumber, pageSize);
};
