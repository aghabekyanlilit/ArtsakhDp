import {inject, Injectable} from '@angular/core';
import {
  CommunitiesClient, Language, ProvincesClient,
  RepublicFilter,
  RepublicsClient
} from "../../web-api-client";

@Injectable({
  providedIn: 'root'
})
export class AddressService {
  #republics = inject(RepublicsClient);
  #provinces = inject(ProvincesClient);
  #communities = inject(CommunitiesClient);

  getRepublics(language: Language, filter: RepublicFilter, pageNumber: number, pageSize: number) {
    return this.#republics.republics_GetPaginatedActive(language, filter, pageNumber, pageSize);
  }

  getProvincesByRepublic(republicId: any, language: any) {
    return this.#provinces.provinces_GetByRepublicId(republicId, language);
  }

  getCommunitiesByProvince(provinceId: string, language: Language, pageNumber: number, pageSize: number) {
    return this.#communities.communities_GetByProvince(provinceId, language, pageNumber, pageSize);
  }

}
