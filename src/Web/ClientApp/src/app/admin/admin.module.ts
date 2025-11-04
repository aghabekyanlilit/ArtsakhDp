import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Routes, RouterModule } from '@angular/router';
import { AdminComponent } from './admin.component';
import {HomeComponent} from "../home/home.component";
import {DisabledPeopleComponent} from "./people/disabled-people/disabled-people.component";
import {peopleResolver} from "../resolvers/people/people.resolver";
import {LostPropertiesComponent} from "./lost-properties/lost-properties.component";
import {auditsResolver} from "../resolvers/admin/audits/audits.resolver";
import {superAdminGuard} from "../core/guard/superadmin.guard";
import {familyResolver} from "../resolvers/admin/family/family.resolver";
import {actionHistoryResolver} from "../resolvers/admin/action-history/action-history.resolver";

const routes: Routes = [
  { path: '', component: HomeComponent },
  {
    path: 'employees',
    loadChildren: () => import('./employees/employees.module').then(file => file.EMPLOYEE_ROUTES),
  },
  {
    path: 'people',
    loadChildren: () => import('./people/people.module').then(file => file.PEOPLE_ROUTES),
  },
  {
    path: 'action-history',
    loadComponent: () => import('./action-history/action-history.component')
      .then(x => x.ActionHistoryComponent),
    resolve: { paginatedList: actionHistoryResolver },
    runGuardsAndResolvers: 'always',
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
    loadChildren: () => import('./lost-properties/lost-properties.routes').then(l => l.lostPropertiesRoutes)
  },
  {
    path: 'audit',
    loadComponent: () => import('./audit/audit.component').then(a => a.AuditComponent),
    resolve: { paginatedList: auditsResolver },
    runGuardsAndResolvers: 'always',
    canActivate: [superAdminGuard]
  },
  {
    path: 'family',
    loadComponent: () => import('./family/family.component').then(f => f.FamilyComponent),
    resolve: { paginatedList: familyResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'family/:id',
    loadComponent: () => import('./family/family-details/family-details.component')
      .then(f => f.FamilyDetailsComponent)
  },
  {
    path: 'addresses',
    loadChildren: () => import('./addresses/addresses.routes').then(a => a.addresses)
  },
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
