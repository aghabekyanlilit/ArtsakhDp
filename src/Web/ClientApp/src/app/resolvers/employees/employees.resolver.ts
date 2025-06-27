import {ResolveFn} from '@angular/router';
import {Language, PaginatedListOfUserResponse} from "../../auth-api-client";
import {Observable} from "rxjs";
import {EmployeesService} from "../../admin/employees/employees.service";
import {inject} from "@angular/core";
import { LanguageSupportService } from '../../core/services/language-support.service';

export interface EmployeesResponse {
  isDisabled: boolean | undefined,
  firstname: string | null | undefined,
  lastname: string | null | undefined,
  middlename: string | null | undefined,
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
    firstname: route.queryParams['firstname'],
    lastname: route.queryParams['lastname'],
    middlename: route.queryParams['middlename'],
    phoneNumber: route.queryParams['phoneNumber'],
    email: route.queryParams['email'],
    roles: route.queryParams['roles'],
    language: languageService.currentLanguageEnum,
    pageNumber: !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1,
    pageSize: !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : 5
  }

  return inject(EmployeesService).getEmployees(query);
};
