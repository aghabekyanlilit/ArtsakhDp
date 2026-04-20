import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import {
  NotificationSendingType,
  PaginatedListOfPersonalNotificationResponse,
  PersonalNotificationResponse,
  SendingState,
} from '../../../web-api-client';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { AppConstants } from '../../../core/constants/app.constants';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { debounceTime, delay, distinctUntilChanged, finalize, of } from 'rxjs';
import { DatePipe, formatDate, NgClass, NgForOf, NgIf } from '@angular/common';
import { GetUserNotificationsForUserQuery } from '../notification.service';
import { EmptyViewComponent } from '../../../shared/empty-view/empty-view.component';
import { MatButton, MatIconButton } from '@angular/material/button';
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
} from '@angular/material/table';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { CopyContentComponent } from '../../../shared/copy-content/copy-content.component';
import { FilterUtils } from '../../../core/utils/filter-utils';
import { MatTooltip } from '@angular/material/tooltip';
import { PageLoaderComponent } from '../../../shared/page-loader/page-loader.component';

@Component({
  selector: 'app-personal-notifications',
  standalone: true,
  imports: [
    DatePipe,
    EmptyViewComponent,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatDrawer,
    MatDrawerContainer,
    MatEndDate,
    MatFormField,
    MatHeaderCell,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPaginator,
    MatRow,
    MatRowDef,
    MatStartDate,
    MatSuffix,
    MatTable,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatHeaderCellDef,
    MatNoDataRow,
    CopyContentComponent,
    NgClass,
    MatTooltip,
    PageLoaderComponent,
  ],
  templateUrl: './personal-notifications.component.html',
  styleUrl: './personal-notifications.component.css',
})
export class PersonalNotificationsComponent implements OnInit {
  #destroyRef = inject(DestroyRef);
  #activatedRoute = inject(ActivatedRoute);
  #router = inject(Router);
  #translate = inject(TranslateService);

  protected readonly displayedColumns = [
    'userId',
    'fullName',
    'socialCard',
    'title',
    'body',
    'sendingTypes',
    'deliveryStatus',
    'email',
    'phoneNumber',
    'createdAt',
  ];
  protected dataSource = signal<PersonalNotificationResponse[]>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  isLoading = signal<boolean>(false);
  length = 50;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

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
        map((data: any) => data.paginatedList as PaginatedListOfPersonalNotificationResponse),
        tap((data) => {
          this.dataSource.set(data.items);

          const queryParams = this.#activatedRoute.snapshot.queryParams;
          this.patchQueryParams(Object.assign(new GetUserNotificationsForUserQuery(), queryParams));
          this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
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
        catchError(() => {
          this.isLoading.set(false);
          return of(null);
        }),
      )
      .subscribe();
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      userId: new FormControl(),
      firstName: new FormControl(),
      lastName: new FormControl(),
      middleName: new FormControl(),
      socialCard: new FormControl(),
      isRead: new FormControl(),
      fromCreated: new FormControl(),
      toCreated: new FormControl(),
    });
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

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.#destroyRef),
        debounceTime(800),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((value) => {
          const queryParams = { ...value };

          if (queryParams.fromCreated) {
            queryParams.fromCreated = formatDate(
              queryParams.fromCreated,
              'yyyy-MM-dd HH:mm',
              'hy-AM',
            );
          }

          if (queryParams.toCreated) {
            queryParams.toCreated = formatDate(queryParams.toCreated, 'yyyy-MM-dd HH:mm', 'hy-AM');
          }

          const currentParams = this.#activatedRoute.snapshot.queryParams;

          const isSame = Object.keys(queryParams).every((key) => {
            return String(queryParams[key] || '') === String(currentParams[key] || '');
          });

          if (isSame) return;

          this.isLoading.set(true);
          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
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

  patchQueryParams(queryParams: GetUserNotificationsForUserQuery) {
    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.fromCreated) {
        this.filterForm
          .get('fromCreated')
          .patchValue(new Date(queryParams.fromCreated), { emitEvent: false });
      }

      if (queryParams.toCreated) {
        this.filterForm
          .get('toCreated')
          .patchValue(new Date(queryParams.toCreated), { emitEvent: false });
      }
    }

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  checkQueryParams(query: GetUserNotificationsForUserQuery) {
    return (
      !!query.userId ||
      !!query.firstName ||
      !!query.lastName ||
      !!query.middleName ||
      !!query.socialCard ||
      !!query.isRead ||
      !!query.fromCreated ||
      !!query.toCreated
    );
  }

  getPlainText(html: string): string {
    const div = document.createElement('div');
    div.innerHTML = html;
    return div.textContent || div.innerText || '';
  }

  protected readonly sendingTypeIcons: Record<number, string> = {
    [NotificationSendingType.Sms]: 'perm_phone_msg',
    [NotificationSendingType.Email]: 'check_circle',
    [NotificationSendingType.InApp]: 'business_messages',
  };

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
  protected readonly sendingType = NotificationSendingType;
  protected readonly sendingStateEnum = SendingState;
}
