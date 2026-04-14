import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { DatePipe, NgClass } from '@angular/common';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatOption } from '@angular/material/core';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatSelect } from '@angular/material/select';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatTabsModule } from '@angular/material/tabs';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  NewsState,
  NewsStatus,
  PaginatedListOfNewsResponse,
  NewsResponse,
  Language,
} from '../../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, filter, map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, delay, distinctUntilChanged, finalize, of } from 'rxjs';
import { NewsService } from './news.service';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../core/constants/app.constants';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { FilterUtils } from '../../core/utils/filter-utils';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
import { SnackbarService } from '../../core/services/snackbar.service';
import { MatTooltip } from '@angular/material/tooltip';
import { ChangeNewsStateDialogComponent } from './change-news-state-dialog/change-news-state-dialog.component';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-news',
  standalone: true,
  imports: [
    DatePipe,
    MatButton,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatLabel,
    MatPaginator,
    MatTableModule,
    MatDialogModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatSelect,
    MatOption,
    EmptyViewComponent,
    MatFormFieldModule,
    MatInputModule,
    NgClass,
    RouterLink,
    MatTooltip,
    MatTabsModule,
    PageLoaderComponent,
  ],
  templateUrl: './news.component.html',
  styleUrl: './news.component.css',
  providers: [DatePipe],
})
export class NewsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private newsService = inject(NewsService);
  private langSupport = inject(LanguageSupportService);
  #translate = inject(TranslateService);
  private dialog = inject(MatDialog);
  #snackBar = inject(SnackbarService);

  displayedColumns = ['title', 'publishDate', 'state', 'status', 'actions'];
  dataSource = signal<NewsResponse[]>([]);

  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  isLoading = signal<boolean>(false);
  selectedLanguage = signal<Language>(this.langSupport.currentLanguageEnum);

  languages: { key: string; label: string; value: Language }[] = [
    { key: 'hy', label: 'Hy', value: Language.Hy },
    { key: 'en', label: 'En', value: Language.En },
    { key: 'ru', label: 'Ru', value: Language.Ru },
  ];

  length = 0;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  stateOptions = [
    { value: NewsState.Draft, label: 'news.states.Draft' },
    { value: NewsState.Confirmed, label: 'news.states.Confirmed' },
    { value: NewsState.Published, label: 'news.states.Published' },
  ];

  statusOptions = [
    { value: NewsStatus.Unregistered, label: 'news.statuses.Unregistered' },
    { value: NewsStatus.Registered, label: 'news.statuses.Registered' },
    { value: NewsStatus.Approved, label: 'news.statuses.Approved' },
  ];
  readonly stateIcons: Record<NewsState, string> = {
    [NewsState.Draft]: 'edit_document',
    [NewsState.Confirmed]: 'check_circle',
    [NewsState.Published]: 'cloud_done',
  };

  ngOnInit() {
    this.isLoading.set(true);
    this.buildFilterForm();
    this.subscribeToFilter();

    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfNewsResponse),
        tap((data) => {
          this.dataSource.set(data.items || []);

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(queryParams);

          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
        }),
        switchMap((data) => {
          if (this.isLoading()) {
            return of(data).pipe(
              delay(1000),
              tap(() => this.isLoading.set(false)),
            );
          }
          return of(data);
        }),
      )
      .subscribe({
        error: () => this.isLoading.set(false),
      });
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      state: new FormControl(),
      status: new FormControl(),
    });
  }

  onPageChange(event: PageEvent) {
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge',
    });
  }

  onTabChange(index: number) {
    const lang = this.languages[index].key;
    const currentLangKey = this.activatedRoute.snapshot.queryParams['lang'];

    if (lang !== currentLangKey) {
      this.router.navigate([], {
        relativeTo: this.activatedRoute,
        queryParams: {
          lang: lang,
          pageNumber: 1,
        },
        queryParamsHandling: 'merge',
      });
    }
  }

  get selectedTabIndex(): number {
    return this.languages.findIndex((l) => l.value === this.selectedLanguage());
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(500),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const { state, status, ...rest } = value;
          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: {
              ...rest,
              newsState: state,
              newsStatus: status,
              pageNumber: 1,
            },
            queryParamsHandling: 'merge',
          });
        }),
      )
      .subscribe();
  }

  clearFilters() {
    this.filterForm.reset();
  }

  patchQueryParams(queryParams: any) {
    this.filterForm.patchValue(
      {
        state: queryParams.newsState ? Number(queryParams.newsState) : null,
        status: queryParams.newsStatus ? Number(queryParams.newsStatus) : null,
      },
      { emitEvent: false },
    );

    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
    this.pageSize = Number(queryParams.pageSize) || AppConstants.DefaultPageSize;

    if (queryParams.lang) {
      this.selectedLanguage.set(this.langSupport.convertLangStrToEnum(queryParams.lang));
    } else {
      this.selectedLanguage.set(this.langSupport.currentLanguageEnum);
    }
  }

  onDelete(news: NewsResponse) {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant('news.deleteConfirmWithTitle', {
      title: news.title,
    });

    dialogRef
      .afterClosed()
      .pipe(
        filter(Boolean),
        tap((_) => {
          this.newsService.delete(news.id).subscribe(() => {
            const queryParams = this.activatedRoute.snapshot.queryParams;
            const pageNumber = Number(queryParams['pageNumber'] || 1);

            if (pageNumber === 1) {
              // Manually refresh if already on page 1
              this.refreshData();
            } else {
              this.router.navigate([], {
                relativeTo: this.activatedRoute,
                queryParams: { pageNumber: 1 },
                queryParamsHandling: 'merge',
              });
            }
            this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
          });
        }),
        catchError(() => {
          this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
          return of(null);
        }),
      )
      .subscribe();
  }

  onChangeState(news: NewsResponse) {
    const dialogRef = this.dialog.open(ChangeNewsStateDialogComponent, {
      data: { state: news.state },
      width: '400px',
    });

    dialogRef
      .afterClosed()
      .pipe(
        filter((result) => !!result),
        tap((newState: NewsState) => {
          this.isLoading.set(true);
          this.newsService
            .changeState(news.id, newState)
            .pipe(
              tap((_) => {
                this.isLoading.set(false);
                // Update local data for immediate feedback (optimistic update)
                this.dataSource.update((items) =>
                  items.map((item) =>
                    item.id === news.id ? new NewsResponse({ ...item, state: newState }) : item,
                  ),
                );

                const queryParams = this.activatedRoute.snapshot.queryParams;
                const pageNumber = Number(queryParams['pageNumber'] || 1);

                if (pageNumber !== 1) {
                  this.router.navigate([], {
                    relativeTo: this.activatedRoute,
                    queryParams: { pageNumber: 1 },
                    queryParamsHandling: 'merge',
                  });
                }

                this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
              }),
              catchError((_) => {
                this.isLoading.set(false);
                this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
                return of(null);
              }),
            )
            .subscribe();
        }),
      )
      .subscribe();
  }

  refreshData() {
    this.isLoading.set(true);
    const queryParams = this.activatedRoute.snapshot.queryParams;
    const query = {
      pageNumber: Number(queryParams['pageNumber'] || 1),
      pageSize: Number(queryParams['pageSize'] || AppConstants.DefaultPageSize),
      state: queryParams['newsState'] ? Number(queryParams['newsState']) : undefined,
      status: queryParams['newsStatus'] ? Number(queryParams['newsStatus']) : undefined,
      language: queryParams['lang']
        ? this.langSupport.convertLangStrToEnum(queryParams['lang'])
        : this.langSupport.currentLanguageEnum,
    };

    this.newsService
      .getPaginated(query)
      .pipe(
        finalize(() => this.isLoading.set(false)),
        tap((data) => {
          this.dataSource.set(data.items || []);
          this.length = data.totalCount;
          this.pageIndex = data.pageNumber - 1;
        }),
      )
      .subscribe();
  }

  protected readonly NewsState = NewsState;
  protected readonly NewsStatus = NewsStatus;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
