import {inject, Injectable} from '@angular/core';
import {
  BuildingsClient, BuildingType,
  LandsClient, LandType,
  LegalPeopleClient,
  MovablePropertiesClient, MovablePropertyType, OrganizationType, VerificationStatus
} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";

export class LostPropertiesQuery{
  verificationStatus: VerificationStatus;
  pageNumber: number;
  pageSize: number;
}

export class GetBuildingsQuery extends LostPropertiesQuery{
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

  getBuildings(query: GetBuildingsQuery){
    return this.#buildings.buildings_GetPaginated(this.#languageService.currentLanguageEnum, query.certificateNumber,
      query.minArea, query.maxArea, query.buildingType, query.republicId, query.provinceId, query.communityId,
      query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  getBuildingById(id: string){
    return this.#buildings.buildings_GetById(id, this.#languageService.currentLanguageEnum);
  }

  getLands(query: GetLandsQuery){
    return this.#lands.lands_GetPaginated(this.#languageService.currentLanguageEnum, query.certificateNumber,
      query.minArea, query.maxArea, query.landType, query.republicId, query.provinceId, query.communityId,
      query.streetAndNumber, query.verificationStatus, query.pageNumber, query.pageSize);
  }

  getLandById(id: string){
    return this.#lands.lands_GetById(id, this.#languageService.currentLanguageEnum)
  }

  getLegalEntities(query: GetLegalEntitiesQuery){
    return this.#legalEntities.legalPeople_GetPaginated(this.#languageService.currentLanguageEnum, query.name,
      query.taxNumber, query.organizationType, query.registrationNumber, query.registrationDateStart,
      query.registrationDateEnd, query.minOwnershipPercentage, query.maxOwnershipPercentage, query.republicId,
      query.provinceId, query.communityId, query.streetAndNumber, query.verificationStatus, query.pageNumber,
      query.pageSize);
  }

  getLegalEntityById(id: string){
    return this.#legalEntities.legalPeople_GetById(id, this.#languageService.currentLanguageEnum)
  }

  getMovableProperties(query: GetMovablePropertiesQuery){
    return this.#movableProperties.movableProperties_GetPaginated(query.brand, query.bodyType, query.releaseDateStart,
      query.releaseDateEnd, query.vinCode, query.registrationNumber, query.type, query.verificationStatus,
      query.pageNumber, query.pageSize);
  }

  getMovablePropertyById(id: string){
    return this.#movableProperties.movableProperties_GetById(id, this.#languageService.currentLanguageEnum);
  }
}
