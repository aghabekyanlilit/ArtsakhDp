import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {GetMergeHistoryQuery, PeopleService} from "../../../admin/people/people.service";
import {PaginatedListOfPersonMergeHistoryResponse} from "../../../web-api-client";

export const mergeDataHistoryResolver: ResolveFn<PaginatedListOfPersonMergeHistoryResponse> = (route, state) => {
  let query = new GetMergeHistoryQuery();
  query.socialCard = route.queryParams['socialCard'];
  query.oldSocialCard = route.queryParams['oldSocialCard'];
  query.personFirstName = route.queryParams['personFirstName'];
  query.personLastName = route.queryParams['personLastName'];
  query.userFirstName = route.queryParams['userFirstName'];
  query.userLastName = route.queryParams['userLastName'];
  query.userEmail = route.queryParams['userEmail'];
  query.fromDate = route.queryParams['fromDate'];
  query.toDate = route.queryParams['toDate'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;

  return inject(PeopleService).getMergeHistory(query);
};
