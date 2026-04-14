import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, switchMap, tap } from 'rxjs/operators';
import { delay, of } from 'rxjs';
import { AuditResponse, PaginatedListOfAuditResponse } from '../../web-api-client';
import { MatTableModule, MatTableDataSource } from '@angular/material/table';
import { ActivatedRoute, Router } from '@angular/router';
import { AuditService, GetAuditQuery } from './audit.service';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatIcon } from '@angular/material/icon';
import { MatButton, MatIconButton } from '@angular/material/button';
import { DatePipe, formatDate, NgClass, NgForOf } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { PrettyJsonPipe } from '../../core/pipes/pretty-json.pipe';
import { SafeHtmlPipe } from '../../core/pipes/safe-html.pipe';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { AppConstants } from '../../core/constants/app.constants';
import { FilterUtils } from '../../core/utils/filter-utils';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { NgTemplateOutlet } from '@angular/common';

@Component({
  selector: 'app-audit',
  standalone: true,
  imports: [
    MatTableModule,
    MatIcon,
    MatIconButton,
    MatPaginator,
    TranslatePipe,
    MatButton,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
    MatSuffix,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    DatePipe,
    PrettyJsonPipe,
    SafeHtmlPipe,
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatEndDate,
    MatStartDate,
    NgForOf,
    NgClass,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './audit.component.html',
  styleUrl: './audit.component.css',
})
export class AuditComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private auditService = inject(AuditService);
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  displayedColumns = ['id', 'tableName', 'loggedAt', 'expand'];
  dataSource = new MatTableDataSource<AuditResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;
  expandedElement: AuditResponse | null;
  tableNames: string[] = [];

  ngOnInit() {
    this.isLoading.set(true);
    this.buildFilterForm();
    this.subscribeToFilter();
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfAuditResponse),
        tap((data) => {
          const queryParams = Object.assign(
            new GetAuditQuery(),
            this.activatedRoute.snapshot.queryParams,
          );
          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<AuditResponse>(data.items);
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
        switchMap(() => this.auditService.getAuditTableName()),
        tap((res) => {
          this.tableNames = res;
        }),
      )
      .subscribe({
        error: () => this.isLoading.set(false),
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

  buildFilterForm() {
    this.filterForm = new FormGroup({
      id: new FormControl(),
      dateFrom: new FormControl(),
      dateTo: new FormControl(),
      tableName: new FormControl(),
    });
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const formattedValue = { ...value };

          if (value.dateFrom) {
            formattedValue.dateFrom = formatDate(value.dateFrom, 'yyyy-MM-dd HH:mm', 'hy-AM');
          }
          if (value.dateTo) {
            formattedValue.dateTo = formatDate(value.dateTo, 'yyyy-MM-dd HH:mm', 'hy-AM');
          }

          const currentParams = this.activatedRoute.snapshot.queryParams;
          if (this.isDataSame(currentParams, formattedValue)) {
            return;
          }

          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: {
              ...formattedValue,
              pageNumber: 1,
            },
            queryParamsHandling: 'merge',
          });
        }),
      )
      .subscribe();
  }

  private isDataSame(params: any, formValue: any): boolean {
    return (
      params.id === formValue.id &&
      params.tableName === formValue.tableName &&
      params.dateFrom === formValue.dateFrom &&
      params.dateTo === formValue.dateTo
    );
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

  checkQueryParams(query: GetAuditQuery) {
    return !!query.id || !!query.dateFrom || !!query.dateTo || !!query.tableName;
  }

  patchQueryParams(queryParams) {
    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.dateFrom) {
        this.filterForm
          .get('dateFrom')
          .patchValue(new Date(queryParams.dateFrom), { emitEvent: false });
      }

      if (queryParams.dateTo) {
        this.filterForm
          .get('dateTo')
          .patchValue(new Date(queryParams.dateTo), { emitEvent: false });
      }
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
