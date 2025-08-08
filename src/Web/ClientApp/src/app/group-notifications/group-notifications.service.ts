import {inject, Injectable} from '@angular/core';
import {
  CommunitiesClient, CreateNotificationByFilterRequest, CreateTechnicalNotificationRequest, Gender,
  Language, NotificationsClient,
  PeopleClient,
  ProvincesClient,
  RepublicsClient, TechnicalNotificationsClient,
  UserProgressStatus
} from "../web-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {SnackbarService} from "../core/services/snackbar.service";
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";
import {TranslateService} from "@ngx-translate/core";

export class GetReceiversQuery{
  birthdateStart: string | null;
  birthdateEnd: string | null;
  status: UserProgressStatus | null;
  gender: Gender | null;
  registrationAddressRepublicId: string | null;
  registrationAddressProvinceId: string | null;
  registrationAddressCommunityId: string | null;
  residentialAddressRepublicId: string | null;
  residentialAddressProvinceId: string | null;
  residentialAddressCommunityId: string | null;
  birthplaceRepublicId: string | null;
  birthplaceProvinceId: string | null;
  birthplaceCommunityId: string | null;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root'
})
export class GroupNotificationsService {
  #languageService = inject(LanguageSupportService);
  #people = inject(PeopleClient);
  #republics = inject(RepublicsClient);
  #communities = inject(CommunitiesClient);
  #provinces = inject(ProvincesClient);
  #snackbar = inject(SnackbarService);
  #notifications = inject(NotificationsClient);
  #translate = inject(TranslateService);

  getReceivers(query: GetReceiversQuery){
    return this.#people.people_GetPeopleForNotification(this.#languageService.currentLanguageEnum, query.birthdateStart,
      query.birthdateEnd, query.gender, query.status, query.registrationAddressRepublicId,
      query.registrationAddressProvinceId, query.registrationAddressCommunityId, query.residentialAddressRepublicId,
      query.residentialAddressProvinceId, query.residentialAddressCommunityId, query.birthplaceRepublicId,
      query.birthplaceProvinceId, query.birthplaceCommunityId, query.pageNumber, query.pageSize);
  }

  getRepublics(){
    return this.#republics.republics_GetPaginatedActive(this.#languageService.currentLanguageEnum, false,
      1, 1000);
  }

  getProvinces(){
    return this.#provinces.provinces_GetActivePaginated(this.#languageService.currentLanguageEnum, 1, 1000);
  }

  getCommunities(){
    return this.#communities.communities_GetActivePaginated(this.#languageService.currentLanguageEnum,
      1, 1000);
  }

  getNotifications(title, createdStart, createdEnd, sendingType = [], pageNumber: number, pageSize: number){
    return this.#notifications.notifications_GetPaginated(title, createdStart, createdEnd, sendingType, pageNumber, pageSize)
  }

  getNotificationById(id){
    return this.#notifications.notifications_GetById(id, this.#languageService.currentLanguageEnum);
  }

  createNotification(command: CreateNotificationByFilterRequest){
    return this.#notifications.notifications_CreateByFilter(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.notificationCreateSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.notificationCreateFailed'));
        return throwError(() => res.errors)
      })
    )
  }
}
