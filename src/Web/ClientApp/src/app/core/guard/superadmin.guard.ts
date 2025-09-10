import { CanActivateFn } from '@angular/router';
import {inject} from "@angular/core";
import {OidcSecurityService} from "angular-auth-oidc-client";
import {map} from "rxjs/operators";

export const superAdminGuard: CanActivateFn = (route, state) => {
  const oidcSecurityService = inject(OidcSecurityService);

  return oidcSecurityService.userData$.pipe(
    map(res => {
      console.log(res)
      return res.userData['role'] == 'SuperAdmin';
    })
  );
};
