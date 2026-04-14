import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { LanguageSupportService } from '../../../core/services/language-support.service';
import { CreateTechnicalNoitificationComponent } from './create-technical-noitification/create-technical-noitification.component';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ActivatedRoute, Router } from '@angular/router';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatNoDataRow,
  MatRow,
  MatRowDef,
  MatTable,
  MatTableDataSource,
} from '@angular/material/table';
import {
  AuditResponse,
  Language,
  NotificationStatus,
  NotificationTargetUserType,
  PaginatedListOfAuditResponse,
  PaginatedListOfTechnicalNotificationResponse,
  TechnicalNotificationResponse,
} from '../../../web-api-client';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { AppConstants } from '../../../core/constants/app.constants';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, delay, distinctUntilChanged, of } from 'rxjs';
import { DatePipe, formatDate, NgClass, NgIf, NgTemplateOutlet } from '@angular/common';
import { GetTechnicalNotificationsQuery } from '../notification.service';
import { EmptyViewComponent } from '../../../shared/empty-view/empty-view.component';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { MatTooltip } from '@angular/material/tooltip';
import { MatTabsModule } from '@angular/material/tabs';
import { FilterUtils } from '../../../core/utils/filter-utils';
import { GetAuditQuery } from '../../audit/audit.service';
import { PageLoaderComponent } from '../../../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-technical-notifications',
  standalone: true,
  imports: [
    MatIcon,
    MatButton,
    TranslatePipe,
    DatePipe,
    EmptyViewComponent,
    LoaderComponent,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatDatepickerToggle,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatHeaderCell,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIconButton,
    MatLabel,
    MatPaginator,
    MatRow,
    MatRowDef,
    MatSuffix,
    MatTable,
    NgTemplateOutlet,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    MatDateRangeInput,
    MatDateRangePicker,
    MatEndDate,
    MatStartDate,
    MatHeaderCellDef,
    MatNoDataRow,
    MatTooltip,
    MatTabsModule,
    NgClass,
    NgIf,
    PageLoaderComponent,
  ],
  templateUrl: './technical-notifications.component.html',
  styleUrl: './technical-notifications.component.css',
})
export class TechnicalNotificationsComponent implements OnInit {
  #dialog = inject(MatDialog);
  #destroyRef = inject(DestroyRef);
  #activatedRoute = inject(ActivatedRoute);
  #router = inject(Router);
  #translate = inject(TranslateService);
  #languageService = inject(LanguageSupportService);

  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  displayedColumns = [
    'title',
    'body',
    'startDate',
    'endDate',
    'created',
    'targetUserType',
    'status',
  ];
  dataSource = new MatTableDataSource<TechnicalNotificationResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  isLoading = signal<boolean>(false);
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;
  length = 50;
  expandedElement: TechnicalNotificationResponse | null;
  currentLanguageTab = Language.Hy;

  protected readonly languages = [
    { key: 'hy', label: 'Հայերեն', enum: Language.Hy },
    { key: 'ru', label: 'Русский', enum: Language.Ru },
    { key: 'en', label: 'English', enum: Language.En },
  ];

  get languageTabIndex(): number {
    return this.languages.findIndex((l) => l.enum === this.currentLanguageTab);
  }

  constructor() {
    this.#translate.onLangChange
      .pipe(
        takeUntilDestroyed(),
        tap((_) => {
          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
            queryParamsHandling: 'preserve',
            onSameUrlNavigation: 'reload',
          });
        }),
      )
      .subscribe();
  }

  ngOnInit() {
    this.isLoading.set(true);
    this.buildFilterForm();
    this.subscribeToFilter();
    this.#activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfTechnicalNotificationResponse),
        tap((data) => {
          const queryParams = Object.assign(
            new GetTechnicalNotificationsQuery(),
            this.#activatedRoute.snapshot.queryParams,
          );
          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<TechnicalNotificationResponse>(data.items);
          } else {
            this.dataSource.data = data.items;
          }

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
      .subscribe();
  }

  onPageChange(event: PageEvent) {
    this.isLoading.set(true);
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

    this.#router.navigate([], {
      relativeTo: this.#activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge',
    });
    this.isLoading.set(false);
  }

  onTabChange(index: number) {
    const lang = this.languages[index];
    this.currentLanguageTab = lang.enum;
    this.#router.navigate([], {
      relativeTo: this.#activatedRoute,
      queryParams: {
        language: lang.key,
        pageNumber: 1,
      },
      queryParamsHandling: 'merge',
    });
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      startDate: new FormControl(),
      endDate: new FormControl(),
    });
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        debounceTime(800),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const formattedValue = { ...value };

          if (value.startDate) {
            formattedValue.startDate = formatDate(value.startDate, 'yyyy-MM-dd HH:mm', 'hy-AM');
          }
          if (value.endDate) {
            formattedValue.endDate = formatDate(value.endDate, 'yyyy-MM-dd HH:mm', 'hy-AM');
          }

          const currentParams = this.#activatedRoute.snapshot.queryParams;
          if (this.isDataSame(currentParams, formattedValue)) {
            return;
          }

          this.isLoading.set(true);
          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
            queryParams: {
              ...formattedValue,
              pageNumber: 1,
            },
            queryParamsHandling: 'merge',
          });

          this.isLoading.set(false);
        }),
      )
      .subscribe();
  }

  private isDataSame(params: any, formValue: any): boolean {
    return params.startDate === formValue.startDate && params.endDate === formValue.endDate;
  }

  clearFilters() {
    this.filterForm.reset();
  }

  /** Checks whether an element is expanded. */
  isExpanded(element: any) {
    return this.expandedElement === element;
  }

  /** Toggles the expanded state of an element. */
  toggle(element: any) {
    this.expandedElement = this.isExpanded(element) ? null : element;
  }

  checkQueryParams(query: GetTechnicalNotificationsQuery) {
    return !!query.startDate || !!query.endDate;
  }

  patchQueryParams(queryParams) {
    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.startDate) {
        this.filterForm
          .get('startDate')
          .patchValue(new Date(queryParams.startDate), { emitEvent: false });
      }

      if (queryParams.endDate) {
        this.filterForm
          .get('endDate')
          .patchValue(new Date(queryParams.endDate), { emitEvent: false });
      }
    }

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;

    const langParam = queryParams['language'];
    if (langParam) {
      if (isNaN(Number(langParam))) {
        this.currentLanguageTab = this.#languageService.convertLangStrToEnum(langParam);
      } else {
        this.currentLanguageTab = Number(langParam);
      }
    } else {
      this.currentLanguageTab = Language.Hy;
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
  }

  openCreateDianlog() {
    this.#dialog
      .open(CreateTechnicalNoitificationComponent, {
        disableClose: true,
        minWidth: '570px',
        height: 'auto',
      })
      .afterClosed()
      .pipe(
        filter(Boolean),
        tap((_) => {
          this.isLoading.set(true);
          this.#router.navigated = false;
          this.#router
            .navigate([], {
              relativeTo: this.#activatedRoute,
              queryParams: this.#activatedRoute.snapshot.queryParams,
              queryParamsHandling: 'merge',
            })
            .then(() => {
              this.isLoading.set(false);
            });
        }),
      )
      .subscribe();
  }

  getPlainText(html: string): string {
    const div = document.createElement('div');
    div.innerHTML = html;
    return div.textContent || div.innerText || '';
  }

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
  protected readonly NotificationStatus = NotificationStatus;
  protected readonly NotificationTargetUserType = NotificationTargetUserType;
}
