import {inject, Injectable} from '@angular/core';
import {RegisterEmployeeRequest, ResetPasswordRequest, UpdateEmployeeRequest, UserClient} from "../../auth-api-client";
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
  #user = inject(UserClient);
  #snackbar = inject(SnackbarService);

  create(command: RegisterEmployeeRequest) {
    return this.#user.user_RegisterEmployee(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.registrationSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.registrationFailed'));
        return throwError(() => res.errors)
      })
    );
  }
  update(command: UpdateEmployeeRequest) {
    return this.#user.user_UpdateEmployee(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.updateSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.updateFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  disable(userId: string) {
    return this.#user.user_DisableUser(userId).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.disableSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.disableFailed'));
        return throwError(() => res.errors)
      })
    );
  }
  enable(userId: string) {
    return this.#user.user_RestoreUser(userId).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.restoreSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.restoreFailed'));
        return throwError(() => res.errors)
      })
    );
  }
  resetPassword(command: ResetPasswordRequest) {
    return this.#user.user_ResetPassword(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.passwordResetSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.passwordResetFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  getById(userId: string){
    return this.#user.user_GetEmployeeById(userId);
  }

  getEmployees(queryParams: EmployeesResponse) {
    return this.#user.user_GetUsers(
      queryParams.isDisabled,
      queryParams.firstname,
      queryParams.lastname,
      queryParams.middlename,
      queryParams.phoneNumber,
      queryParams.email,
      queryParams.roles,
      queryParams.language,
      queryParams.pageNumber,
      queryParams.pageSize
    );
  }

}
