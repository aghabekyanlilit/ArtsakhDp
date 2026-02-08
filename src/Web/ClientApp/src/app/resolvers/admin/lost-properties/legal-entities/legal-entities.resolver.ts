import { ResolveFn } from '@angular/router';
import {
  GetLegalEntitiesQuery,
  LostPropertiesService
} from "../../../../admin/lost-properties/lost-properties.service";
import {inject} from "@angular/core";
import {PaginatedListOfLegalPersonInfoResponse} from "../../../../web-api-client";
import { AppConstants } from '../../../../core/constants/app.constants';

export const legalEntitiesResolver: ResolveFn<PaginatedListOfLegalPersonInfoResponse> = (route, state) => {
  let query = new GetLegalEntitiesQuery();
  query.code = route.queryParams['code'];
  query.name = route.queryParams['name'];
  query.taxNumber = route.queryParams['taxNumber'];
  query.organizationType = route.queryParams['organizationType'];
  query.registrationNumber = route.queryParams['registrationNumber'];
  query.registrationDateStart = route.queryParams['registrationDateStart'];
  query.registrationDateEnd = route.queryParams['registrationDateEnd'];
  query.minOwnershipPercentage = route.queryParams['minOwnershipPercentage'];
  query.maxOwnershipPercentage = route.queryParams['maxOwnershipPercentage'];
  query.republicId = route.queryParams['republicId'];
  query.provinceId = route.queryParams['provinceId'];
  query.communityId = route.queryParams['communityId'];
  query.streetAndNumber = route.queryParams['streetAndNumber'];
  query.verificationStatus = route.queryParams['verificationStatus'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(LostPropertiesService).getLegalEntities(query);
};
