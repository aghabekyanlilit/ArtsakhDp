import {ResolveFn} from '@angular/router';
import {Observable} from "rxjs";
import {
  PaginatedListOfVerificationStatusHistoryResponse,
  VerificationStatusHistoriesClient
} from "../../../web-api-client";
import {inject} from "@angular/core";
import {LanguageSupportService} from "../../../core/services/language-support.service";


export const statusHistoryResolver: ResolveFn<Observable<PaginatedListOfVerificationStatusHistoryResponse>> = (route, state) => {
  const languageService = inject(LanguageSupportService);
  const statusHistory = inject(VerificationStatusHistoriesClient)
  return statusHistory.verificationStatusHistories_GetHistoryByEntityId(
    route.params['personId'],
    languageService.currentLanguageEnum,
    !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1,
    !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5);
}
