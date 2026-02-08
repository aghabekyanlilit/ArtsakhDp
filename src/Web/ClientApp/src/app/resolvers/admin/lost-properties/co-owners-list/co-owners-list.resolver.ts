import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {
  CoOwnersListService,
  GetCoOwnersListQuery
} from "../../../../admin/lost-properties/co-owners-list/co-owners-list.service";
import {PaginatedListOfCoOwnerResponse} from "../../../../web-api-client";
import { AppConstants } from '../../../../core/constants/app.constants';

export const coOwnersListResolver: ResolveFn<PaginatedListOfCoOwnerResponse> = (route, state) => {
  let query = new GetCoOwnersListQuery();
  query.socialCard = route.queryParams['socialCard'];
  query.firstName = route.queryParams['firstName'];
  query.lastName = route.queryParams['lastName'];
  query.middleName = route.queryParams['middleName'];
  query.birthdateStart = route.queryParams['middleName'];
  query.birthdateEnd = route.queryParams['birthdateEnd'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(CoOwnersListService).getCoOwnersList(query);
};
