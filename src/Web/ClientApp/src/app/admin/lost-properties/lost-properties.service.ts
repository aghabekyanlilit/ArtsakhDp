import {inject, Injectable} from '@angular/core';
import {
  BuildingsClient, BuildingType, ChangeVerificationStatusCommand,
  LandsClient, LandType,
  LegalPeopleClient,
  MovablePropertiesClient, MovablePropertyType, OrganizationType, VerificationStatus
} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {catchError, tap} from "rxjs/operators";
import {Observable, throwError} from "rxjs";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";
import {InformationType} from "../../auth-api-client";

export class LostPropertiesQuery{
  verificationStatus: VerificationStatus;
  pageNumber: number;
  pageSize: number;
}

export class GetBuildingsQuery extends LostPropertiesQuery{
  code: string;
  certificateNumber: string;
  minArea: number;
  maxArea: number;
  buildingType: BuildingType;
  republicId: string;
  provinceId: string;
  communityId: string;
  streetAndNumber: string;
}

export class GetLandsQuery extends LostPropertiesQuery{
  code: string;
  certificateNumber: string;
  minArea: number;
  maxArea: number;
  landType: LandType;
  republicId: string;
  provinceId: string;
  communityId: string;
  streetAndNumber: string;
}

export class GetLegalEntitiesQuery extends LostPropertiesQuery{
  code: string;
  name: string;
  taxNumber: string;
  organizationType: OrganizationType;
  registrationNumber: string;
  registrationDateStart: string;
  registrationDateEnd: string;
  minOwnershipPercentage: number;
  maxOwnershipPercentage: number;
  republicId: string;
  provinceId: string;
  communityId: string;
  streetAndNumber: string;
}

export class GetMovablePropertiesQuery extends LostPropertiesQuery{
  code: string;
  brand: string;
  bodyType: string;
  releaseDateStart: string;
  releaseDateEnd: string;
  vinCode: string;
  registrationNumber: string;
  type: MovablePropertyType
}

@Injectable({
  providedIn: 'root'
})
export class LostPropertiesService {
  #buildings = inject(BuildingsClient);
  #lands = inject(LandsClient);
  #movableProperties = inject(MovablePropertiesClient);
  #legalEntities = inject(LegalPeopleClient);
  #languageService = inject(LanguageSupportService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);

