import { ResolveFn } from '@angular/router';
import { inject } from '@angular/core';
import { GroupsService, GetGroupsQuery } from '../../../admin/groups/groups.service';
import { PaginatedListOfEmployeeGroupConversationResponse } from '../../../web-api-client';
import { AppConstants } from '../../../core/constants/app.constants';

export const groupsResolver: ResolveFn<PaginatedListOfEmployeeGroupConversationResponse> = (route) => {
  let query = new GetGroupsQuery();

  query.search = route.queryParams['search'];
  query.pageNumber = !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(GroupsService).getGroups(query);
};
