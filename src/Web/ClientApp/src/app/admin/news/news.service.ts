import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import {
  NewsTranslationCommand,
  NewsDetailResponse,
  PaginatedListOfNewsResponse,
  NewsState,
  NewsStatus,
  NewsClient,
  Language,
} from '../../web-api-client';
import { HttpClient } from '@angular/common/http';
import { LanguageSupportService } from '../../core/services/language-support.service';

export class GetNewsQuery {
  pageNumber: number = 1;
  pageSize: number = 10;
  state?: NewsState;
  status?: NewsStatus;
  language?: Language;
}

export interface CreateNewsCommand {
  translations: NewsTranslationCommand[];
  publishDate: Date;
  status: NewsStatus;
  mainImageId?: string;
  additionalImageIds?: string[];
  pdfIds?: string[];
}

export interface UpdateNewsCommand extends CreateNewsCommand {
  id: string;
}

@Injectable({
  providedIn: 'root',
})
export class NewsService {
  constructor(
    private newsClient: NewsClient,
    private http: HttpClient,
    private langSupport: LanguageSupportService,
  ) {}

  create(command: CreateNewsCommand): Observable<string> {
    return this.http.post<string>('api/news', command);
  }

  update(command: UpdateNewsCommand): Observable<void> {
    return this.http.put<void>('api/news', command);
  }

  getById(id: string): Observable<NewsDetailResponse> {
    return this.newsClient.news_GetById(id);
  }

  getPaginated(query: GetNewsQuery): Observable<PaginatedListOfNewsResponse> {
    return this.newsClient.news_GetPaginated(
      query.language ?? this.langSupport.currentLanguageEnum,
      query.state,
      query.status,
      query.pageNumber,
      query.pageSize,
    );
  }

  delete(id: string): Observable<any> {
    return this.newsClient.news_Delete(id);
  }

  changeState(id: string, state: NewsState): Observable<void> {
    return this.newsClient.news_ChangeState(id, state).pipe(map(() => {}));
  }
}
