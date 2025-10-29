import {inject, Injectable} from '@angular/core';
import {IdentityDocumentType, PersonRelationshipsClient} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";

export class GetFamilyHeadsQuery{
  firstname: string;
  lastname: string;
  middleName: string;
  phoneNumber: string;
  email: string;
  socialCard: string;
  identityDocumentType: IdentityDocumentType;
  identityDocumentNumber: string;
  birthdateStart: string;
  birthdateEnd: string;
  republicId: string;
  provinceId: string;
  communityId: string;
  streetAndNumber: string;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root'
})
export class FamilyService {
  #personRelationships = inject(PersonRelationshipsClient);
  #languageService = inject(LanguageSupportService);

  getFamilyHeads(query: GetFamilyHeadsQuery){
    return this.#personRelationships.personRelationships_GetFamilyHeads(this.#languageService.currentLanguageEnum,
      query.firstname, query.lastname, query.middleName, query.phoneNumber, query.email, query.socialCard,
      query.identityDocumentType, query.identityDocumentNumber, query.birthdateStart, query.birthdateEnd,
      query.republicId, query.provinceId, query.communityId, query.streetAndNumber, null, null, null, query.pageNumber, query.pageSize);
  }
}
