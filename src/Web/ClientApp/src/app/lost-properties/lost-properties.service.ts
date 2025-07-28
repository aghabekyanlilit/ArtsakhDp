import {inject, Injectable} from '@angular/core';
import {BuildingsClient, CreateBuildingCommand, PeopleClient} from "../web-api-client";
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
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);

  getCoOwnerBySSN(ssn: string){
    return this.#people.people_GetCoOwnerBySocialCard(ssn, this.#languageService.currentLanguageEnum);
  }

  getBuildings(pageNumber: number, pageSize: number){
    return this.#buildings.buildings_GetPaginated(this.#languageService.currentLanguageEnum, pageNumber, pageSize)
  }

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
}
