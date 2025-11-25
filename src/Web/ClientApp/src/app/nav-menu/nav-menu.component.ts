import {Component, OnInit} from '@angular/core';
import {OidcSecurityService} from "angular-auth-oidc-client";
import { inject, effect } from '@angular/core';
import {MatIcon} from "@angular/material/icon";
import {Router, RouterLink, RouterLinkActive} from "@angular/router";
import {AsyncPipe, NgClass, NgIf} from "@angular/common";
import {MatButtonModule} from "@angular/material/button";
import {MatMenuModule} from "@angular/material/menu";
import { LanguageSupportService } from "../core/services/language-support.service";
import { UserStateService } from "../core/services/user-state.service";
import {TranslateModule} from "@ngx-translate/core";
import {AvatarService} from "../account/avatar.service";
import {UsersClient, VerificationStatus} from "../auth-api-client";
import {toSignal} from "@angular/core/rxjs-interop";
import {BreadcrumbComponent} from "../shared/breadcrumb/breadcrumb.component";

@Component({
  selector: 'app-nav-menu',
  standalone: true,
  templateUrl: './nav-menu.component.html',
  styleUrls: ['./nav-menu.component.scss'],
  imports: [
    MatIcon,
    RouterLink,
    NgClass,
    RouterLinkActive,
    AsyncPipe,
    MatButtonModule,
    MatMenuModule,
    NgIf,
    TranslateModule,
    BreadcrumbComponent
  ]
})
export class NavMenuComponent implements OnInit {
  isExpanded = false;
  oidcSecurityService = inject(OidcSecurityService);
  #userService = inject(UserStateService);
  #languageService = inject(LanguageSupportService);
  #router = inject(Router);
  languages = this.#languageService.languagesToDisplay;
  selectedLanguage = this.#languageService.currentLanguage;
  #avatar = inject(AvatarService);
  imageUrl = this.#avatar.imageUrl;
  #user = inject(UsersClient);

  user = this.#userService.user;

  ngOnInit() {
    this.#avatar.loadProfilePhoto();

    this.#user.users_GetUserInfo(this.#languageService.currentLanguageEnum)
      .subscribe(u => this.#userService.setUser(u));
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
    localStorage.setItem('logout', Date.now().toString());
    this.oidcSecurityService.logoff().subscribe();
  }

  toggle() {
    this.isExpanded = !this.isExpanded;
  }

  get isCustomer() {
    return this.user()?.roles.includes('Customer');
  }

  get isSuperAdmin() {
    return this.user()?.roles.includes('SuperAdmin');
  }

  get isPeopleActive() {
    return this.#router.url.startsWith('/admin/people');
  }

  get isLostPropertyActive(){
    return this.#router.url.startsWith('/admin/lost-properties');
  }

  get hasNotificationsPermission(){
    return this.user()?.roles.includes('SuperAdmin') || this.user()?.roles.includes('Admin')
      || this.user()?.roles.includes('Coordinator')
  }

  protected readonly VerificationStatus = VerificationStatus;
}
