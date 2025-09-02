import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {AddressesService} from "../../../../admin/addresses/addresses.service";
import {PaginatedListOfProvinceResponse} from "../../../../web-api-client";

export const provincesResolver: ResolveFn<PaginatedListOfProvinceResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;

  return inject(AddressesService).getProvinces(pageNumber, pageSize);
};
