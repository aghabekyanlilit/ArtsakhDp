import { ResolveFn } from '@angular/router';
import {
  GetReceiversQuery,
  GroupNotificationsService,
} from '../../../group-notifications/group-notifications.service';
import { inject } from '@angular/core';
import { PaginatedListOfPersonForNotificationResponse } from '../../../web-api-client';
import { AppConstants } from '../../../core/constants/app.constants';

export const groupNotificationPeopleResolver: ResolveFn<
  PaginatedListOfPersonForNotificationResponse
> = (route, state) => {
  let query = new GetReceiversQuery();
  query.birthdateStart = route.queryParams['birthdateStart'];
  query.birthdateEnd = route.queryParams['birthdateEnd'];
  query.registrationAddressProvinceId =
    route.queryParams['registrationAddressProvinceId'];
  query.registrationAddressRepublicId =
    route.queryParams['registrationAddressRepublicId'];
  query.registrationAddressCommunityId =
    route.queryParams['registrationAddressCommunityId'];
  query.residentialAddressProvinceId =
    route.queryParams['residentialAddressProvinceId'];
  query.residentialAddressRepublicId =
    route.queryParams['residentialAddressRepublicId'];
  query.residentialAddressCommunityId =
    route.queryParams['residentialAddressCommunityId'];
  query.birthplaceProvinceId = route.queryParams['birthplaceProvinceId'];
  query.birthplaceRepublicId = route.queryParams['birthplaceRepublicId'];
  query.birthplaceCommunityId = route.queryParams['birthplaceCommunityId'];
  query.status = route.queryParams['status'];
  query.gender = route.queryParams['gender'];
  query.pageNumber = !!route.queryParams['pageNumber']
    ? Number(route.queryParams['pageNumber'])
    : 1;
  query.pageSize = !!route.queryParams['pageSize']
    ? Number(route.queryParams['pageSize'])
    : AppConstants.DefaultPageSize;

  return inject(GroupNotificationsService).getReceivers(query);
};
