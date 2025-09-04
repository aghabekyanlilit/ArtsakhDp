import {Component, computed, Inject, OnInit} from '@angular/core';
import {OidcSecurityService} from "angular-auth-oidc-client";
import {inject} from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {RouterLink, RouterLinkActive} from "@angular/router";
import {AsyncPipe, NgClass, NgIf} from "@angular/common";
import {MatButtonModule} from "@angular/material/button";
import {MatMenuModule} from "@angular/material/menu";
import {LanguageSupportService} from "../core/services/language-support.service";
import {TranslateModule} from "@ngx-translate/core";
import {AvatarService} from "../account/avatar.service";
import {UsersClient, VerificationStatus} from "../auth-api-client";
import {toSignal} from "@angular/core/rxjs-interop";

@Component({
  selector: 'app-nav-menu',
  standalone: true,
  templateUrl: './nav-menu.component.html',
  styleUrls: ['./nav-menu.component.scss'],
  imports: [MatIcon, RouterLink, NgClass, RouterLinkActive, AsyncPipe, MatButtonModule, MatMenuModule, NgIf, TranslateModule]
})
export class NavMenuComponent implements OnInit {
  isExpanded = false;
  oidcSecurityService = inject(OidcSecurityService);
  //user$ = this.oidcSecurityService.userData$;

  #languageService = inject(LanguageSupportService);
  languages = this.#languageService.languagesToDisplay;
  selectedLanguage = this.#languageService.currentLanguage;
  #avatar = inject(AvatarService);
  imageUrl = this.#avatar.imageUrl;
  #user = inject(UsersClient);
  private user$ = computed(() =>
    this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum)
  );
  user = toSignal(this.user$(), {initialValue: null});
  ngOnInit() {
    this.#avatar.loadProfilePhoto();
  }
  setLanguage(language: string) {
    this.selectedLanguage = language;
    this.#languageService.currentLanguage = language;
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

  get isCustomer() {
    return this.user()?.roles.includes('User');
  }

  get isSuperAdmin() {
    return this.user()?.roles.includes('SuperAdmin');
  }

  protected readonly VerificationStatus = VerificationStatus;
}
