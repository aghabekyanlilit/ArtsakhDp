import {inject, Injectable} from '@angular/core';
import {PeopleClient} from "../../web-api-client";
import {CustomersClient} from "../../auth-api-client";
import {CustomersResponse} from "../../resolvers/people/people.resolver";

@Injectable({
  providedIn: 'root'
})
export class PeopleService {

  #people = inject(PeopleClient);
  #customer = inject(CustomersClient);

  getPeople(query: CustomersResponse) {
    return this.#customer.customers_GetUsersByRegistrationStatus(
      query.registrationStatus,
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
    return this.#people.people_GetById(personId);
  }


}
