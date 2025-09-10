import { ResolveFn } from '@angular/router';
import {Observable} from "rxjs";
import {inject} from "@angular/core";
import {PeopleService} from "../../admin/people/people.service";
import { PersonDetailResponse } from '../../web-api-client';

export const profileResolver: ResolveFn<Observable<PersonDetailResponse>> = (route, state) => {
  return inject(PeopleService).getProfileDetails();
};
