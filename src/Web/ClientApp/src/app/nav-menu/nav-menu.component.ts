import { AfterViewInit, Component, OnInit, signal } from '@angular/core';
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
import { UsersClient, VerificationStatus } from '../auth-api-client';
import { BreadcrumbComponent } from '../shared/breadcrumb/breadcrumb.component';
import { ConversationsClient } from '../web-api-client';
import { catchError, tap } from 'rxjs/operators';
import { EMPTY, shareReplay, Subject, takeUntil } from 'rxjs';
import { MatTooltip } from '@angular/material/tooltip';
import { UnreadMessagesService } from '../core/services/unread-messages.service';
import { HubService } from '../core/services/hub.service';
import { NotificationBellComponent } from './notification-bell/notification-bell.component';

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
  #conversationsService = inject(ConversationsClient);
  #unreadService = inject(UnreadMessagesService);
  private _onDestroy = new Subject<void>();

  user = this.#userService.user;
  readonly unreadCount = this.#unreadService.unreadCount; //signal<number>(0);
  readonly error = signal<boolean>(false);

  #hub = inject(HubService);
  private receiveMessage$ = this.#hub
    .listenToEvent$('ReceiveMessage')
    .pipe(shareReplay({ bufferSize: 1, refCount: true }));
  ngOnInit() {
    this.#avatar.loadProfilePhoto();

    this.#user
      .users_GetUserInfo(this.#languageService.currentLanguageEnum)
      .subscribe((u) => this.#userService.setUser(u));

    this.getUnreadCount();

    this.receiveMessage$
      .pipe(takeUntil(this._onDestroy))
      .subscribe(() => this.#unreadService.increment());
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

  get isLostPropertyActive() {
    return this.#router.url.startsWith('/admin/lost-properties');
  }

  get hasNotificationsPermission() {
    return (
      this.user()?.roles.includes('SuperAdmin') ||
      this.user()?.roles.includes('Admin') ||
      this.user()?.roles.includes('Coordinator')
    );
  }

  getUnreadCount() {
    this.#conversationsService
      .conversations_GetUnreadCount()
      .pipe(
        takeUntil(this._onDestroy),
        tap((count) => this.unreadCount.set(count)),
        catchError((_) => {
          this.error.set(true);
          return EMPTY;
        }),
      )
      .subscribe();
  }

  protected readonly VerificationStatus = VerificationStatus;
}
