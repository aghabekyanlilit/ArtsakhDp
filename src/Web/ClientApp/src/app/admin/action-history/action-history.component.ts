import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { DatePipe, formatDate, NgClass, NgForOf } from '@angular/common';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import {
  MatDatepickerModule,
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
} from '@angular/material/datepicker';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput, MatInputModule } from '@angular/material/input';
import {
  MAT_DATE_LOCALE,
  MatOption,
  provideNativeDateAdapter,
  DateAdapter,
} from '@angular/material/core';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatSelect } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ActivatedRoute, Router } from '@angular/router';
import {
  ActionHistoryResponse,
  EntityType,
  HistoryEventType,
  NotificationDeliveryScope,
  OrganizationType,
  PaginatedListOfActionHistoryResponse,
} from '../../web-api-client';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, tap } from 'rxjs/operators';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { GetActionHistoryQuery } from './action-history.service';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../core/constants/app.constants';
import { CopyContentComponent } from '../../shared/copy-content/copy-content.component';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { FilterUtils } from '../../core/utils/filter-utils';

@Component({
  selector: 'app-action-history',
  standalone: true,
  imports: [
    DatePipe,
    MatButton,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPaginator,
    MatTableModule,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatDatepickerToggle,
    MatSelect,
    MatOption,
    NgForOf,
    EmptyViewComponent,
    MatDateRangeInput,
    MatDateRangePicker,
    MatFormFieldModule,
    MatDatepickerModule,
    MatInputModule,
    CopyContentComponent,
    NgClass,
  ],
  templateUrl: './action-history.component.html',
  styleUrl: './action-history.component.css',
  providers: [
    DatePipe,
    provideNativeDateAdapter(),
    {
      provide: MAT_DATE_LOCALE,
      useFactory: (languageService: LanguageSupportService) => languageService.localeMappingValue,
      deps: [LanguageSupportService],
    },
  ],
})
export class ActionHistoryComponent implements OnInit {
  constructor(
    private _adapter: DateAdapter<any>,
    private _languageService: LanguageSupportService,
  ) {
    this._adapter.setLocale(this._languageService.localeMappingValue);
  }
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  displayedColumns = [
    'entityId',
    'entityType',
    'eventType',
    'targetDisplayName',
    'performedBy',
    'performedByRole',
    'performedAt',
  ];
  dataSource = signal<ActionHistoryResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;
  entityTypes = Object.keys(EntityType).filter((key) => !isNaN(Number(key)));
  eventTypes = Object.keys(HistoryEventType).filter((key) => !isNaN(Number(key)));

  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfActionHistoryResponse),
        tap((data) => {
          this.isLoading.set(true);
          this.dataSource.set(data.items);

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(Object.assign(new GetActionHistoryQuery(), queryParams));
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
          this.isLoading.set(false);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      entityType: new FormControl(),
      historyEventType: new FormControl(),
      targetDisplayName: new FormControl(),
      userFirstName: new FormControl(),
      userLastName: new FormControl(),
      userEmail: new FormControl(),
      fromDate: new FormControl(),
      toDate: new FormControl(),
    });
  }

  onPageChange(event: PageEvent) {
    this.isLoading.set(true);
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
    this.isLoading.set(false);
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const queryParams = { ...value };

          if (queryParams.fromDate instanceof Date) {
            queryParams.fromDate = formatDate(
              queryParams.fromDate,
              'yyyy-MM-dd HH:mm',
              this._languageService.localeMappingValue || 'hy-AM',
            );
          }

          if (queryParams.toDate instanceof Date) {
            queryParams.toDate = formatDate(
              queryParams.toDate,
              'yyyy-MM-dd HH:mm',
              this._languageService.localeMappingValue || 'hy-AM',
            );
          }

          const currentParams = this.activatedRoute.snapshot.queryParams;

          const isSame = Object.keys(queryParams).every((key) => {
            return String(queryParams[key] || '') === String(currentParams[key] || '');
          });

          if (isSame) return;

          this.isLoading.set(true);
          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: {
              ...queryParams,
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

  patchQueryParams(queryParams: GetActionHistoryQuery) {
    if (!!this.checkQueryParams(queryParams)) {
      const patchValue: any = { ...queryParams };

      if (queryParams.fromDate) {
        patchValue.fromDate = new Date(queryParams.fromDate);
      }

      if (queryParams.toDate) {
        patchValue.toDate = new Date(queryParams.toDate);
      }

      this.filterForm.patchValue(patchValue, { emitEvent: false });
      this.filterDrawerOpened.set(true);
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  checkQueryParams(query: GetActionHistoryQuery) {
    return (
      !!query.entityType ||
      !!query.historyEventType ||
      !!query.userFirstName ||
      !!query.userLastName ||
      !!query.userEmail ||
      !!query.fromDate ||
      !!query.toDate ||
      !!query.targetDisplayName
    );
  }

  protected readonly EntityType = EntityType;
  protected readonly HistoryEventType = HistoryEventType;
  protected readonly OrganizationType = OrganizationType;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
  protected readonly NotificationDeliveryScope = NotificationDeliveryScope;
}
