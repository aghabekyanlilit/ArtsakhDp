import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {ActionHistoryService, GetActionHistoryQuery} from "../../../admin/action-history/action-history.service";
import {PaginatedListOfActionHistoryResponse} from "../../../web-api-client";
import { AppConstants } from '../../../core/constants/app.constants';

export const actionHistoryResolver: ResolveFn<PaginatedListOfActionHistoryResponse> = (route, state) => {
  let query = new GetActionHistoryQuery();
  query.historyEventType = route.queryParams['historyEventType'];
  query.entityType = route.queryParams['entityType'];
  query.targetDisplayName = route.queryParams['targetDisplayName'];
  query.userFirstName = route.queryParams['userFirstName'];
  query.userLastName = route.queryParams['userLastName'];
  query.userEmail = route.queryParams['userEmail'];
  query.fromDate = route.queryParams['fromDate'];
  query.toDate = route.queryParams['toDate'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(ActionHistoryService).getActionHistories(query);
};
