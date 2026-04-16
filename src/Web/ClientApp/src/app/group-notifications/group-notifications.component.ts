import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import {
  NotificationResponse,
  NotificationSendingType,
  PaginatedListOfNotificationResponse,
} from '../web-api-client';
import { DatePipe, formatDate, NgClass, NgForOf, NgIf } from '@angular/common';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { TranslatePipe } from '@ngx-translate/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, delay, distinctUntilChanged, finalize, of } from 'rxjs';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButton, MatIconButton } from '@angular/material/button';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { EmptyViewComponent } from '../shared/empty-view/empty-view.component';
import { AppConstants } from '../core/constants/app.constants';
import { FilterUtils } from '../core/utils/filter-utils';
import { PageLoaderComponent } from '../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-group-notifications',
  standalone: true,
  imports: [
    MatDrawer,
    MatDrawerContainer,
    DatePipe,
    MatIcon,
    MatPaginator,
    MatTableModule,
    TranslatePipe,
    MatButton,
    FormsModule,
    MatDatepickerToggle,
    MatFormField,
    MatIconButton,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
    MatSuffix,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    MatDateRangeInput,
    MatDateRangePicker,
    MatEndDate,
    MatStartDate,
    NgForOf,
    RouterLink,
    EmptyViewComponent,
    NgClass,
    NgIf,
    PageLoaderComponent,
  ],
  templateUrl: './group-notifications.component.html',
  styleUrl: './group-notifications.component.css',
})
export class GroupNotificationsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  protected readonly sendingType = NotificationSendingType;
  protected readonly NotificationSendingType = NotificationSendingType;
  dataSource = new MatTableDataSource<NotificationResponse>([]);
  displayedColumns: string[] = ['title', 'date', 'sendingTypes', 'receiversCount', 'details'];
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  ngOnInit() {
    this.isLoading.set(true);
    this.buildFilterForm();
    this.subscribeToFilter();
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfNotificationResponse),
        tap((data) => {
          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<NotificationResponse>(data.items);
          } else {
            this.dataSource.data = data.items;
          }

          this.patchQueryParams(this.activatedRoute.snapshot.queryParams);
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
      title: new FormControl(),
      createdStart: new FormControl(),
      createdEnd: new FormControl(),
      sendingType: new FormControl(),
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

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const currentParams = this.activatedRoute.snapshot.queryParams;

          const query: any = { ...value };

          // Formatting dates...
          if (value.createdStart)
            query.createdStart = formatDate(value.createdStart, 'yyyy-MM-dd HH:mm', 'hy-AM');
          if (value.createdEnd)
            query.createdEnd = formatDate(value.createdEnd, 'yyyy-MM-dd HH:mm', 'hy-AM');

          const filtersChanged = this.checkIfFiltersChanged(currentParams, query);

          if (filtersChanged) {
            query.pageNumber = 1;
          } else {
            query.pageNumber = currentParams.pageNumber || 1;
          }

          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: query,
            queryParamsHandling: 'merge',
          });
        }),
      )
      .subscribe();
  }

  private checkIfFiltersChanged(currentParams: any, newFilters: any): boolean {
    return (
      currentParams.title !== newFilters.title ||
      currentParams.sendingType != newFilters.sendingType ||
      currentParams.createdStart !== newFilters.createdStart ||
      currentParams.createdEnd !== newFilters.createdEnd
    );
  }

  clearFilters() {
    this.filterForm.reset();
  }

  patchQueryParams(queryParams) {
    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.createdStart) {
        this.filterForm
          .get('createdStart')
          .patchValue(new Date(queryParams.createdStart), { emitEvent: false });
      }

      if (queryParams.createdEnd) {
        this.filterForm
          .get('createdEnd')
          .patchValue(new Date(queryParams.createdEnd), { emitEvent: false });
      }

      if (queryParams.sendingType != null) {
        const typeValue = Number(queryParams.sendingType);
        this.filterForm.get('sendingType').patchValue(typeValue, { emitEvent: false });
      }
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  checkQueryParams(query) {
    return !!query.title || !!query.createdStart || !!query.createdEnd || !!query.sendingType;
  }

  clearValue(controlName: string) {
    this.filterForm.get(controlName)?.reset();
  }

  navigateToCreate() {
    this.isLoading.set(true);

    setTimeout(() => {
      this.router.navigate(['create'], { relativeTo: this.activatedRoute });
    }, 1000);
  }

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
