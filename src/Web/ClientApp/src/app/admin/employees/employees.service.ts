import { inject, Injectable } from '@angular/core';
import { AuthClient, EmployeesClient, RegisterEmployeeCommand, ResetPasswordCommand, UpdateEmployeeCommand, UsersClient } from "../../auth-api-client";
import {SnackbarService} from "../../core/services/snackbar.service";
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";
import {TranslateService} from "@ngx-translate/core";
import {EmployeesResponse} from "../../resolvers/employees/employees.resolver";

@Injectable({
  providedIn: 'root'
})
export class EmployeesService {
  #translate = inject(TranslateService);
  #employee = inject(EmployeesClient);
  #auth = inject(AuthClient);
  #snackbar = inject(SnackbarService);

  create(command: RegisterEmployeeCommand) {
    return this.#employee.employees_RegisterEmployee(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.registrationSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.registrationFailed'));
        return throwError(() => res.errors)
      })
    );
  }
  update(command: UpdateEmployeeCommand) {
    return this.#employee.employees_UpdateEmployee(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.updateSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.updateFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  resetPassword(command: ResetPasswordCommand) {
    return this.#auth.auth_ResetPassword(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.passwordResetSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.passwordResetFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  getById(userId: string) {
    return this.#employee.employees_GetEmployeeById(userId);
  }

  getEmployees(queryParams: EmployeesResponse) {
    return this.#employee.employees_GetUsers(
      queryParams.isDisabled,
      queryParams.firstName,
      queryParams.lastName,
      queryParams.middleName,
      queryParams.phoneNumber,
      queryParams.email,
      queryParams.roles,
      queryParams.language,
      queryParams.pageNumber,
      queryParams.pageSize
    );
  }

}
