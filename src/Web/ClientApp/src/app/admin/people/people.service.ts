import {inject, Injectable} from '@angular/core';
import {
  ChangeVerificationStatusCommand,
  Language,
  PeopleClient,
  PersonRelationshipsClient,
  PersonTranslationDto
} from "../../web-api-client";
import {CustomersResponse} from "../../resolvers/people/people.resolver";
import {LanguageSupportService} from '../../core/services/language-support.service';
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";

@Injectable({
  providedIn: 'root'
})
export class PeopleService {

  #people = inject(PeopleClient);
  #personRelationships = inject(PersonRelationshipsClient);
  #language = inject(LanguageSupportService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);

  getPeople(query: CustomersResponse) {
    return this.#people.people_GetPeopleByFilter(
      query.status,
      null,
      null,
      query.firstName,
      query.lastName,
      query.middleName,
      query.phoneNumber,
      query.email,
      query.socialCard,
      query.identityDocumentType,
      query.identityDocumentNumber,
      query.birthdateStart,
      query.birthdateEnd,
      query.republicId,
      query.provinceId,
      query.communityId,
      query.streetAndNumber,
      query.isDisabled,
      query.isUser,
      query.pageNumber,
      query.pageSize);
  }

  getPersonDetails(personId: string) {
    return this.#people.people_GetById(personId, this.#language.currentLanguageEnum);
  }

  getPersonFormData(personId?: string | null) {
    const language = personId ? this.#language.currentLanguageEnum : null;
    return this.#people.people_GetPersonFormDataById(personId, language);
  }

  getPersonTranslations(personId: string) {
    return this.#people.people_GetPersonTranslations(personId);
  }

  getBySocialCard(language: Language, socialCard: string, birthdate: string) {
    return this.#people.people_GetBySocialCard(language, socialCard, birthdate)
  }

  translatePersonalData(personId: string, translations: PersonTranslationDto[]) {
    return this.#people.people_UpsertPersonTranslations(personId, translations).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.translationsSucceeded'))),
      catchError(res => {
        if (!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.translationsFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  getFamilyMemberDetailById(toPersonId: string, fromPersonId?: string) {
    return this.#personRelationships.personRelationships_GetFamilyMemberDetailById(fromPersonId, toPersonId);
  }

  changeVerificationStatus(cmd: ChangeVerificationStatusCommand) {
    return this.#people.people_ChangeVerificationStatus(cmd).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.statusChangeSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(this.#translate.instant('messages.statusChangeFailed'));
        return throwError(() => res.errors)
      })
    );
  }
}
