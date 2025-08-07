import { ResolveFn } from '@angular/router';
import {Observable} from "rxjs";
import {inject} from "@angular/core";
import {PeopleService} from "../../admin/people/people.service";
import {FamilyMemberDetailResponse} from "../../web-api-client";

export const familyMemberResolver:  ResolveFn<Observable<FamilyMemberDetailResponse>> = (route, state) => {
  let personId = route.params['personId'];
  return inject(PeopleService).getFamilyMemberDetailById(personId);
};
