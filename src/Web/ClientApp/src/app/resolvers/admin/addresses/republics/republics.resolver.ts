import { ResolveFn } from '@angular/router';
import {AddressesService} from "../../../../admin/addresses/addresses.service";
import {inject} from "@angular/core";
import {PaginatedListOfRepublicResponse} from "../../../../web-api-client";

export const republicsResolver: ResolveFn<PaginatedListOfRepublicResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;

  return inject(AddressesService).getRepublics(pageNumber, pageSize);
};
