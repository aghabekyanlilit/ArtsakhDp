import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {LostPropertiesService} from "../../../lost-properties/lost-properties.service";
import {LandResponse} from "../../../web-api-client";

export const landsResolver: ResolveFn<LandResponse[]> = (route, state) => {
  return inject(LostPropertiesService).getUserLands();
};
