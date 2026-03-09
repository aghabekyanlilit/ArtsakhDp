import {ResolveFn} from '@angular/router';
import {Observable} from "rxjs";
import {EmployeesService} from "../../admin/employees/employees.service";
import {inject} from "@angular/core";
import { LanguageSupportService } from '../../core/services/language-support.service';
import { AppConstants } from '../../core/constants/app.constants';
import { Language, PaginatedListOfUserResponse } from '../../web-api-client';

export interface EmployeesResponse {
  isDisabled: boolean | undefined,
  firstName: string | null | undefined,
  lastName: string | null | undefined,
  middleName: string | null | undefined,
  phoneNumber: string | null | undefined,
  email: string | null | undefined,
  roles: string[] | null | undefined,
  language: Language | undefined,
  pageNumber: number | undefined,
  pageSize: number | undefined
}

//export const employeesResolver: ResolveFn<boolean> = (route, state) => {
export const employeesResolver: ResolveFn<Observable<PaginatedListOfUserResponse>> = (route, state) => {
  const languageService = inject(LanguageSupportService);

  let query: EmployeesResponse = {
    isDisabled: route.queryParams['isDisabled'] ? route.queryParams['isDisabled'] : route.data['isDisabled'],
    firstName: route.queryParams['firstName'],
    lastName: route.queryParams['lastName'],
    middleName: route.queryParams['middleName'],
    phoneNumber: route.queryParams['phoneNumber'],
    email: route.queryParams['email'],
    roles: route.queryParams['roles'],
    language: languageService.currentLanguageEnum,
    pageNumber: !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1,
    pageSize: !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize
  }

  return inject(EmployeesService).getEmployees(query);
};
