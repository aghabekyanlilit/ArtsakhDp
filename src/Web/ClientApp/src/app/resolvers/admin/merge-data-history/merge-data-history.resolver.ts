import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {PeopleService} from "../../../admin/people/people.service";
import {PaginatedListOfPersonMergeHistoryResponse} from "../../../web-api-client";

export const mergeDataHistoryResolver: ResolveFn<PaginatedListOfPersonMergeHistoryResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;

  return inject(PeopleService).getMergeHistory(pageNumber, pageSize);
};
