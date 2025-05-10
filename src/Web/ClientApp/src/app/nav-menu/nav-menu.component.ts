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
  oidcSecurityService = inject(OidcSecurityService)

  collapse() {
    this.isExpanded = false;
  }

  login() {
    this.oidcSecurityService.authorize();
  }
  toggle() {
    this.isExpanded = !this.isExpanded;
  }
}
