import {
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import {
  Gender,
  NotificationResponse,
  NotificationSendingType,
  PaginatedListOfNotificationResponse,
} from '../web-api-client';
import { DatePipe, formatDate, NgForOf } from '@angular/common';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { TranslatePipe } from '@ngx-translate/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, tap } from 'rxjs/operators';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButton, MatIconButton } from '@angular/material/button';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
} from '@angular/forms';
import { AddressFormComponent } from '../shared/address-form/address-form.component';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import {
  MatFormField,
  MatLabel,
  MatSuffix,
} from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { GetLegalEntitiesQuery } from '../admin/lost-properties/lost-properties.service';
import { EmptyViewComponent } from '../shared/empty-view/empty-view.component';
import { AppConstants } from '../core/constants/app.constants';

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
    AddressFormComponent,
    FormsModule,
    MatDatepicker,
    MatDatepickerInput,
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
  ],
  templateUrl: './group-notifications.component.html',
  styleUrl: './group-notifications.component.css',
})
export class GroupNotificationsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  filterDrawerOpened = signal<boolean>(false);
  protected readonly sendingType = NotificationSendingType;
  protected readonly NotificationSendingType = NotificationSendingType;
  dataSource = new MatTableDataSource<NotificationResponse>([]);
  displayedColumns: string[] = [
    'title',
    'date',
    'sendingTypes',
    'receiversCount',
    'details',
  ];
  @ViewChild(MatPaginator) paginator: MatPaginator;
  filterForm: FormGroup;
  isLoading = false;
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map(
          (data: any) =>
            data.paginatedList as PaginatedListOfNotificationResponse,
        ),
        tap((data) => {
          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<NotificationResponse>(
              data.items,
            );
          } else {
            this.dataSource.data = data.items;
          }

          this.patchQueryParams(this.activatedRoute.snapshot.queryParams);
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
          this.isLoading = false;
        }),
        finalize(() => (this.isLoading = false)),
      )
      .subscribe();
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
    this.isLoading = true;
    this.pageIndex = event.pageIndex;
    this.pageSize = event.pageSize;

    // Update query params
    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge', // merge with existing query params
    });
    this.isLoading = false;
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged(),
        tap((value) => {
          if (!!this.filterForm.get('createdStart')?.value) {
            value.createdStart = formatDate(
              this.filterForm.get('createdStart')?.value,
              'yyyy-MM-dd HH:mm',
              'hy-AM',
            );
          }

          if (!!this.filterForm.get('createdEnd')?.value) {
            value.createdEnd = formatDate(
              this.filterForm.get('createdEnd')?.value,
              'yyyy-MM-dd HH:mm',
              'hy-AM',
            );
          }

          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: value,
          });
        }),
        finalize(() => (this.isLoading = false)),
      )
      .subscribe();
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
        this.filterForm
          .get('sendingType')
          .patchValue(typeValue, { emitEvent: false });
      }
    }

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  checkQueryParams(query) {
    return (
      !!query.title ||
      !!query.createdStart ||
      !!query.createdEnd ||
      !!query.sendingType
    );
  }

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
