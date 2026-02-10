import { Injectable } from '@angular/core';
import {CanActivate, Router} from '@angular/router';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { Observable, map, take } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class RedirectGuard implements CanActivate {

  constructor(
    private router: Router,
    private oidcSecurityService: OidcSecurityService
  ) {}

  canActivate(): Observable<boolean> {

    return this.oidcSecurityService.userData$.pipe(
      take(1),
      map(userData => {
        const role = userData?.userData?.role;

        if (!role) {
          this.router.navigate(['/login']); // or another fallback
          return false;
        }

        if (role === 'Customer') {
          this.router.navigate(['/client']);
        } else {
          this.router.navigate(['/admin']);
        }

        return false; // return false to prevent continuing current route
      })
    );
  }

}
