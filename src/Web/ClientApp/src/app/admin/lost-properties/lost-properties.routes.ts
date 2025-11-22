import {Routes} from "@angular/router";
import {buildingsResolver} from "../../resolvers/admin/lost-properties/buildings/buildings.resolver";
import {landsResolver} from "../../resolvers/admin/lost-properties/lands/lands.resolver";
import {legalEntitiesResolver} from "../../resolvers/admin/lost-properties/legal-entities/legal-entities.resolver";
import {
  movablePropertiesResolver
} from "../../resolvers/admin/lost-properties/movable-properties/movable-properties.resolver";
import {permissionGuard} from "../../core/guard/permission.guard";
import {ActionType, InformationType} from "../../auth-api-client";
import {statusHistoryResolver} from "../../resolvers/admin/lost-properties/status-history/status-history.resolver";
import {LostPropertiesComponent} from "./lost-properties.component";
import {coOwnersListResolver} from "../../resolvers/admin/lost-properties/co-owners-list/co-owners-list.resolver";

export const lostPropertiesRoutes: Routes = [
  {
    path: '',
    component: LostPropertiesComponent,
    children: [
      {
        path: 'buildings',
        loadComponent: () => import('./buildings/buildings.component').then(b => b.BuildingsComponent),
        resolve: { paginatedList: buildingsResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.buildings' },
      },
      {
        path: 'landPlots',
        loadComponent: () => import('./lands/lands.component').then(l => l.LandsComponent),
        resolve: { paginatedList: landsResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.landPlots' },
      },
      {
        path: 'legalEntities',
        loadComponent: () => import('./legal-entities/legal-entities.component').then(l => l.LegalEntitiesComponent),
        resolve: { paginatedList: legalEntitiesResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.legalEntities' },
      },
      {
        path: 'movableProperty',
        loadComponent: () => import('./movable-properties/movable-properties.component').then(m => m.MovablePropertiesComponent),
        resolve: { paginatedList: movablePropertiesResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.movableProperty' },
      },
      { path: '', redirectTo: 'buildings', pathMatch: 'full' },
    ]
  },
  {
    path: 'buildings',
    data: { breadcrumb: 'breadcrumb.buildings' },
    children: [
      {
        path: ':id',
        data: { breadcrumb: 'PERSON_DYNAMIC'},
        children: [
          {
            path: 'edit',
            loadComponent: () => import('../../lost-properties/buildings/building-upsert/building-upsert.component')
              .then(b => b.BuildingUpsertComponent),
            data: { permissionAction: ActionType.Edit, permissionInfo: InformationType.Building,
              breadcrumb: 'breadcrumb.edit'},
            canActivate: [permissionGuard]
          },
          {
            path: 'status-history',
            loadComponent: () => import('../lost-properties/status-history/status-history.component')
              .then(b => b.StatusHistoryComponent),
            resolve: { paginatedList: statusHistoryResolver },
            runGuardsAndResolvers: 'always',
            data: { breadcrumb: 'breadcrumb.statusHistory', type: InformationType.Building},
          },
        ]
      }
    ]
  },
  {
    path: 'landPlots',
    data: { breadcrumb: 'breadcrumb.landPlots' },
    children: [
      {
        path: ':id',
        data: { breadcrumb: 'PERSON_DYNAMIC'},
        children: [
          {
            path: 'edit',
            loadComponent: () => import('../../lost-properties/lands/land-upsert/land-upsert.component')
              .then(b => b.LandUpsertComponent),
            data: { permissionAction: ActionType.Edit, permissionInfo: InformationType.Land,
              breadcrumb: 'breadcrumb.edit'},
            canActivate: [permissionGuard]
          },
          {
            path: 'status-history',
            loadComponent: () => import('../lost-properties/status-history/status-history.component')
              .then(b => b.StatusHistoryComponent),
            resolve: { paginatedList: statusHistoryResolver },
            runGuardsAndResolvers: 'always',
            data: { breadcrumb: 'breadcrumb.statusHistory', type: InformationType.Land},
          },
        ]
      }
    ]
  },
  {
    path: 'legalEntities',
    data: { breadcrumb: 'breadcrumb.legalEntities' },
    children: [
      {
        path: ':id',
        data: { breadcrumb: 'PERSON_DYNAMIC'},
        children: [
          {
            path: 'edit',
            loadComponent: () => import('../../lost-properties/legal-entities/legal-entity-upsert/legal-entity-upsert.component')
              .then(b => b.LegalEntityUpsertComponent),
            data: { permissionAction: ActionType.Edit, permissionInfo: InformationType.LegalPerson, breadcrumb: 'breadcrumb.edit' },
            canActivate: [permissionGuard]
          },
          {
            path: 'status-history',
            loadComponent: () => import('../lost-properties/status-history/status-history.component')
              .then(b => b.StatusHistoryComponent),
            resolve: { paginatedList: statusHistoryResolver },
            runGuardsAndResolvers: 'always',
            data: { breadcrumb: 'breadcrumb.statusHistory', type: InformationType.LegalPerson},
          },
        ]
      }
    ]
  },
  {
    path: 'movableProperty',
    data: { breadcrumb: 'breadcrumb.movableProperty' },
    children: [
      {
        path: ':id',
        data: { breadcrumb: 'PERSON_DYNAMIC'},
        children: [
          {
            path: 'edit',
            loadComponent: () => import('../../lost-properties/movable-properties/movable-property-upsert/movable-property-upsert.component')
              .then(b => b.MovablePropertyUpsertComponent),
            data: { permissionAction: ActionType.Edit, permissionInfo: InformationType.MovableProperty, breadcrumb: 'breadcrumb.edit' },
            canActivate: [permissionGuard]
          },
          {
            path: 'status-history',
            loadComponent: () => import('../lost-properties/status-history/status-history.component')
              .then(b => b.StatusHistoryComponent),
            resolve: { paginatedList: statusHistoryResolver },
            runGuardsAndResolvers: 'always',
            data: { breadcrumb: 'breadcrumb.statusHistory', type: InformationType.MovableProperty},
          },
        ]
      }
    ]
  }
];
