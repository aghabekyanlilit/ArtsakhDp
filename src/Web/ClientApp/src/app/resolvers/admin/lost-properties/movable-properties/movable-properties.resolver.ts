import { ResolveFn } from '@angular/router';
import {
  GetMovablePropertiesQuery,
  LostPropertiesService
} from "../../../../admin/lost-properties/lost-properties.service";
import {inject} from "@angular/core";
import {PaginatedListOfMovablePropertyInfoResponse} from "../../../../web-api-client";
import { AppConstants } from '../../../../core/constants/app.constants';

export const movablePropertiesResolver: ResolveFn<PaginatedListOfMovablePropertyInfoResponse> = (route, state) => {
  let query = new GetMovablePropertiesQuery();
  query.code = route.queryParams['code'];
  query.brand = route.queryParams['brand'];
  query.bodyType = route.queryParams['bodyType'];
  query.releaseDateStart = route.queryParams['releaseDateStart'];
  query.releaseDateEnd = route.queryParams['releaseDateEnd'];
  query.vinCode = route.queryParams['vinCode'];
  query.type = route.queryParams['type'];
  query.registrationNumber = route.queryParams['registrationNumber'];
  query.verificationStatus = route.queryParams['verificationStatus'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(LostPropertiesService).getMovableProperties(query);
};
