import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {LostPropertiesService} from "../../../lost-properties/lost-properties.service";
import {PaginatedListOfBuildingResponse} from "../../../web-api-client";

export const buildingsResolver: ResolveFn<PaginatedListOfBuildingResponse> = (route, state) => {
  let pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  let pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5;

  return inject(LostPropertiesService).getBuildings(pageNumber, pageSize);
};
