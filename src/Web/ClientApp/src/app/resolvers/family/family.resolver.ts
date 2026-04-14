import { inject } from '@angular/core';
import { ResolveFn } from '@angular/router';
import { Observable, concatMap, map, tap } from 'rxjs';
import { FamilyPageResponse, FamilyParticipationResponse, PersonRelationshipsClient } from '../../web-api-client';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { UserStateService } from '../../core/services/user-state.service';
import { BreadcrumbService } from '../../shared/breadcrumb/breadcrumb.service';

export interface FamilyResolverData {
  familyPage: FamilyPageResponse;
  participations: FamilyParticipationResponse[];
}

export const familyResolver: ResolveFn<Observable<FamilyResolverData>> = (route, state) => {
  const personRelationships = inject(PersonRelationshipsClient);
  const languageSupport = inject(LanguageSupportService);
  const user = inject(UserStateService).user;
  const breadcrumb = inject(BreadcrumbService);

  const isCustomer = user()?.roles.includes('Customer');
  const lang = !isCustomer ? languageSupport.currentLanguageEnum : undefined;
  
  // The route parameter could be 'id' if the route expects an ID
  const idValue = route.params['id'] || route.paramMap.get('id') || null;

  let familyPageResult: FamilyPageResponse;

  return personRelationships.personRelationships_GetFamilyPage(idValue, lang).pipe(
    tap((res) => {
      familyPageResult = res;
      const fullName = `${res.head.firstName} ${res.head.lastName}`;
      breadcrumb.setPersonName(fullName);
    }),
    concatMap(() => personRelationships.personRelationships_GetPersonFamilyParticipations(idValue)),
    map((participations) => ({
      familyPage: familyPageResult,
      participations: participations,
    }))
  );
};
