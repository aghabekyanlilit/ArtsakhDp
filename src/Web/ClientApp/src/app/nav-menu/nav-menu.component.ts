import { Component, OnInit, signal } from '@angular/core';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { inject } from '@angular/core';
import { MatIcon } from '@angular/material/icon';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { NgClass } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { LanguageSupportService } from '../core/services/language-support.service';
import { UserStateService } from '../core/services/user-state.service';
import { TranslateModule } from '@ngx-translate/core';
import { AvatarService } from '../account/avatar.service';
import { BreadcrumbComponent } from '../shared/breadcrumb/breadcrumb.component';
import { MatTooltip } from '@angular/material/tooltip';
import { UnreadMessagesService } from '../core/services/unread-messages.service';
import { NotificationBellComponent } from './notification-bell/notification-bell.component';
import { MatBadge } from '@angular/material/badge';
import { UsersClient, VerificationStatus } from '../web-api-client';
import { MatDivider } from '@angular/material/divider';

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
    MatButtonModule,
    MatMenuModule,
    TranslateModule,
    BreadcrumbComponent,
    MatTooltip,
    NotificationBellComponent,
    MatBadge,
    MatDivider,
  ],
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
  #unreadService = inject(UnreadMessagesService);

  user = this.#userService.user;
  readonly unreadCount = this.#unreadService.count; //signal<number>(0);
  readonly error = signal<boolean>(false);

  ngOnInit() {
    this.#avatar.loadProfilePhoto();

    this.#user
      .users_GetUserInfo(this.#languageService.currentLanguageEnum)
      .subscribe((u) => this.#userService.setUser(u));

    this.#unreadService.init();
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

  // 1. MONITORING ACTIVE STATE
  get isAuditActive() {
    return (
      this.#router.url.startsWith('/admin/action-history') ||
      this.#router.url.startsWith('/admin/audit')
    );
  }

  // 2. PEOPLE ACTIVE STATE (Combined all human-related routes)
  get isPeopleMenuActive() {
    return (
      this.#router.url.startsWith('/admin/people') ||
      this.#router.url.startsWith('/admin/employees') ||
      this.#router.url.startsWith('/admin/co-owners') ||
      this.#router.url.startsWith('/admin/family') ||
      this.#router.url.startsWith('/admin/groups')
    );
  }

  // 3. RESOURCES ACTIVE STATE (Combined Lost Property and Addresses)
  get isResourcesMenuActive() {
    return this.isAddressesActive;
  }

  // Helpers for Resources
  get isAddressesActive() {
    return this.#router.url.startsWith('/admin/addresses');
  }

  // 4. COMMUNICATIONS ACTIVE STATE (Combined News and Notifications)
  get isCommunicationsMenuActive() {
    return this.isNotificationsActive || this.#router.url.startsWith('/admin/news');
  }

  // Helper for Communications
  get isNotificationsActive() {
    return (
      this.#router.url.startsWith('/admin/notifications') ||
      this.#router.url.startsWith('/admin/group-notifications') ||
      this.#router.url.startsWith('/admin/technical') ||
      this.#router.url.startsWith('/admin/personal')
    );
  }

  get hasNotificationsPermission() {
    return (
      this.user()?.roles.includes('SuperAdmin') ||
      this.user()?.roles.includes('Admin') ||
      this.user()?.roles.includes('Coordinator')
    );
  }

  get homeParams() {
    const url = new URL(window.location.href);
    const step = url.searchParams.get('step');
    return step ? { step } : {};
  }

  protected readonly VerificationStatus = VerificationStatus;
}
