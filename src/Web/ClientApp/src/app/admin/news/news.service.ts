import { Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import {
  NewsTranslationCommand,
  NewsDetailResponse,
  PaginatedListOfNewsResponse,
  FileParameter,
  NewsState,
  NewsStatus,
  NewsClient,
} from '../../web-api-client';
import { HttpClient } from '@angular/common/http';
import { LanguageSupportService } from '../../core/services/language-support.service';

export class GetNewsQuery {
  pageNumber: number = 1;
  pageSize: number = 10;
  state?: NewsState;
  status?: NewsStatus;
}

export interface CreateNewsCommand {
  translations: NewsTranslationCommand[];
  publishDate: Date;
  state: string;
  status: string;
  mainImage?: FileParameter;
  additionalImages?: FileParameter[];
  pdfs?: FileParameter[];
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
    const formData = this.#buildFormData(command);
    return this.http.post<string>('api/news', formData);
  }

  update(command: UpdateNewsCommand): Observable<void> {
    const formData = this.#buildFormData(command);
    return this.http.put<void>('api/news', formData);
  }

  getById(id: string): Observable<NewsDetailResponse> {
    return this.newsClient.news_GetById(id);
  }

  getPaginated(query: GetNewsQuery): Observable<PaginatedListOfNewsResponse> {
    return this.newsClient.news_GetPaginated(
      this.langSupport.currentLanguageEnum,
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

  #buildFormData(command: CreateNewsCommand | UpdateNewsCommand): FormData {
    const formData = new FormData();

    if ('id' in command && command.id) {
      formData.append('id', command.id);
    }

    formData.append('translations', JSON.stringify(command.translations));
    formData.append('publishDate', command.publishDate.toISOString());
    formData.append('state', command.state);
    formData.append('status', command.status);

    // Send Main Image
    if (command.mainImage?.data instanceof Blob) {
      formData.append('mainImage', command.mainImage.data, command.mainImage.fileName);
    }

    // Send ALL Additional Images (Backend will delete old ones and add these)
    command.additionalImages?.forEach((file) => {
      if (file.data instanceof Blob) {
        formData.append('additionalImages', file.data, file.fileName);
      }
    });

    // Send ALL PDFs
    command.pdfs?.forEach((file) => {
      if (file.data instanceof Blob) {
        formData.append('pdfs', file.data, file.fileName);
      }
    });

    return formData;
  }
}
