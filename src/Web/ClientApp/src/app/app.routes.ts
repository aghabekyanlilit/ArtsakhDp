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
import {familyRoutes} from "./family/family.routes";
import {lostPropertiesRoutes} from "./lost-properties/lost-properties.routes";
import {adminRoutes} from "./admin/admin.routes";

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'home'
  },
  {
    path: 'home',
    canActivate: [VerifiedGuard],
    component: HomeComponent
  },
  {path: 'account', component: AccountComponent},
  {
    path: 'head-data-form',
    component: HeadDataFormComponent,
    resolve: {data: profileResolver},
    data: { breadcrumb: 'breadcrumb.dataForm' }
  },
  {path: 'person-details', component: PersonDetailsComponent},
  {
    path: 'group-notifications',
    data: { breadcrumb: 'breadcrumb.notifications' },
    children:[
      {
        path: '',
        loadComponent: () => import('./group-notifications/group-notifications.component')
          .then(x => x.GroupNotificationsComponent),
        resolve: { paginatedList: groupNotificationsResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
      },
      {
        path: 'create',
        loadComponent: () => import('./group-notifications/create-notification/create-notification.component')
          .then(x => x.CreateNotificationComponent),
        resolve: { paginatedList: groupNotificationPeopleResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
        data: { breadcrumb: 'breadcrumb.create' },
      },
      {
        path: ':id',
        loadComponent: () => import('./group-notifications/notification-details/notification-details.component')
          .then(x => x.NotificationDetailsComponent),
        resolve: {paginatedList: notificationReceiversResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
        data: { breadcrumb: 'PERSON_DYNAMIC' },
      }
    ]
  },
  ...familyRoutes,
  ...adminRoutes,
  ...lostPropertiesRoutes,
  {path: 'not-found', component: NotFoundComponent},
  {path: '**', component: NotFoundComponent}
]
