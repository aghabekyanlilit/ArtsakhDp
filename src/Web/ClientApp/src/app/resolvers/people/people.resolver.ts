import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {Observable} from "rxjs";
import {Language, PaginatedListOfCustomerResponse, UserProgressStatus} from "../../auth-api-client";
import {PeopleService} from "../../admin/people/people.service";
import {IdentityDocumentType} from "../../web-api-client";
import { LanguageSupportService } from '../../core/services/language-support.service';
export interface CustomersResponse {

  userProgressStatus: UserProgressStatus | undefined,
  language: Language | undefined,
  firstname: string,
  lastname: string,
  middlename: string,
  phoneNumber: string,
  email: string,
  socialCard: string,
  identityDocumentType: IdentityDocumentType,
  identityDocumentNumber: string,
  birthdateStart: string,
  birthdateEnd: string,
  republicId: string,
  provinceId: string,
  communityId: string,
  streetAndNumber: string,
  isDisabled: boolean,
  pageNumber: number | undefined,
  pageSize: number | undefined
}
export const peopleResolver: ResolveFn<Observable<PaginatedListOfCustomerResponse>> = (route, state) => {
  const languageService = inject(LanguageSupportService);

  let query: CustomersResponse = {
    userProgressStatus: route.queryParams['userProgressStatus'] ? route.queryParams['userProgressStatus'] : route.data['userProgressStatus'],
    language: languageService.currentLanguageEnum,
    firstname: route.queryParams['firstname'],
    lastname: route.queryParams['lastname'],
    middlename: route.queryParams['middlename'],
    phoneNumber: route.queryParams['phoneNumber'],
    email: route.queryParams['email'],
    socialCard: route.queryParams['socialCard'],
    identityDocumentType: route.queryParams['identityDocumentType'],
    identityDocumentNumber: route.queryParams['identityDocumentNumber'],
    birthdateStart: route.queryParams['birthdateStart'],
    birthdateEnd: route.queryParams['birthdateEnd'],
    republicId: route.queryParams['republicId'],
    provinceId: route.queryParams['provinceId'],
    communityId: route.queryParams['communityId'],
    streetAndNumber: route.queryParams['streetAndNumber'],
    isDisabled: route.data['isDisabled'] ? route.data['isDisabled'] : false,
    pageNumber: !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1,
    pageSize: !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5
  }

  return inject(PeopleService).getPeople(query);
};
