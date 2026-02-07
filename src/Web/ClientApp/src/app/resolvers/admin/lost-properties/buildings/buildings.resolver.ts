import { ResolveFn } from '@angular/router';
import {PaginatedListOfBuildingInfoResponse} from "../../../../web-api-client";
import {GetBuildingsQuery, LostPropertiesService} from "../../../../admin/lost-properties/lost-properties.service";
import {inject} from "@angular/core";
import { AppConstants } from '../../../../core/constants/app.constants';

export const buildingsResolver: ResolveFn<PaginatedListOfBuildingInfoResponse> = (route, state) => {
  let query = new GetBuildingsQuery();
  query.code = route.queryParams['code'];
  query.certificateNumber = route.queryParams['certificateNumber'];
  query.minArea = route.queryParams['minArea'];
  query.maxArea = route.queryParams['maxArea'];
  query.buildingType = route.queryParams['buildingType'];
  query.republicId = route.queryParams['republicId'];
  query.provinceId = route.queryParams['provinceId'];
  query.communityId = route.queryParams['communityId'];
  query.streetAndNumber = route.queryParams['streetAndNumber'];
  query.verificationStatus = route.queryParams['verificationStatus'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(LostPropertiesService).getBuildings(query);
};
