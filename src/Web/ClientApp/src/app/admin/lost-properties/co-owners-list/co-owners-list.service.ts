import {inject, Injectable} from '@angular/core';
import {CoOwnersClient} from "../../../web-api-client";
import {LanguageSupportService} from "../../../core/services/language-support.service";

export class GetCoOwnersListQuery{
  firstName: string;
  lastName: string;
  middleName: string;
  socialCard: string;
  birthdateStart: string;
  birthdateEnd: string;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root'
})
export class CoOwnersListService {
  private coOwnersClient = inject(CoOwnersClient);
  private languageService = inject(LanguageSupportService);

  getCoOwnersList(query: GetCoOwnersListQuery){
    return this.coOwnersClient.coOwners_GetCoOwners(this.languageService.currentLanguageEnum, query.firstName,
      query.lastName, query.middleName, query.socialCard, query.birthdateStart, query.birthdateEnd, query.pageNumber,
      query.pageSize);
  }
}
