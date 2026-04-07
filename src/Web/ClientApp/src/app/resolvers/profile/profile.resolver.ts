import { ResolveFn } from '@angular/router';
import { Observable } from 'rxjs';
import { inject } from '@angular/core';
import { PeopleService } from '../../admin/people/people.service';
import { PersonDetailResponse } from '../../web-api-client';

export const profileResolver: ResolveFn<Observable<PersonDetailResponse>> = (route, state) => {
  const personId =
    route.paramMap.get('personId') ??
    route.paramMap.get('id') ??
    route.parent?.paramMap.get('personId') ??
    route.parent?.paramMap.get('id') ??
    route.parent?.parent?.paramMap.get('personId') ??
    route.parent?.parent?.paramMap.get('id') ??
    route.queryParams['id'] ??
    null;
  return inject(PeopleService).getPersonFormData(personId);
};
