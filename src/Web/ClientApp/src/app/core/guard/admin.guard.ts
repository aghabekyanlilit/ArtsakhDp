import {Injectable} from '@angular/core';
import {CanActivate, Route, Router} from '@angular/router';
import {OidcSecurityService} from 'angular-auth-oidc-client';
import {Observable, take} from 'rxjs';
import { ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';

@Injectable({
  providedIn: 'root'
})

export class AdminGuard implements CanActivate {

  constructor(
    private router: Router,
    private oidcSecurityService: OidcSecurityService
  ) { }

  async canActivate(
    route: ActivatedRouteSnapshot,
    state: RouterStateSnapshot
  ): Promise<boolean> {

    const user = await this.oidcSecurityService.userData$
      .pipe(take(1))
      .toPromise();

    const role = user?.userData?.role;

    const url = state.url;

    console.log('role:', role);
    console.log('url:', url);

    if (role !== 'Customer' && url.startsWith('/admin')) {
      return true;
    }

    await this.router.navigateByUrl('/not-found');
    return false;
  }
}
