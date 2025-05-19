import {Component, Inject} from '@angular/core';
import {OidcSecurityService} from "angular-auth-oidc-client";
import { inject } from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {RouterLink, RouterLinkActive} from "@angular/router";
import {AsyncPipe, NgClass, NgIf} from "@angular/common";
import {MatButtonModule, MatIconButton} from "@angular/material/button";
import {MatMenuModule} from "@angular/material/menu";
import {LanguageSupportService} from "../core/services/language-support.service";
import {TranslateModule} from "@ngx-translate/core";

@Component({
  selector: 'app-nav-menu',
  standalone: true,
  templateUrl: './nav-menu.component.html',
  styleUrls: ['./nav-menu.component.scss'],
  imports: [MatIcon, RouterLink, NgClass, RouterLinkActive, AsyncPipe, MatButtonModule, MatMenuModule, NgIf, TranslateModule]
})
export class NavMenuComponent {
  isExpanded = false;
  oidcSecurityService = inject(OidcSecurityService);
  user$ = this.oidcSecurityService.userData$;

  _languageService = inject(LanguageSupportService);
  languages = this._languageService.languagesToDisplay;
  selectedLanguage = this._languageService.currentLanguage;

  setLanguage(language: string) {
    this.selectedLanguage = language;
    this._languageService.currentLanguage = language;
  }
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
