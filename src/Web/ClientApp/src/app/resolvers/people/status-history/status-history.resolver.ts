import { ResolveFn } from '@angular/router';
import { Observable } from 'rxjs';
import {
  PaginatedListOfVerificationStatusHistoryResponse,
  VerificationStatusHistoriesClient,
} from '../../../web-api-client';
import { inject } from '@angular/core';
import { AppConstants } from '../../../core/constants/app.constants';

export const statusHistoryResolver: ResolveFn<
  Observable<PaginatedListOfVerificationStatusHistoryResponse>
> = (route, state) => {
  const statusHistory = inject(VerificationStatusHistoriesClient);
  return statusHistory.verificationStatusHistories_GetHistoryByEntityId(
    route.params['personId'],
    !!route.queryParams['pageNumber']
      ? Number(route.queryParams['pageNumber'])
      : 1,
    !!route.queryParams['pageSize']
      ? Number(route.queryParams['pageSize'])
      : AppConstants.DefaultPageSize,
  );
};
