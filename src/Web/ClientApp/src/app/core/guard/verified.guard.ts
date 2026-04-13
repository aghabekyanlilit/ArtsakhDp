import {inject, Injectable} from '@angular/core';
import {ActivatedRouteSnapshot, CanActivate, Router, RouterStateSnapshot, UrlTree} from '@angular/router';
import {Observable, map} from 'rxjs';
import {LanguageSupportService} from "../services/language-support.service";
import { VerificationStatus } from '../../web-api-client';
import { UserStateService } from '../services/user-state.service';

@Injectable({
  providedIn: 'root'
})
export class VerifiedGuard implements CanActivate {

  constructor(
    private router: Router,
  ) {
  }

  #languageService = inject(LanguageSupportService);
  #userService = inject(UserStateService);

  canActivate(route: ActivatedRouteSnapshot, state: RouterStateSnapshot): Observable<boolean | UrlTree> {
    return this.#userService.loadUser().pipe(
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
