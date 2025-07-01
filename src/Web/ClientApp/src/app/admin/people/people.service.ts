import {inject, Injectable} from '@angular/core';
import {PeopleClient} from "../../web-api-client";
import {CustomersClient} from "../../auth-api-client";
import {CustomersResponse} from "../../resolvers/people/people.resolver";
import { LanguageSupportService } from '../../core/services/language-support.service';

@Injectable({
  providedIn: 'root'
})
export class PeopleService {

  #people = inject(PeopleClient);
  #customer = inject(CustomersClient);
  #language = inject(LanguageSupportService);

  getPeople(query: CustomersResponse) {
    return this.#customer.customers_GetUsersByProgressStatus(
      query.userProgressStatus,
      query.language,
      query.firstname,
      query.lastname,
      query.middlename,
      query.phoneNumber,
      query.email,
      query.socialCard,
      query.identityDocumentType,
      query.identityDocumentNumber,
      query.birthdateStart,
      query.birthdateEnd,
      query.republicId,
      query.provinceId,
      query.communityId,
      query.streetAndNumber,
      query.pageNumber,
      query.pageSize);
  }

  getPersonDetails(personId: string) {
    return this.#people.people_GetById(personId, this.#language.currentLanguageEnum);
  }
}
