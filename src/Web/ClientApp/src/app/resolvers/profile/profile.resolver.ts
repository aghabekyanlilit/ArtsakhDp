import { ResolveFn } from '@angular/router';
import {Observable} from "rxjs";
import {inject} from "@angular/core";
import {PersonProfileResponse} from "../../web-api-client";
import {PeopleService} from "../../admin/people/people.service";

export const profileResolver: ResolveFn<Observable<PersonProfileResponse>> = (route, state) => {
  return inject(PeopleService).getProfileDetails();
};
