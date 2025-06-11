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
    pathMatch: 'full'
  }, // default
  {
    path: 'active',
    component: EmployeesComponent,
    data: {isDisabled: false},
    resolve: {paginatedList: employeesResolver},
    runGuardsAndResolvers: 'always',
  },
  {
    path: 'inactive',
    component: EmployeesComponent,
    data: {isDisabled: true},
    resolve: {paginatedList: employeesResolver},
    runGuardsAndResolvers: 'always',
  },
  {path: 'register', component: EmployeeRegistrationComponent},
  {
    path: ':id/update',
    component: EmployeeUpdateComponent,
    resolve: {data: employeeResolver}
  }
]
