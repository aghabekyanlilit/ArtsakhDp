import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {AddressesService} from "../../../../admin/addresses/addresses.service";
import {PaginatedListOfCommunityResponse} from "../../../../web-api-client";

export const communitiesResolver: ResolveFn<PaginatedListOfCommunityResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;

  return inject(AddressesService).getCommunities(pageNumber, pageSize);
};
