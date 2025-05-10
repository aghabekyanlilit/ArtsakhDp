import {Component, Inject} from '@angular/core';
import {OidcSecurityService} from "angular-auth-oidc-client";
import { inject } from '@angular/core';
@Component({
  selector: 'app-nav-menu',
  templateUrl: './nav-menu.component.html',
  styleUrls: ['./nav-menu.component.scss']
})
export class NavMenuComponent {
  isExpanded = false;
  oidcSecurityService = inject(OidcSecurityService);
  user$ = this.oidcSecurityService.userData$;

  collapse() {
    this.isExpanded = false;
  }

  login() {
    this.oidcSecurityService.authorize();
  }
  logout() {
    this.oidcSecurityService.logoff().subscribe();
  }
  toggle() {
    this.isExpanded = !this.isExpanded;
  }
}
