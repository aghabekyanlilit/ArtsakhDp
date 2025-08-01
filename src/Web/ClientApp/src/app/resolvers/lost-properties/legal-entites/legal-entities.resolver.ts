import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {LostPropertiesService} from "../../../lost-properties/lost-properties.service";
import {LegalPersonResponse} from "../../../web-api-client";

export const legalEntitiesResolver: ResolveFn<LegalPersonResponse[]> = (route, state) => {
  return inject(LostPropertiesService).getUserLegalEntities();
};
