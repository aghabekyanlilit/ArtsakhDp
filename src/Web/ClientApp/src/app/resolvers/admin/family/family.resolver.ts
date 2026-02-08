import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {FamilyService, GetFamilyHeadsQuery} from "../../../admin/family/family.service";
import {PaginatedListOfFamilyHeadResponse} from "../../../web-api-client";
import { AppConstants } from '../../../core/constants/app.constants';

export const familyResolver: ResolveFn<PaginatedListOfFamilyHeadResponse> = (route, state) => {
  let query = new GetFamilyHeadsQuery();
  query.firstname = route.queryParams['firstname'];
  query.lastname = route.queryParams['lastname'];
  query.middleName = route.queryParams['middleName'];
  query.phoneNumber = route.queryParams['phoneNumber'];
  query.email = route.queryParams['email'];
  query.socialCard = route.queryParams['socialCard'];
  query.identityDocumentType = route.queryParams['identityDocumentType'];
  query.identityDocumentNumber = route.queryParams['identityDocumentNumber'];
  query.birthdateStart = route.queryParams['birthdateStart'];
  query.birthdateEnd = route.queryParams['birthdateEnd'];
  query.republicId = route.queryParams['republicId'];
  query.provinceId = route.queryParams['provinceId'];
  query.communityId = route.queryParams['communityId'];
  query.streetAndNumber = route.queryParams['streetAndNumber'];
  query.verificationStatus = route.queryParams['verificationStatus'];
  query.minFamilyMembersCount = route.queryParams['minFamilyMembersCount'];
  query.maxFamilyMembersCount = route.queryParams['maxFamilyMembersCount'];
  query.pageNumber= !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(FamilyService).getFamilyHeads(query);
};
