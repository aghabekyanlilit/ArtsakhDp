import {DestroyRef, inject, Injectable, signal} from '@angular/core';
import {catchError, tap} from "rxjs/operators";
import {Observable, of, take, throwError} from "rxjs";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslateService} from "@ngx-translate/core";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {UserStateService} from "../../core/services/user-state.service";
import {takeUntilDestroyed, toSignal} from "@angular/core/rxjs-interop";
import { DisableUserCommand, UsersClient } from '../../web-api-client';

@Injectable({
  providedIn: 'root'
})
export class UserService {
  #usersClient = inject(UsersClient);
  #userService = inject(UserStateService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);
  #destroyRef = inject(DestroyRef);
  user = null;

  getUser(){
    return this.#userService.loadUser().pipe(
      tap(res => this.user = res as any),
    );
  }

  disable(command: DisableUserCommand) {
    return this.#usersClient.users_DisableUser(command).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.disableSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.disableFailed'));
        return throwError(() => res.errors)
      })
    );
  }

  enable(userId: string) {
    return this.#usersClient.users_RestoreUser(userId).pipe(
      tap(_ => this.#snackbar.success(this.#translate.instant('messages.restoreSucceeded'))),
      catchError(res => {
        if(!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.restoreFailed'));
        return throwError(() => res.errors)
      })
    );
  }
}