  changeStatus(
    type: InformationType,
    command: ChangeVerificationStatusCommand
  ) {
    let action: (c: ChangeVerificationStatusCommand) => Observable<any>;

    switch (type) {
      case InformationType.Building:
        action = this.#buildings.buildings_ChangeStatus.bind(this.#buildings);
        break;

      case InformationType.Land:
        action = this.#lands.lands_ChangeStatus.bind(this.#lands);
        break;

      case InformationType.MovableProperty:
        action = this.#movableProperties.movableProperties_ChangeStatus.bind(this.#movableProperties);
        break;

      case InformationType.LegalPerson:
        action = this.#legalEntities.legalPeople_ChangeStatus.bind(this.#legalEntities);
        break;
    }

    return action(command).pipe(
      tap(() =>
        this.#snackbar.success(this.#translate.instant('messages.statusChangeSucceeded'))
      ),
      catchError(res => {
        if (!res.errors) {
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.statusChangeFailed')
          );
        }
        return throwError(() => res.errors);
      })
    );
  }

  getBuildings(query: GetBuildingsQuery) {
    return this.#buildings.buildings_GetPaginated(this.#languageService.currentLanguageEnum, query.code, query.certificateNumber,
      query.minArea, query.maxArea, query.buildingType, query.republicId, query.provinceId, query.communityId,
      query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  exportBuildings(query: GetBuildingsQuery){
    return this.#buildings.buildings_ExportBuildingsByFilter(this.#languageService.currentLanguageEnum, query.code,
      query.certificateNumber, query.minArea, query.maxArea, query.buildingType, query.republicId, query.provinceId,
      query.communityId, query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  getBuildingById(id: string){
    return this.#buildings.buildings_GetById(id, this.#languageService.currentLanguageEnum);
  }

  getLands(query: GetLandsQuery){
    return this.#lands.lands_GetPaginated(this.#languageService.currentLanguageEnum, query.code, query.certificateNumber,
      query.minArea, query.maxArea, query.landType, query.republicId, query.provinceId, query.communityId,
      query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  exportLands(query: GetLandsQuery){
    return this.#lands.lands_ExportLandsByFilter(this.#languageService.currentLanguageEnum, query.code,
      query.certificateNumber, query.minArea, query.maxArea, query.landType, query.republicId, query.provinceId,
      query.communityId, query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize)
  }

  getLandById(id: string){
    return this.#lands.lands_GetById(id, this.#languageService.currentLanguageEnum)
  }

  getLegalEntities(query: GetLegalEntitiesQuery){
    return this.#legalEntities.legalPeople_GetPaginated(this.#languageService.currentLanguageEnum, query.code, query.name,
      query.taxNumber, query.organizationType, query.registrationNumber, query.registrationDateStart,
      query.registrationDateEnd, query.minOwnershipPercentage, query.maxOwnershipPercentage, query.republicId,
      query.provinceId, query.communityId, query.streetAndNumber, query.verificationStatus, query.pageNumber,
      query.pageSize);
  }

  exportLegalEntities(query: GetLegalEntitiesQuery){
    return this.#legalEntities.legalPeople_ExportLegalPeopleByFilter(this.#languageService.currentLanguageEnum,
      query.code, query.name, query.taxNumber, query.organizationType, query.registrationNumber, query.registrationDateStart,
      query.registrationDateEnd, query.minOwnershipPercentage, query.maxOwnershipPercentage, query.republicId,
      query.provinceId, query.communityId, query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  getLegalEntityById(id: string){
    return this.#legalEntities.legalPeople_GetById(id, this.#languageService.currentLanguageEnum)
  }

  getMovableProperties(query: GetMovablePropertiesQuery){
    return this.#movableProperties.movableProperties_GetPaginated(this.#languageService.currentLanguageEnum, query.code,
      query.brand, query.bodyType, query.releaseDateStart, query.releaseDateEnd, query.vinCode, query.registrationNumber,
      query.type, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  exportMovableProperties(query: GetMovablePropertiesQuery){
    return this.#movableProperties.movableProperties_ExportMovablePropertiesByFilter(this.#languageService.currentLanguageEnum,
      query.code, query.brand, query.bodyType, query.releaseDateStart, query.releaseDateEnd, query.vinCode,
      query.registrationNumber, query.type, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  getMovablePropertyById(id: string){
    return this.#movableProperties.movableProperties_GetById(id, this.#languageService.currentLanguageEnum);
  }

  //#region data-for-user
  getCoOwnedBuildings(personId: string){
    return this.#buildings.buildings_GetCoOwnedBuildings(personId, this.#languageService.currentLanguageEnum);
  }
  getCoOwnedLands(personId: string){
    return this.#lands.lands_GetCoOwnedLands(personId, this.#languageService.currentLanguageEnum);
  }
  getCoOwnedMovableProperties(personId: string){
    return this.#movableProperties.movableProperties_GetCoOwnedMovableProperties(personId, this.#languageService.currentLanguageEnum);
  }
  getCoOwnedLegalPeople(personId: string){
    return this.#legalEntities.legalPeople_GetCoOwnedLegalPeople(personId, this.#languageService.currentLanguageEnum);
  }
  //#endregion

  //#region data-family-properties
  getFamilyBuildings(personId: string){
    return this.#buildings.buildings_GetFamilyBuildings(personId, this.#languageService.currentLanguageEnum);
  }
  getFamilyLands(personId: string){
    return this.#lands.lands_GetFamilyLands(personId, this.#languageService.currentLanguageEnum);
  }
  getFamilyMovableProperties(personId: string){
    return this.#movableProperties
      .movableProperties_GetFamilyMovableProperties(personId, this.#languageService.currentLanguageEnum);
  }
  getFamilyLegalPeople(personId: string){
    return this.#legalEntities.legalPeople_GetFamilyLegalPeople(personId, this.#languageService.currentLanguageEnum);
  }
  //#endregion
}
