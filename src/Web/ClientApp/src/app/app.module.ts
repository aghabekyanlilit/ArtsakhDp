import {BrowserModule} from '@angular/platform-browser';
import {APP_ID, APP_INITIALIZER, importProvidersFrom, NgModule} from '@angular/core';
import {RouterModule} from '@angular/router';
import {HTTP_INTERCEPTORS, HttpClient, provideHttpClient, withInterceptorsFromDi} from '@angular/common/http';
import {ModalModule} from 'ngx-bootstrap/modal';
import {AppComponent} from './app.component';
import {NavMenuComponent} from './nav-menu/nav-menu.component';
import {HomeComponent} from './home/home.component';
import {AuthorizeInterceptor} from 'src/api-authorization/authorize.interceptor';
import {BrowserAnimationsModule} from '@angular/platform-browser/animations';
import {AuthModule, LogLevel} from "angular-auth-oidc-client";
import {AppInitializeService} from "./core/app-init.service";
import {provideAnimationsAsync} from '@angular/platform-browser/animations/async';
import {TranslateLoader, TranslateModule} from "@ngx-translate/core";
import {LanguageSupportService} from "./core/services/language-support.service";
import {TranslateHttpLoader} from "@ngx-translate/http-loader";
import {CustomMatPaginatorIntl} from "./core/paginator-intl";
import {MatPaginatorIntl} from "@angular/material/paginator";
import {IDENTITY_API_BASE_URL} from "./auth-api-client";
import {NotFoundComponent} from "./error-pages/not-found/not-found.component";
import {FileSelectorComponent} from "./shared/file-selector/file-selector.component";
import {AccountComponent} from "./account/account.component";
import {HeadDataFormComponent} from "./head-data-form/head-data-form.component";
import {FamilyComponent} from "./family/family.component";
import {FamilyMemberFormComponent} from "./family/family-member-form/family-member-form.component";
import {LostPropertiesComponent} from "./lost-properties/lost-properties.component";
import {BuildingsComponent} from "./lost-properties/buildings/buildings.component";
import {BuildingUpsertComponent} from "./lost-properties/buildings/building-upsert/building-upsert.component";
import {LandsComponent} from "./lost-properties/lands/lands.component";
import {LandUpsertComponent} from "./lost-properties/lands/land-upsert/land-upsert.component";
import {MovablePropertiesComponent} from "./lost-properties/movable-properties/movable-properties.component";
import {
  MovablePropertyUpsertComponent
} from "./lost-properties/movable-properties/movable-property-upsert/movable-property-upsert.component";
import {LegalEntitiesComponent} from "./lost-properties/legal-entities/legal-entities.component";
import {
  LegalEntityUpsertComponent
} from "./lost-properties/legal-entities/legal-entity-upsert/legal-entity-upsert.component";
import {PersonInfoComponent} from "./shared/person-info/person-info.component";

export function appInitialize(appInitializeService: AppInitializeService) {
  return (): Promise<any> => {
    return appInitializeService.Init();
  }
}

export function createTranslateLoader(http: HttpClient) {
  return new TranslateHttpLoader(http, './assets/i18n/', '.json');
}

export function initializeLanguageService(languageService: LanguageSupportService): () => void {
  return () => languageService.initLanguage();
}

@NgModule({
  declarations: [
    AppComponent,
    HomeComponent
  ],
  bootstrap: [AppComponent],
  imports: [
    BrowserModule,
    RouterModule.forRoot([
      {
        path: '',
        /*canActivate: [RedirectGuard],*/
        component: HomeComponent,
        pathMatch: 'full'
      },
      {path: 'account', component: AccountComponent},
      {path: 'head-data-form', component: HeadDataFormComponent},
      {path: 'family', component: FamilyComponent},
      {path: 'family/family-member-form', component: FamilyMemberFormComponent},
      {path: 'lost-properties', component: LostPropertiesComponent},
      {path: 'lost-properties/buildings', component: BuildingsComponent},
      {path: 'lost-properties/buildings/create', component: BuildingUpsertComponent},
      {path: 'lost-properties/lands', component: LandsComponent},
      {path: 'lost-properties/lands/create', component: LandUpsertComponent},
      {path: 'lost-properties/movable-properties', component: MovablePropertiesComponent},
      {path: 'lost-properties/movable-properties/create', component: MovablePropertyUpsertComponent},
      {path: 'lost-properties/legal-entities', component: LegalEntitiesComponent},
      {path: 'lost-properties/legal-entities/create', component: LegalEntityUpsertComponent},
      {path: 'person-info', component: PersonInfoComponent},
      /*      {
              path: 'client',
              loadChildren: () => import('./client/client.module').then(m => m.ClientModule),
              data: {urlSegment: '/client'}
            },*/
      {
        path: 'admin',
        loadChildren: () => import('./admin/admin.module').then(m => m.AdminModule),
        data: {urlSegment: '/admin'}
      },

      {path: 'not-found', component: NotFoundComponent},
      {path: '**', component: NotFoundComponent}
    ]),
    AuthModule.forRoot({
      config: {
        authority: "https://localhost:6001",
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
        renewUserInfoAfterTokenRenew: true
      },
    }),
    BrowserAnimationsModule,
    ModalModule.forRoot(),
    NavMenuComponent,
    TranslateModule,
    FileSelectorComponent,
  ],
  providers: [
    AppInitializeService,
    {provide: APP_INITIALIZER, useFactory: appInitialize, deps: [AppInitializeService], multi: true},
    {provide: APP_INITIALIZER, useFactory: initializeLanguageService, deps: [LanguageSupportService], multi: true},
    {provide: APP_ID, useValue: 'ng-cli-universal'},
    {provide: HTTP_INTERCEPTORS, useClass: AuthorizeInterceptor, multi: true},
    {provide: MatPaginatorIntl, useClass: CustomMatPaginatorIntl},
    provideHttpClient(withInterceptorsFromDi()),
    provideAnimationsAsync(),
    importProvidersFrom(
      TranslateModule.forRoot({
        loader: {
          provide: TranslateLoader,
          useFactory: createTranslateLoader,
          deps: [HttpClient],
        }
      })),
    {provide: IDENTITY_API_BASE_URL, useValue: 'https://localhost:6001'}
  ]
})
export class AppModule {
}

