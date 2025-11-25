import {Routes} from "@angular/router";
import { LostPropertiesComponent } from "./lost-properties.component";
import { BuildingsComponent } from "./buildings/buildings.component";
import { BuildingUpsertComponent } from "./buildings/building-upsert/building-upsert.component";
import { buildingsResolver } from "../resolvers/lost-properties/buildings/buildings.resolver";
import { LandsComponent } from "./lands/lands.component";
import { landsResolver } from "../resolvers/lost-properties/lands/lands.resolver";
import {LandUpsertComponent} from "./lands/land-upsert/land-upsert.component";
import {MovablePropertiesComponent} from "./movable-properties/movable-properties.component";
import {movablePropertiesResolver} from "../resolvers/lost-properties/movable-properties/movable-properties.resolver";
import {
  MovablePropertyUpsertComponent
} from "./movable-properties/movable-property-upsert/movable-property-upsert.component";
import {LegalEntitiesComponent} from "./legal-entities/legal-entities.component";
import {legalEntitiesResolver} from "../resolvers/lost-properties/legal-entites/legal-entities.resolver";
import {LegalEntityUpsertComponent} from "./legal-entities/legal-entity-upsert/legal-entity-upsert.component";

export const lostPropertiesRoutes: Routes = [
  {
    path: 'lost-properties',
    data: { breadcrumb: 'breadcrumb.lostProperties' },
    children: [
      {
        path: '',
        component: LostPropertiesComponent
      },
      {
        path: 'buildings',
        data: { breadcrumb: 'breadcrumb.buildings' },
        children: [
          {
            path: '',
            component: BuildingsComponent,
            resolve: { data: buildingsResolver }
          },
          {
            path: 'new',
            component: BuildingUpsertComponent,
            data: { breadcrumb: 'breadcrumb.new' },
          },
          {
            path: ':id/edit',
            component: BuildingUpsertComponent,
            data: { breadcrumb: 'PERSON_DYNAMIC' }
          },
        ]
      },
      {
        path: 'lands',
        data: { breadcrumb: 'breadcrumb.landPlots' },
        children: [
          {
            path: '',
            component: LandsComponent,
            resolve: { data: landsResolver }
          },
          {
            path: 'new',
            component: LandUpsertComponent,
            data: { breadcrumb: 'breadcrumb.new' },
          },
          {
            path: ':id/edit',
            component: LandUpsertComponent,
            data: { breadcrumb: 'PERSON_DYNAMIC' }
          },
        ]
      },
      {
        path: 'movable-properties',
        data: { breadcrumb: 'breadcrumb.movableProperty' },
        children: [
          {
            path: '',
            component: MovablePropertiesComponent,
            resolve: { data: movablePropertiesResolver }
          },
          {
            path: 'new',
            component: MovablePropertyUpsertComponent,
            data: { breadcrumb: 'breadcrumb.new' },
          },
          {
            path: ':id/edit',
            component: MovablePropertyUpsertComponent,
            data: { breadcrumb: 'PERSON_DYNAMIC' }
          },
        ]
      },
      {
        path: 'legal-entities',
        data: { breadcrumb: 'breadcrumb.legalEntities' },
        children: [
          {
            path: '',
            component: LegalEntitiesComponent,
            resolve: { data: legalEntitiesResolver }
          },
          {
            path: 'new',
            component: LegalEntityUpsertComponent,
            data: { breadcrumb: 'breadcrumb.new' },
          },
          {
            path: ':id/edit',
            component: LegalEntityUpsertComponent,
            data: { breadcrumb: 'PERSON_DYNAMIC' }
          },
        ]
      }
    ]
  }
]
