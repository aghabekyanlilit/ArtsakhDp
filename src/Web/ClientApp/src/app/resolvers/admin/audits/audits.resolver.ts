import { ResolveFn } from '@angular/router';
import {inject} from "@angular/core";
import {AuditService, GetAuditQuery} from "../../../admin/audit/audit.service";
import {PaginatedListOfAuditResponse} from "../../../web-api-client";
import { AppConstants } from '../../../core/constants/app.constants';

export const auditsResolver: ResolveFn<PaginatedListOfAuditResponse> = (route, state) => {
  let query = new GetAuditQuery();
  query.id = route.queryParams['id'];
  query.dateFrom = route.queryParams['dateFrom'];
  query.dateTo = route.queryParams['dateTo'];
  query.tableName = route.queryParams['tableName'];
  query.pageNumber = !!route.queryParams['pageNumber'] ? Number(route.queryParams['pageNumber']) : 1;
  query.pageSize = !!route.queryParams['pageSize'] ? Number(route.queryParams['pageSize']) : AppConstants.DefaultPageSize;

  return inject(AuditService).getAudits(query);
};
