import { ResolveFn } from '@angular/router';
import {Observable} from "rxjs";
import {inject} from "@angular/core";
import {PeopleService} from "../../admin/people/people.service";
import {FamilyMemberDetailResponse} from "../../web-api-client";

export const familyMemberResolver:  ResolveFn<Observable<FamilyMemberDetailResponse>> = (route, state) => {
  const toPersonId = route.params['toPersonId'];
  const fromPersonId = route.queryParams['fromPersonId'] || null;

  return inject(PeopleService).getFamilyMemberDetailById(toPersonId, fromPersonId);
};
