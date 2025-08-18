import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Routes, RouterModule } from '@angular/router';
import { AdminComponent } from './admin.component';
import {PermissionGuard} from "../core/guard/permission.guard";
import {HomeComponent} from "../home/home.component";
import {DisabledPeopleComponent} from "./people/disabled-people/disabled-people.component";
import {peopleResolver} from "../resolvers/people/people.resolver";
import {LostPropertiesComponent} from "./lost-properties/lost-properties.component";
import {BuildingsComponent} from "./lost-properties/buildings/buildings.component";
import {LandsComponent} from "./lost-properties/lands/lands.component";
import {LegalEntitiesComponent} from "./lost-properties/legal-entities/legal-entities.component";
import {MovablePropertiesComponent} from "./lost-properties/movable-properties/movable-properties.component";
import {buildingsResolver} from "../resolvers/admin/lost-properties/buildings/buildings.resolver";
import {landsResolver} from "../resolvers/admin/lost-properties/lands/lands.resolver";
import {legalEntitiesResolver} from "../resolvers/admin/lost-properties/legal-entities/legal-entities.resolver";
import {
  movablePropertiesResolver
} from "../resolvers/admin/lost-properties/movable-properties/movable-properties.resolver";


const routes: Routes = [
  { path: '', component: HomeComponent },
  {
    path: 'employees',
    loadChildren: () => import('./employees/employees.module').then(file => file.EMPLOYEE_ROUTES),
    canActivate: [PermissionGuard]
  },
  {
    path: 'people',
    loadChildren: () => import('./people/people.module').then(file => file.PEOPLE_ROUTES),
    canActivate: [PermissionGuard]
  },
  {
    path: 'disabled-people',
    data: {isDisabled: true},
    component: DisabledPeopleComponent,
    resolve: { paginatedList: peopleResolver },
    runGuardsAndResolvers: 'always',
  },
  {
    path: 'lost-properties',
    component: LostPropertiesComponent,
    children: [
      {
        path: 'buildings',
        component: BuildingsComponent,
        resolve: { paginatedList: buildingsResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange'
      },
      {
        path: 'lands',
        component: LandsComponent,
        resolve: { paginatedList: landsResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange'
      },
      {
        path: 'legal-entities',
        component: LegalEntitiesComponent,
        resolve: { paginatedList: legalEntitiesResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange'
      },
      {
        path: 'movable-properties',
        component: MovablePropertiesComponent,
        resolve: { paginatedList: movablePropertiesResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange'
      }
    ]
  }
];

@NgModule({
  declarations: [
    AdminComponent
  ],
  imports: [
    CommonModule,
    RouterModule.forChild(routes)
  ]
})
export class AdminModule { }
