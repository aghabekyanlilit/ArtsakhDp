import {NgModule} from '@angular/core';
import {CommonModule} from '@angular/common';
import {ActivatedRouteSnapshot, Routes} from "@angular/router";
import {EmployeesComponent} from "./employees.component";
import {employeesResolver} from "../../resolvers/employees/employees.resolver";
import {EmployeeRegistrationComponent} from "./employee-registration/employee-registration.component";
import {EmployeeUpdateComponent} from "./employee-update/employee-update.component";
import {employeeResolver} from "../../resolvers/employees/employee/employee.resolver";


@NgModule({
  declarations: [],
  imports: [
    CommonModule
  ]
})
export class EmployeesModule {
}

export const EMPLOYEE_ROUTES: Routes = [
  {
    path: '',
    redirectTo: 'active',
    pathMatch: 'full',
    data: { breadcrumb: 'breadcrumb.employees'}
  },
  {
    path: 'active',
    component: EmployeesComponent,
    data: { isDisabled: false, breadcrumb: 'breadcrumb.employeesActive'},
    resolve: {paginatedList: employeesResolver},
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'inactive',
    component: EmployeesComponent,
    data: {isDisabled: true, breadcrumb: 'breadcrumb.employeesInactive'},
    resolve: {paginatedList: employeesResolver},
    runGuardsAndResolvers: 'always',
  },
  {
    path: 'register',
    component: EmployeeRegistrationComponent,
    data: { breadcrumb: 'breadcrumb.employeeRegistration'}
  },
  {
    path: ':id/update',
    component: EmployeeUpdateComponent,
    resolve: {data: employeeResolver},
    data: { breadcrumb: 'PERSON_DYNAMIC'}
  }
]
