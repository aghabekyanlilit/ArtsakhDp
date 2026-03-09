import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {EmployeesService} from "../../../admin/employees/employees.service";
import {Observable} from "rxjs";
import { EmployeeResponse } from '../../../web-api-client';

export const employeeResolver: ResolveFn<Observable<EmployeeResponse>> = (route, state) => {
  let userId = route.params['id'];
  return inject(EmployeesService).getById(userId);
};
