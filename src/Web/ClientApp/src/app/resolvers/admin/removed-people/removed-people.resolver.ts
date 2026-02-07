import { ResolveFn } from '@angular/router';
import {GetRemovedPeopleQuery, PeopleService} from "../../../admin/people/people.service";
import {inject} from "@angular/core";
import {PaginatedListOfOrphanedPersonResponse} from "../../../web-api-client";
import { AppConstants } from '../../../core/constants/app.constants';

export const removedPeopleResolver: ResolveFn<PaginatedListOfOrphanedPersonResponse> = (route, state) => {
  let query = new GetRemovedPeopleQuery();
  query.firstName = route.queryParams['firstName'];
  query.lastName = route.queryParams['lastName'];
  query.middleName = route.queryParams['middleName'];
  query.socialCard = route.queryParams['socialCard'];
  query.birthdateStart = route.queryParams['birthdateStart'];
  query.birthdateEnd = route.queryParams['birthdateEnd'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(PeopleService).getRemovedPeople(query);
};
