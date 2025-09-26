import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {LostPropertiesService} from "../../../lost-properties/lost-properties.service";
import {BuildingResponse} from "../../../web-api-client";

export const buildingsResolver: ResolveFn<BuildingResponse[]> = (route, state) => {
  console.log("aaaaaaaaa");
  return inject(LostPropertiesService).getUserBuildings();
};
