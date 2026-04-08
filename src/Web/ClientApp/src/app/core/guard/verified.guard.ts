import {inject, Injectable} from '@angular/core';
import {ActivatedRouteSnapshot, CanActivate, Router, RouterStateSnapshot, UrlTree} from '@angular/router';
import {Observable, map} from 'rxjs';
import {LanguageSupportService} from "../services/language-support.service";
import { UsersClient, VerificationStatus } from '../../web-api-client';

@Injectable({
  providedIn: 'root'
})
export class VerifiedGuard implements CanActivate {

  constructor(
    private router: Router,
  ) {
  }

  #languageService = inject(LanguageSupportService);
  #user = inject(UsersClient);

/*  canActivate(): Observable<boolean> {
    return this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum).pipe(
      map(userData => {
        if (!userData.hasVerificationProgress && userData.roles.length === 1 && userData.roles.includes('User')) {
          this.router.navigate(['/head-data-form']);
        } else {
          this.router.navigate(['/home']);
        }
        return false;
      })
    )
  }*/

  canActivate(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): Observable<boolean | UrlTree> {
    return this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum).pipe(
      map(userData => {
        const needsHeadDataForm = (
          userData.verificationStatus == VerificationStatus.None &&
          userData.roles.length === 1 &&
          userData.roles.includes('Customer')
        );

        const currentPath = state.url.split('?')[0];
        const targetPath = '/person-details/head-data-form';

        if (needsHeadDataForm && currentPath !== targetPath && currentPath !== 'person-details/head-data-form') {
          const step = route.queryParams['step'] || 1;
          // redirect only if NOT already on head-data-form
          return this.router.createUrlTree([targetPath], { queryParams: { step } });
        }

        if (!needsHeadDataForm && state.url !== '/home') {
          // redirect only if NOT already on home
          return this.router.createUrlTree(['/home']);
        }

        // allow navigation if already on the correct route
        return true;
      })
    );
  }

}
