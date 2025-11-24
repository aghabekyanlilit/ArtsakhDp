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
]
