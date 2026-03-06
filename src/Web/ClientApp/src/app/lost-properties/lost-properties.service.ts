import { inject, Injectable } from '@angular/core';
import {
  BuildingsClient,
  CoOwnersClient,
  CreateBuildingCommand,
  CreateLandCommand,
  CreateLegalPersonCommand,
  CreateMovablePropertyCommand,
  LandsClient,
  LegalPeopleClient,
  MovablePropertiesClient,
  CreateCoOwnerCommand,
  UpdateBuildingCommand,
  UpdateLandCommand,
  UpdateLegalPersonCommand,
  UpdateMovablePropertyCommand,
} from '../web-api-client';
import { LanguageSupportService } from '../core/services/language-support.service';
import { SnackbarService } from '../core/services/snackbar.service';
import { catchError, tap } from 'rxjs/operators';
import { throwError } from 'rxjs';
import { TranslateService } from '@ngx-translate/core';

@Injectable({
  providedIn: 'root',
})
export class LostPropertiesService {
  #coOwner = inject(CoOwnersClient);
  #buildings = inject(BuildingsClient);
  #lands = inject(LandsClient);
  #movableProperties = inject(MovablePropertiesClient);
  #legalEntities = inject(LegalPeopleClient);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);

  createCoOwner(command: CreateCoOwnerCommand) {
    return this.#coOwner.coOwners_CreateCoOwner(command).pipe(
      tap((_) => this.#snackbar.success(this.#translate.instant('messages.coOwnerCreateSuccess'))),
      catchError((res) => {
        console.log(res);
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.coOwnerCreateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  //#region buildings
  createBuilding(command: CreateBuildingCommand) {
    return this.#buildings.buildings_Create(command).pipe(
      tap((_) =>
        this.#snackbar.success(this.#translate.instant('messages.buildingCreateSucceeded')),
      ),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.buildingCreateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  updateBuilding(command: UpdateBuildingCommand) {
    return this.#buildings.buildings_Update(command).pipe(
      tap((_) =>
        this.#snackbar.success(this.#translate.instant('messages.buildingUpdateSucceeded')),
      ),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.buildingUpdateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  getCoOwnerBySSN(ssn: string, birthdate: string, personId: string = '') {
    return this.#coOwner.coOwners_GetCoOwnerBySocialCard(
      this.#languageService.currentLanguageEnum,
      ssn,
      birthdate,
      personId,
    );
  }

  getUserBuildings(personId = null, legalPersonId = null) {
    return this.#buildings.buildings_GetUserBuildings(
      personId,
      legalPersonId,
      this.#languageService.currentLanguageEnum,
    );
  }

  getBuildingById(id: string) {
    return this.#buildings.buildings_GetById(id, this.#languageService.currentLanguageEnum);
  }
  //#endregion

  //#region lands
  createLand(command: CreateLandCommand) {
    return this.#lands.lands_Create(command).pipe(
      tap((_) => this.#snackbar.success(this.#translate.instant('messages.landCreateSucceeded'))),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.landCreateFailed'));
        return throwError(() => res.errors);
      }),
    );
  }

  updateLand(command: UpdateLandCommand) {
    return this.#lands.lands_Update(command).pipe(
      tap((_) => this.#snackbar.success(this.#translate.instant('messages.landUpdateSucceeded'))),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.landUpdateFailed'));
        return throwError(() => res.errors);
      }),
    );
  }

  getLandById(id: string) {
    return this.#lands.lands_GetById(id, this.#languageService.currentLanguageEnum);
  }

  getUserLands(personId = null, legalPersonId = null) {
    return this.#lands.lands_GetUserLands(
      personId,
      legalPersonId,
      this.#languageService.currentLanguageEnum,
    );
  }
  //#endregion

  //#region movableProperties
  createMovableProperty(command: CreateMovablePropertyCommand) {
    return this.#movableProperties.movableProperties_Create(command).pipe(
      tap((_) =>
        this.#snackbar.success(this.#translate.instant('messages.movablePropertyCreateSucceeded')),
      ),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.movablePropertyCreateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  updateMovableProperty(command: UpdateMovablePropertyCommand) {
    return this.#movableProperties.movableProperties_Update(command).pipe(
      tap((_) =>
        this.#snackbar.success(this.#translate.instant('messages.movablePropertyUpdateSucceeded')),
      ),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.movablePropertyUpdateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  getMovablePropertyById(id: string) {
    return this.#movableProperties.movableProperties_GetById(
      id,
      this.#languageService.currentLanguageEnum,
    );
  }

  getUserMovableProperties(personId = null, legalPersonId = null) {
    return this.#movableProperties.movableProperties_GetUserMovableProperties(
      personId,
      legalPersonId,
      this.#languageService.currentLanguageEnum,
    );
  }
  //#endregion

  //#region legalEntities
  createLegalEntity(command: CreateLegalPersonCommand) {
    return this.#legalEntities.legalPeople_Create(command).pipe(
      tap((_) =>
        this.#snackbar.success(this.#translate.instant('messages.legalEntityCreateSucceeded')),
      ),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.legalEntityCreateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  updateLegalEntity(command: UpdateLegalPersonCommand) {
    return this.#legalEntities.legalPeople_Update(command).pipe(
      tap((_) =>
        this.#snackbar.success(this.#translate.instant('messages.legalEntityUpdateSucceeded')),
      ),
      catchError((res) => {
        if (!res.errors)
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.legalEntityUpdateFailed'),
          );
        return throwError(() => res.errors);
      }),
    );
  }

  getLegalEntityById(id: string) {
    return this.#legalEntities.legalPeople_GetById(id, this.#languageService.currentLanguageEnum);
  }

  getUserLegalEntities(personId = null) {
    return this.#legalEntities.legalPeople_GetUserLegalPeople(
      personId,
      this.#languageService.currentLanguageEnum,
    );
  }
  //#endregion
}
