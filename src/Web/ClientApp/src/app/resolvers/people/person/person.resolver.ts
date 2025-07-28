import { ResolveFn } from '@angular/router';
import {Observable} from "rxjs";
import {inject} from "@angular/core";
import {PersonDetailResponse} from "../../../web-api-client";
import {PeopleService} from "../../../admin/people/people.service";

export const personResolver:  ResolveFn<Observable<PersonDetailResponse>> = (route, state) => {
  let personId = route.params['personId'];
  return inject(PeopleService).getPersonDetails(personId);
};
