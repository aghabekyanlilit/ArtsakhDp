import {inject, Injectable} from '@angular/core';
import {catchError, tap} from "rxjs/operators";
import {throwError} from "rxjs";
import {DisableUserCommand, UsersClient} from "../../auth-api-client";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";

@Injectable({
  providedIn: 'root'
})
export class UserService {

  constructor() { }
  #user = inject(UsersClient);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);


  disable(command: DisableUserCommand) {
    return this.#user.users_DisableUser(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.disableSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.disableFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  enable(userId: string) {
    return this.#user.users_RestoreUser(userId).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.restoreSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.restoreFailed'));
        return throwError(() => res.errors)
      })
    );
  }
}
