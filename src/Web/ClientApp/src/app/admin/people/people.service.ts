import {inject, Injectable} from '@angular/core';
import {
  ChangeVerificationStatusCommand,
  Language, MergePeopleCommand,
  PeopleCommandsClient,
  PeopleQueriesClient, PersonMergeClient,
  PersonRelationshipsClient,
  PersonTranslationDto,
} from "../../web-api-client";
import {CustomersResponse} from "../../resolvers/people/people.resolver";
import {LanguageSupportService} from '../../core/services/language-support.service';
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";

export class GetRemovedPeopleQuery{
  firstName: string;
  lastName: string;
  middleName: string;
  socialCard: string;
  birthdateStart: string;
  birthdateEnd: string;
  pageNumber: number;
  pageSize: number;
}

export class GetMergeHistoryQuery{
  socialCard: string;
  oldSocialCard: string;
  personFirstName: string;
  personLastName: string;
  fromDate: string;
  toDate: string;
  userFirstName: string;
  userLastName: string;
  userEmail: string;
  pageNumber: number;
  pageSize: number;
}

@Injectable({
  providedIn: 'root'
})
export class PeopleService {

  #peopleCommands = inject(PeopleCommandsClient);
  #peopleQueries = inject(PeopleQueriesClient);
  #personMerge = inject(PersonMergeClient);
  #personRelationships = inject(PersonRelationshipsClient);
  #language = inject(LanguageSupportService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);

  getPeople(query: CustomersResponse) {
    return this.#peopleQueries.peopleQueries_GetPeopleByFilter(
      query.status,
      null,
      query.language,
      query.showBaseOnly,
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

  getPersonDetails(personId?: string, fromPersonId?: string) {
    return this.#peopleQueries.peopleQueries_GetById(fromPersonId, personId, this.#language.currentLanguageEnum);
  }

  getPersonFormData(personId?: string | null) {
    const language = personId ? this.#language.currentLanguageEnum : null;
    return this.#peopleQueries.peopleQueries_GetPersonFormDataById(personId, language);
  }

  getPersonTranslations(personId: string) {
    return this.#peopleQueries.peopleQueries_GetPersonTranslations(personId);
  }

  getByIdentity(language: Language, socialCard: string, birthdate: string) {
    return this.#peopleQueries.peopleQueries_GetByIdentity(language, socialCard, null, birthdate)
  }

  getBySSN(ssn: string){
    return this.#peopleQueries.peopleQueries_GetBySocialCard(this.#languageService.currentLanguageEnum, ssn)
  }

  getMergeHistory(query: GetMergeHistoryQuery) {
    return this.#personMerge.personMerge_GetPaginated(this.#languageService.currentLanguageEnum, query.socialCard, query.oldSocialCard,
      query.personFirstName, query.personLastName, query.fromDate, query.toDate, query.userFirstName, query.userLastName,
      query.userEmail, query.pageNumber, query.pageSize)
  }

  getRemovedPeople(query: GetRemovedPeopleQuery){
    return this.#peopleQueries.peopleQueries_GetOrphanedPeople(this.#languageService.currentLanguageEnum,
      query.firstName, query.lastName, query.middleName, query.socialCard, query.birthdateStart, query.birthdateEnd,
      query.pageNumber, query.pageSize);
  }

  exportPeople(query: CustomersResponse){
    console.log(query.isUser)
    return this.#peopleQueries.peopleQueries_ExportPeopleByFilter(query.status, this.#languageService.currentLanguageEnum, query.language, query.showBaseOnly,
      query.firstName, query.lastName, query.middleName, query.phoneNumber, query.email, query.socialCard,
      query.identityDocumentType, query.identityDocumentNumber, query.birthdateStart, query.birthdateEnd,
      query.republicId, query.provinceId, query.communityId, query.streetAndNumber, query.isDisabled, query.isUser,
      query.pageNumber, query.pageSize)
  }

  mergePeople(command: MergePeopleCommand){
    return this.#personMerge.personMerge_MergePeople(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.peopleMergeSucceeded'))),
      catchError(res => {
        if (!res.errors) {
          const messageKey = res.message ? `serverErrors.${res.message}` : 'messages.peopleMergeFailed';
          const translatedMessage = this.#translate.instant(messageKey);

          this.#snackbar.error(translatedMessage);
        }
        return throwError(() => res.errors)
      })
    );
  }

  translatePersonalData(personId: string, translations: PersonTranslationDto[]) {
    return this.#peopleCommands.peopleCommands_UpsertPersonTranslations(personId, translations).pipe(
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
    return this.#peopleCommands.peopleCommands_ChangeVerificationStatus(cmd).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.statusChangeSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(this.#translate.instant('messages.statusChangeFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  getPersonNameAndPhoto(personId: string, language: Language) {
    return this.#peopleQueries.peopleQueries_GetPersonNameAndPhoto(personId, language);
  }
}
