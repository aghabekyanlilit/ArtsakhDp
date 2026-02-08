import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {Observable} from "rxjs";
import {Language} from "../../auth-api-client";
import {PeopleService} from "../../admin/people/people.service";
import {IdentityDocumentType, PaginatedListOfPersonResponse, VerificationStatus,} from "../../web-api-client";
import { LanguageSupportService } from '../../core/services/language-support.service';
import { AppConstants } from '../../core/constants/app.constants';
export class CustomersResponse {
  status: VerificationStatus;
  language: Language | undefined;
  firstName: string;
  lastName: string;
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
  isDisabled: boolean;
  isUser?: boolean;
  showBaseOnly: boolean;
  pageNumber: number | undefined;
  pageSize: number | undefined
}
export const peopleResolver: ResolveFn<Observable<PaginatedListOfPersonResponse>> = (route, state) => {
  const languageService = inject(LanguageSupportService);

  let query: CustomersResponse = {
    status: route.queryParams['status'],
    language: route.queryParams['language'],
    firstName: route.queryParams['firstName'],
    lastName: route.queryParams['lastName'],
    middleName: route.queryParams['middleName'],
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
    isUser: route.queryParams['isUser'],
    showBaseOnly: route.queryParams['showBaseOnly'],
    pageNumber: !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1,
    pageSize: !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize
  }

  return inject(PeopleService).getPeople(query);
};
