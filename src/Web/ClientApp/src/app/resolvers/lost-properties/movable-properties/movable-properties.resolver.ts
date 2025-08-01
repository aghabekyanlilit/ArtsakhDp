import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {LostPropertiesService} from "../../../lost-properties/lost-properties.service";
import {MovablePropertyResponse} from "../../../web-api-client";

export const movablePropertiesResolver: ResolveFn<MovablePropertyResponse[]> = (route, state) => {
  return inject(LostPropertiesService).getUserMovableProperties();
};
