import {DestroyRef, inject, Injectable, signal} from '@angular/core';
import {catchError, tap} from "rxjs/operators";
import {Observable, throwError} from "rxjs";
import {DisableUserCommand, UserInfoResponse, UsersClient} from "../../auth-api-client";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";

@Injectable({
  providedIn: 'root'
})
export class UserService {
  #user = inject(UsersClient);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);
  #destroyRef = inject(DestroyRef);
  user = null;

  getUser(){
    this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum).pipe(
      takeUntilDestroyed(this.#destroyRef),
      tap(res => {
        this.user = res;
      })
    ).subscribe()
  }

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
