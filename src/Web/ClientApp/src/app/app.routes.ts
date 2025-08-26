import {Routes} from "@angular/router";
import {HomeComponent} from "./home/home.component";
import {AccountComponent} from "./account/account.component";
import {HeadDataFormComponent} from "./head-data-form/head-data-form.component";
import {profileResolver} from "./resolvers/profile/profile.resolver";
import {FamilyComponent} from "./family/family.component";
import {FamilyMemberFormComponent} from "./family/family-member-form/family-member-form.component";
import {PersonDetailsComponent} from "./shared/person-details/person-details.component";
import {FamilyMemberUpdateComponent} from "./family/family-member-update/family-member-update.component";
import {LostPropertiesComponent} from "./lost-properties/lost-properties.component";
import {BuildingsComponent} from "./lost-properties/buildings/buildings.component";
import {buildingsResolver} from "./resolvers/lost-properties/buildings/buildings.resolver";
import {BuildingUpsertComponent} from "./lost-properties/buildings/building-upsert/building-upsert.component";
import {LandsComponent} from "./lost-properties/lands/lands.component";
import {landsResolver} from "./resolvers/lost-properties/lands/lands.resolver";
import {LandUpsertComponent} from "./lost-properties/lands/land-upsert/land-upsert.component";
import {MovablePropertiesComponent} from "./lost-properties/movable-properties/movable-properties.component";
import {movablePropertiesResolver} from "./resolvers/lost-properties/movable-properties/movable-properties.resolver";
import {
  MovablePropertyUpsertComponent
} from "./lost-properties/movable-properties/movable-property-upsert/movable-property-upsert.component";
import {LegalEntitiesComponent} from "./lost-properties/legal-entities/legal-entities.component";
import {
  LegalEntityUpsertComponent
} from "./lost-properties/legal-entities/legal-entity-upsert/legal-entity-upsert.component";
import {groupNotificationsResolver} from "./resolvers/group-notifications/group-notifications.resolver";
import {
  groupNotificationPeopleResolver
} from "./resolvers/group-notifications/group-notification-people/group-notification-people.resolver";
import {NotFoundComponent} from "./error-pages/not-found/not-found.component";
import {legalEntitiesResolver} from "./resolvers/lost-properties/legal-entites/legal-entities.resolver";
import {familyMemberResolver} from "./resolvers/family-member/family-member.resolver";
import {
  notificationReceiversResolver
} from "./resolvers/group-notifications/notification-receivers/notification-receivers.resolver";
import {VerifiedGuard} from "./core/guard/verified.guard";
import {AdminGuard} from "./core/guard/admin.guard";

export const routes: Routes = [
/*  {
    path: '',
    canActivate: [VerifiedGuard],
    component: HomeComponent,
    pathMatch: 'full'
  },
  {
    path: 'home',
    redirectTo:'',
    pathMatch: 'full'

  },*/
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'home'
  },
  {
    path: 'home',
    canActivate: [VerifiedGuard],
    component: HomeComponent,
  },
  {path: 'account', component: AccountComponent},
  {
    path: 'head-data-form',
    component: HeadDataFormComponent,
    resolve: {data: profileResolver}
  },
  {path: 'family', component: FamilyComponent},
  {path: 'family/family-member-form', component: FamilyMemberFormComponent},
  {path: 'family/:personId', component: PersonDetailsComponent},
  {path: 'family/:personId/update', component: FamilyMemberUpdateComponent, resolve: {data: familyMemberResolver}},
  {path: 'lost-properties', component: LostPropertiesComponent},
  {path: 'lost-properties/buildings', component: BuildingsComponent, resolve: { data: buildingsResolver }},
  {path: 'lost-properties/buildings/new', component: BuildingUpsertComponent},
  {path: 'lost-properties/buildings/:id/edit', component: BuildingUpsertComponent},
  {path: 'lost-properties/lands', component: LandsComponent, resolve: { data: landsResolver }},
  {path: 'lost-properties/lands/new', component: LandUpsertComponent},
  {path: 'lost-properties/lands/:id/edit', component: LandUpsertComponent},
  {path: 'lost-properties/movable-properties', component: MovablePropertiesComponent, resolve: { data: movablePropertiesResolver }},
  {path: 'lost-properties/movable-properties/new', component: MovablePropertyUpsertComponent},
  {path: 'lost-properties/movable-properties/:id/edit', component: MovablePropertyUpsertComponent},
  {path: 'lost-properties/legal-entities', component: LegalEntitiesComponent, resolve: { data: legalEntitiesResolver }},
  {path: 'lost-properties/legal-entities/new', component: LegalEntityUpsertComponent},
  {path: 'lost-properties/legal-entities/:id/edit', component: LegalEntityUpsertComponent},
  {path: 'basic-info', component: PersonDetailsComponent},
  {
    path: 'admin',
    loadChildren: () => import('./admin/admin.module').then(m => m.AdminModule),
    data: {urlSegment: '/admin'},
    canActivate: [AdminGuard]
  },
  {
    path: 'group-notifications',
    loadComponent: () => import('./group-notifications/group-notifications.component')
      .then(x => x.GroupNotificationsComponent),
    resolve: { paginatedList: groupNotificationsResolver },
    runGuardsAndResolvers: 'paramsOrQueryParamsChange'
  },
  {
    path: 'group-notifications/create',
    loadComponent: () => import('./group-notifications/create-notification/create-notification.component')
      .then(x => x.CreateNotificationComponent),
    resolve: { paginatedList: groupNotificationPeopleResolver },
    runGuardsAndResolvers: 'paramsOrQueryParamsChange'
  },
  {
    path: 'group-notifications/:id',
    loadComponent: () => import('./group-notifications/notification-details/notification-details.component')
      .then(x => x.NotificationDetailsComponent),
    resolve: {paginatedList: notificationReceiversResolver },
    runGuardsAndResolvers: 'paramsOrQueryParamsChange'
  },
  {path: 'not-found', component: NotFoundComponent},
  {path: '**', component: NotFoundComponent}
]
