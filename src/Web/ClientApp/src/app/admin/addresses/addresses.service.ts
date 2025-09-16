import {inject, Injectable} from '@angular/core';
import {
  CommunitiesClient, CreateCommunityCommand, CreateProvinceCommand,
  CreateRepublicCommand,
  ProvincesClient,
  RepublicFilter,
  RepublicsClient, UpdateProvinceCommand,
  UpdateRepublicCommand
} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";

@Injectable({
  providedIn: 'root'
})
export class AddressesService {
  #republics = inject(RepublicsClient);
  #provinces = inject(ProvincesClient);
  #communities = inject(CommunitiesClient);
  #languageService = inject(LanguageSupportService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);


  //#region republics
  createRepublic(command: CreateRepublicCommand){
    return this.#republics.republics_Create(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.republicCreateSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.republicCreateFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  updateRepublic(command: UpdateRepublicCommand){
    return this.#republics.republics_Update(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.republicUpdateSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.republicUpdateFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  changeRepublicStatus(id: string){
    return this.#republics.republics_ChangeStatus(id).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.republicStatusChangeSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.republiStatusChangeFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  getRepublics(pageNumber, pageSize){
    return this.#republics
      .republics_GetPaginated(this.#languageService.currentLanguageEnum, RepublicFilter.All, pageNumber, pageSize)
  }

  getRepublicById(id: string){
    return this.#republics.republics_GetById(id);
  }
  //#endregion

  //#region provinces
  createProvince(command: CreateProvinceCommand){
    return this.#provinces.provinces_Create(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.provinceCreateSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.provinceCreateFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  updateProvince(command: UpdateProvinceCommand){
    return this.#provinces.provinces_Update(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.provinceUpdateSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.provinceUpdateFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  changProvinceStatus(id: string){
    return this.#provinces.provinces_ChangeStatus(id).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.provinceStatusChangeSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.provinceStatusChangeFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  getProvinces(pageNumber, pageSize){
    return this.#provinces.provinces_GetPaginated(this.#languageService.currentLanguageEnum, pageNumber, pageSize)
  }

  getProvincesByRepublic(republicId: string){
    return this.#provinces.provinces_GetByRepublicId(republicId, this.#languageService.currentLanguageEnum)
  }

  getProvinceById(id: string){
    return this.#provinces.provinces_GetById(id);
  }
  //#endregion

  //#region communities
  createCommunity(command: CreateCommunityCommand){
    return this.#communities.communities_Create(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.communityCreateSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.communityCreateFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  updateCommunity(command: CreateCommunityCommand){
    return this.#communities.communities_Update(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.communityUpdateSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.communityUpdateFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  changCommunityStatus(id: string){
    return this.#communities.communities_ChangeStatus(id).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.communityStatusChangeSucceeded'))
      ),
      catchError(res => {
        this.#snackbar.error(
          res.message ?? this.#translate.instant('messages.communityStatusChangeFailed')
        );
        return throwError(() => res.errors);
      })
    );
  }

  getCommunities(pageNumber, pageSize){
    return this.#communities.communities_GetPaginated(this.#languageService.currentLanguageEnum, pageNumber, pageSize)
  }

  getCommunityById(id: string){
    return this.#communities.communities_GetById(id);
  }
  //#endregion
}
