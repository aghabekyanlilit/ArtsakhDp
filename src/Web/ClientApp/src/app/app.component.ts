import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';

import {
  NavigationCancel,
  NavigationEnd,
  NavigationError,
  NavigationStart,
  Router,
} from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs/operators';
import { UserService } from './admin/user/user.service';
import { LanguageSupportService } from './core/services/language-support.service';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { SnackbarService } from './core/services/snackbar.service';
import { TranslateService } from '@ngx-translate/core';
import { LoaderService } from './core/services/loader.service';
@Component({
  selector: 'app-root',
  templateUrl: './app.component.html',
})
export class AppComponent implements OnInit {
  title = 'app';
  private readonly router = inject(Router);
  private readonly users = inject(UserService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly languageService = inject(LanguageSupportService);
  private readonly snackbar = inject(SnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly loader = inject(LoaderService);

  constructor(private oidcSecurityService: OidcSecurityService) {
    window.addEventListener('storage', (event) => {
      if (event.key === 'logout') {
        this.oidcSecurityService.logoffLocal();
        localStorage.removeItem('logout');
      }
    });
  }

  ngOnInit() {
    this.users
      .getUser()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((user) => {
          if (
            !localStorage.getItem('selectedLanguage') &&
            user?.preferredLanguage
          ) {
            this.languageService.currentLanguage =
              this.languageService.convertEnumToString(user?.preferredLanguage);
          }
        }),
      )
      .subscribe();

    this.router.events
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((event) => {
          if (event instanceof NavigationStart) {
            this.loader.show();
          } else if (
            event instanceof NavigationEnd ||
            event instanceof NavigationCancel ||
            event instanceof NavigationError
          ) {
            this.loader.hide();
          }
        }),
      )
      .subscribe();

    window.addEventListener('offline', () => {
      this.snackbar.error(this.translate.instant('serverErrors.offline'));
    });
  }
}
