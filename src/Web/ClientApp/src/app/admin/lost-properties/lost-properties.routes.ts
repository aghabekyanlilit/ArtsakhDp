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
    path: 'lands',
    loadComponent: () => import('./lands/lands.component').then(l => l.LandsComponent),
    resolve: { paginatedList: landsResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'legal-entities',
    loadComponent: () => import('./legal-entities/legal-entities.component').then(l => l.LegalEntitiesComponent),
    resolve: { paginatedList: legalEntitiesResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'movable-properties',
    loadComponent: () => import('./movable-properties/movable-properties.component').then(m => m.MovablePropertiesComponent),
    resolve: { paginatedList: movablePropertiesResolver },
    runGuardsAndResolvers: 'always'
  }
];
