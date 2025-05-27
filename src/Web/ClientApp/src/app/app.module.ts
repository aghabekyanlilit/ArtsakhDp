import {BrowserModule} from '@angular/platform-browser';
import {APP_ID, APP_INITIALIZER, importProvidersFrom, NgModule} from '@angular/core';
import {FormsModule} from '@angular/forms';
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
import {MatButton} from "@angular/material/button";
import {HeadDataFormComponent} from "./head-data-form/head-data-form.component";
import {TranslateLoader, TranslateModule} from "@ngx-translate/core";
import {LanguageSupportService} from "./core/services/language-support.service";
import {TranslateHttpLoader} from "@ngx-translate/http-loader";
import {FamilyComponent} from "./family/family.component";
import {MatIconModule} from "@angular/material/icon";
import {MatDividerModule} from "@angular/material/divider";
import {FamilyMemberFormComponent} from "./family/family-member-form/family-member-form.component";
import {LostPropertiesComponent} from "./lost-properties/lost-properties.component";
import {BuildingsComponent} from "./lost-properties/buildings/buildings.component";
import {LandsComponent} from "./lost-properties/lands/lands.component";
import {MovablePropertiesComponent} from "./lost-properties/movable-properties/movable-properties.component";
import {LegalEntitiesComponent} from "./lost-properties/legal-entities/legal-entities.component";
import {BuildingUpsertComponent} from "./lost-properties/buildings/building-upsert/building-upsert.component";
import {
  MovablePropertyUpsertComponent
} from "./lost-properties/movable-properties/movable-property-upsert/movable-property-upsert.component";
import {
  LegalEntityUpsertComponent
} from "./lost-properties/legal-entities/legal-entity-upsert/legal-entity-upsert.component";
import {LandUpsertComponent} from "./lost-properties/lands/land-upsert/land-upsert.component";
import {EmployeesComponent} from "./admin/employees/employees.component";
import {EmployeeRegistrationComponent} from "./admin/employees/employee-registration/employee-registration.component";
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
    FormsModule,
    RouterModule.forRoot([
      {path: '', component: HomeComponent, pathMatch: 'full'},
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
      {path: 'employees', component: EmployeesComponent},
      {path: 'employees/register', component: EmployeeRegistrationComponent},
      {path: 'person-info', component: PersonInfoComponent},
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
    MatButton,
    NavMenuComponent,
    TranslateModule,
    MatIconModule,
    MatDividerModule
  ],
  providers: [
    AppInitializeService,
    {provide: APP_INITIALIZER, useFactory: appInitialize, deps: [AppInitializeService], multi: true},
    {provide: APP_INITIALIZER, useFactory: initializeLanguageService, deps: [LanguageSupportService], multi: true},
    {provide: APP_ID, useValue: 'ng-cli-universal'},
    {provide: HTTP_INTERCEPTORS, useClass: AuthorizeInterceptor, multi: true},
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
  ]
})
export class AppModule {
}

