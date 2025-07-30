import {inject, Injectable} from '@angular/core';
import {
  BuildingsClient,
  CreateBuildingCommand, CreateLandCommand,
  LandsClient,
  PeopleClient,
  UpdateBuildingCommand, UpdateLandCommand
} from "../web-api-client";
import {LanguageSupportService} from "../core/services/language-support.service";
import {SnackbarService} from "../core/services/snackbar.service";
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";
import {TranslateService} from "@ngx-translate/core";

@Injectable({
  providedIn: 'root'
})
export class LostPropertiesService {
  #people = inject(PeopleClient);
  #buildings = inject(BuildingsClient);
  #lands = inject(LandsClient);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);

  //#region buildings
  createBuilding(command: CreateBuildingCommand){
    return this.#buildings.buildings_Create(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.buildingCreateSuccess'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.buildingCreateFailed'));
        return throwError(() => res.errors)
      })
    )
  }

  updateBuilding(command: UpdateBuildingCommand){
    return this.#buildings.buildings_Update(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.buildingUpdateSuccess'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.buildingUpdateFailed'));
        return throwError(() => res.errors)
      })
    )
  }

  getCoOwnerBySSN(ssn: string){
    return this.#people.people_GetCoOwnerBySocialCard(ssn, this.#languageService.currentLanguageEnum);
  }

  getUserBuildings(){
    return this.#buildings.buildings_GetUserBuildings(this.#languageService.currentLanguageEnum)
  }

  getBuildingById(id: string){
    return this.#buildings.buildings_GetById(id, this.#languageService.currentLanguageEnum);
  }
  //#endregion

  //#region lands
  createLand(command: CreateLandCommand){
    return this.#lands.lands_Create(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.landCreateSuccess'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.landCreateFailed'));
        return throwError(() => res.errors)
      })
    )
  }

  updateLand(command: UpdateLandCommand){
    return this.#lands.lands_Update(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.landUpdateSuccess'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.landUpdateFailed'));
        return throwError(() => res.errors)
      })
    )
  }

  getLandById(id: string){
    return this.#lands.lands_GetById(id, this.#languageService.currentLanguageEnum)
  }

  getUserLands(){
    return this.#lands.lands_GetUserLands(this.#languageService.currentLanguageEnum)
  }
  //#endregion
}
