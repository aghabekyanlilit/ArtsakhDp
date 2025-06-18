import {Injectable} from '@angular/core';
import {CanActivate, Route, Router} from '@angular/router';
import {OidcSecurityService} from 'angular-auth-oidc-client';
import {Observable, take} from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class PermissionGuard implements CanActivate {

  constructor(
    private router: Router,
    private oidcSecurityService: OidcSecurityService
  ) {
  }


  canActivate(route: Route): Observable<boolean> | Promise<boolean> | boolean {
    return this._handlePermission(`${route.data?.urlSegment}`);
  }

  private _handlePermission = async (url?: string) => {

    const user = await this.oidcSecurityService.userData$.pipe(take(1)).toPromise();
    const role = user?.userData.role;

    if (role !== 'User' && url === '/admin') {
      return true;
    }

    await this.router.navigateByUrl('/not-found');
    return true;
  }
}
