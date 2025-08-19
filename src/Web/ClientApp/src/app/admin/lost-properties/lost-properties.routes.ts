import {Routes} from "@angular/router";
import {buildingsResolver} from "../../resolvers/admin/lost-properties/buildings/buildings.resolver";
import {landsResolver} from "../../resolvers/admin/lost-properties/lands/lands.resolver";
import {legalEntitiesResolver} from "../../resolvers/admin/lost-properties/legal-entities/legal-entities.resolver";
import {
  movablePropertiesResolver
} from "../../resolvers/admin/lost-properties/movable-properties/movable-properties.resolver";

export const lostPropertiesRoutes: Routes = [
  {
    path: 'buildings',
    loadComponent: () => import('./buildings/buildings.component').then(b => b.BuildingsComponent),
    resolve: { paginatedList: buildingsResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'buildings/:id/edit',
    loadComponent: () => import('../../lost-properties/buildings/building-upsert/building-upsert.component')
      .then(b => b.BuildingUpsertComponent)
  },
  {
    path: 'lands',
    loadComponent: () => import('./lands/lands.component').then(l => l.LandsComponent),
    resolve: { paginatedList: landsResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'lands/:id/edit',
    loadComponent: () => import('../../lost-properties/lands/land-upsert/land-upsert.component')
      .then(b => b.LandUpsertComponent)
  },
  {
    path: 'legal-entities',
    loadComponent: () => import('./legal-entities/legal-entities.component').then(l => l.LegalEntitiesComponent),
    resolve: { paginatedList: legalEntitiesResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'legal-entities/:id/edit',
    loadComponent: () => import('../../lost-properties/legal-entities/legal-entity-upsert/legal-entity-upsert.component')
      .then(b => b.LegalEntityUpsertComponent)
  },
  {
    path: 'movable-properties',
    loadComponent: () => import('./movable-properties/movable-properties.component').then(m => m.MovablePropertiesComponent),
    resolve: { paginatedList: movablePropertiesResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'movable-properties/:id/edit',
    loadComponent: () => import('../../lost-properties/movable-properties/movable-property-upsert/movable-property-upsert.component')
      .then(b => b.MovablePropertyUpsertComponent)
  },
];
