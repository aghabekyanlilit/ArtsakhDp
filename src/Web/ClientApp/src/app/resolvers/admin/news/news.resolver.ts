import { inject } from '@angular/core';
import { ResolveFn } from '@angular/router';
import { NewsService, GetNewsQuery } from '../../../admin/news/news.service';
import { PaginatedListOfNewsResponse } from '../../../web-api-client';
import { AppConstants } from '../../../core/constants/app.constants';
import { LanguageSupportService } from '../../../core/services/language-support.service';

export const newsResolver: ResolveFn<PaginatedListOfNewsResponse> = (route, state) => {
  const query = new GetNewsQuery();
  const langSupport = inject(LanguageSupportService);
  
  const langParam = route.queryParams['lang'];
  if (langParam) {
    query.language = langSupport.convertLangStrToEnum(langParam);
  }

  query.state = route.queryParams['newsState'] ? Number(route.queryParams['newsState']) : undefined;
  query.status = route.queryParams['newsStatus'] ? Number(route.queryParams['newsStatus']) : undefined;
  
  query.pageNumber = !!route.queryParams['pageNumber'] 
    ? Number(route.queryParams['pageNumber']) 
    : 1;
    
  query.pageSize = !!route.queryParams['pageSize'] 
    ? Number(route.queryParams['pageSize']) 
    : AppConstants.DefaultPageSize;

  return inject(NewsService).getPaginated(query);
};
