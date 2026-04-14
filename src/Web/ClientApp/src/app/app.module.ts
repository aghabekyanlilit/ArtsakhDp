import { BrowserModule } from '@angular/platform-browser';
import { APP_ID, APP_INITIALIZER, importProvidersFrom, inject, NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import {
  HTTP_INTERCEPTORS,
  HttpClient,
  provideHttpClient,
  withInterceptorsFromDi,
  withInterceptors,
} from '@angular/common/http';
import { ModalModule } from 'ngx-bootstrap/modal';
import { AppComponent } from './app.component';
import { NavMenuComponent } from './nav-menu/nav-menu.component';
import { HomeComponent } from './home/home.component';
import { AuthorizeInterceptor } from 'src/api-authorization/authorize.interceptor';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { AuthModule, LogLevel } from 'angular-auth-oidc-client';
import { AppInitializeService } from './core/app-init.service';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { TranslateLoader, TranslateModule } from '@ngx-translate/core';
import { LanguageSupportService } from './core/services/language-support.service';
import { TranslateHttpLoader } from '@ngx-translate/http-loader';
import { CustomMatPaginatorIntl } from './core/paginator-intl';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { FileSelectorComponent } from './shared/file-selector/file-selector.component';
import { routes } from './app.routes';
import { registerLocaleData } from '@angular/common';
import localeHy from '@angular/common/locales/hy';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { LoaderComponent } from './shared/loader/loader.component';
import { UserService } from './admin/user/user.service';
import { firstValueFrom } from 'rxjs';
import { environment } from '../environments/environment';
import { TechnicalNoitificationPopupComponent } from './shared/technical-noitification-popup/technical-noitification-popup.component';
import { MatButton } from '@angular/material/button';
import { StatisticsComponent } from './admin/statistics/statistics.component';
import { NetworkInterceptor } from './core/interceptors/network.interceptor';
import { MAT_DATE_LOCALE } from '@angular/material/core';
import { provideMomentDateAdapter } from '@angular/material-moment-adapter';
import { PageLoaderComponent } from './shared/page-loader/page-loader.component';

registerLocaleData(localeHy, 'hy-AM');

export function appInitialize(appInitializeService: AppInitializeService) {
  return (): Promise<any> => {
    return appInitializeService.Init();
  };
}

export function createTranslateLoader(http: HttpClient) {
  return new TranslateHttpLoader(http, './assets/i18n/', '.json');
}

export function initializeLanguageService(languageService: LanguageSupportService): () => void {
  return () => languageService.initLanguage();
}

@NgModule({
  declarations: [AppComponent, HomeComponent],
  bootstrap: [AppComponent],
  imports: [
    BrowserModule,
    RouterModule.forRoot(routes, {
      bindToComponentInputs: true,
      onSameUrlNavigation: 'reload',
    }),
    AuthModule.forRoot({
      config: {
        authority: environment.auth_url,
        redirectUrl: window.location.origin,
        postLogoutRedirectUri: window.location.origin,
        clientId: 'client_web',
        scope: 'openid client offline_access',
        responseType: 'code',
        silentRenew: true,
        renewTimeBeforeTokenExpiresInSeconds: 10,
        ignoreNonceAfterRefresh: true,
        useRefreshToken: true,
        autoUserInfo: false,
        historyCleanupOff: false,
        logLevel: LogLevel.Debug,
        renewUserInfoAfterTokenRenew: true,
      },
    }),
    BrowserAnimationsModule,
    ModalModule.forRoot(),
    NavMenuComponent,
    TranslateModule,
    FileSelectorComponent,
    MatProgressSpinner,
    LoaderComponent,
    TechnicalNoitificationPopupComponent,
    MatButton,
    StatisticsComponent,
    PageLoaderComponent,
  ],
  providers: [
    AppInitializeService,
    {
      provide: APP_INITIALIZER,
      useFactory: appInitialize,
      deps: [AppInitializeService],
      multi: true,
    },
    {
      provide: APP_INITIALIZER,
      useFactory: initializeLanguageService,
      deps: [LanguageSupportService],
      multi: true,
    },
    { provide: APP_ID, useValue: 'ng-cli-universal' },
    { provide: HTTP_INTERCEPTORS, useClass: AuthorizeInterceptor, multi: true },
    { provide: HTTP_INTERCEPTORS, useClass: NetworkInterceptor, multi: true },
    { provide: MatPaginatorIntl, useClass: CustomMatPaginatorIntl },
    provideMomentDateAdapter(),
    {
      provide: MAT_DATE_LOCALE,
      useFactory: (languageService: LanguageSupportService) => languageService.localeMappingValue,
      deps: [LanguageSupportService],
    },
    provideHttpClient(withInterceptorsFromDi()),
    provideAnimationsAsync(),
    importProvidersFrom(
      TranslateModule.forRoot({
        loader: {
          provide: TranslateLoader,
          useFactory: createTranslateLoader,
          deps: [HttpClient],
        },
      }),
    ),
  ],
})
export class AppModule {}
