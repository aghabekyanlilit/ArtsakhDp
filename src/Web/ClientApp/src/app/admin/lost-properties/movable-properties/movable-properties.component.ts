import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { GetMovablePropertiesQuery, LostPropertiesService } from '../lost-properties.service';
import {
  InformationType,
  LandInfoResponse,
  MovablePropertyInfoResponse,
  MovablePropertyType,
  PaginatedListOfMovablePropertyInfoResponse,
  VerificationStatus,
} from '../../../web-api-client';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { StatusTab } from '../../people/people.component';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, filter, map, switchMap, tap } from 'rxjs/operators';
import { concatMap, debounceTime, distinctUntilChanged, finalize, throwError } from 'rxjs';
import {
  PropertyDetails,
  PropertyDetailsDialogComponent,
  PropertyType,
} from '../property-details-dialog/property-details-dialog.component';
import { AddressFormComponent } from '../../../shared/address-form/address-form.component';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { MatTab, MatTabGroup, MatTabLabel } from '@angular/material/tabs';
import { DatePipe, formatDate, NgClass, NgForOf, NgIf, NgTemplateOutlet } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatTooltip } from '@angular/material/tooltip';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import { ChangeStatusComponent, ChangeStatusData } from '../change-status/change-status.component';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { getActionType } from '../change-status/getActionType';
import { HasPermissionDirective } from '../../../core/directives/permissions/has-permission.directive';
import { MatMenu, MatMenuContent, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { VerificationStatusComponent } from '../../../shared/verification-status/verification-status.component';
import { EmptyViewComponent } from '../../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../../core/constants/app.constants';
import { FilterUtils } from '../../../core/utils/filter-utils';

@Component({
  selector: 'app-movable-properties',
  standalone: true,
  imports: [
    AddressFormComponent,
    FormsModule,
    MatButton,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatOption,
    MatPaginator,
    MatSelect,
    MatSuffix,
    MatTab,
    MatTabGroup,
    MatTabLabel,
    MatTableModule,
    NgForOf,
    NgIf,
    NgTemplateOutlet,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatTooltip,
    DatePipe,
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatEndDate,
    MatStartDate,
    RouterLink,
    MatProgressSpinner,
    LoaderComponent,
    HasPermissionDirective,
    MatMenu,
    MatMenuContent,
    MatMenuItem,
    MatMenuTrigger,
    VerificationStatusComponent,
    EmptyViewComponent,
    NgClass,
  ],
  templateUrl: './movable-properties.component.html',
  styleUrl: './movable-properties.component.css',
})
export class MovablePropertiesComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private dialog = inject(MatDialog);
  private lostProperties = inject(LostPropertiesService);
  private translate = inject(TranslateService);
  private snackbar = inject(SnackbarService);
  protected readonly movablePropertyType = MovablePropertyType;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  selectedIndex = signal<number>(0);
  displayedColumns = [
    'code',
    'type',
    'registrationNumber',
    'brand',
    'bodyType',
    'releaseDate',
    'vinCode',
    'owner',
    'coOwners',
    'actions',
  ];
  dataSource = new MatTableDataSource<MovablePropertyInfoResponse>([]);
  movablePropertyTypes = Object.keys(MovablePropertyType).filter((key) => !isNaN(Number(key)));
  @ViewChild(MatPaginator) paginator: MatPaginator;
  protected readonly VerificationStatus = VerificationStatus;
  filterForm: FormGroup;
  isLoading = false;
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;
  statusTabs: StatusTab[] = [
    { tab: 0, status: VerificationStatus.None, icon: 'all_inbox' },
    { tab: 1, status: VerificationStatus.Pending, icon: 'inbox' },
    { tab: 2, status: VerificationStatus.InProgress, icon: 'autorenew' },
    { tab: 3, status: VerificationStatus.UnderReview, icon: 'rule' },
    { tab: 4, status: VerificationStatus.Approved, icon: 'task_alt' },
    { tab: 5, status: VerificationStatus.Rejected, icon: 'highlight_off' },
  ];

  ngOnInit() {
    this.buildFilterForm();
    this.subscribeToFilter();

    this.translate.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        concatMap((_) => {
          this.router.navigated = false;
          return this.router.navigate([], {
            queryParams: this.activatedRoute.snapshot.queryParams,
          });
        }),
      )
      .subscribe();

    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfMovablePropertyInfoResponse),
        tap((data) => {
          this.isLoading = true;
          const queryParams = Object.assign(
            new GetMovablePropertiesQuery(),
            this.activatedRoute.snapshot.queryParams,
          );

          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<MovablePropertyInfoResponse>(data.items);
          } else {
            this.dataSource.data = data.items;
          }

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
      code: new FormControl(),
      brand: new FormControl(),
      bodyType: new FormControl(),
      type: new FormControl(),
      vinCode: new FormControl(),
      registrationNumber: new FormControl(),
      releaseDateStart: new FormControl(),
      releaseDateEnd: new FormControl(),
    });
  }

  onTabChange(event: any) {
    const status = this.statusTabs.find((x) => x.tab === event).status;

    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        verificationStatus: status,
      },
      queryParamsHandling: 'merge',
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
      queryParamsHandling: 'merge',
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
          if (!!this.filterForm.get('releaseDateStart')?.value) {
            value.releaseDateStart = formatDate(
              this.filterForm.get('releaseDateStart')?.value,
              'yyyy-MM-dd HH:mm',
              'hy-AM',
            );
          }

          if (!!this.filterForm.get('releaseDateEnd')?.value) {
            value.releaseDateEnd = formatDate(
              this.filterForm.get('releaseDateEnd')?.value,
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

  focusField(event: Event) {
    event.stopPropagation();
  }

  get address() {
    return this.filterForm.get('address') as FormGroup;
  }

  showDetails(movableProperty: LandInfoResponse) {
    this.isLoading = true;

    this.lostProperties
      .getMovablePropertyById(movableProperty.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res) => {
          let movablePropertyData = new PropertyDetails();
          movablePropertyData.propertyType = PropertyType.movableProperty;
          movablePropertyData.propertyData = res;
          return movablePropertyData;
        }),
        tap(() => (this.isLoading = false)),
        switchMap((movablePropertyData) =>
          this.dialog
            .open(PropertyDetailsDialogComponent, {
              data: movablePropertyData,
              width: '40%',
              height: '100vh',
              minHeight: '100vh',
              position: {
                right: '0',
              },
              panelClass: 'property-details-dialog',
            })
            .afterClosed(),
        ),
      )
      .subscribe();
  }

  checkQueryParams(query: GetMovablePropertiesQuery) {
    return (
      !!query.code ||
      !!query.brand ||
      !!query.bodyType ||
      !!query.type ||
      !!query.registrationNumber ||
      !!query.releaseDateEnd ||
      !!query.releaseDateStart ||
      !!query.vinCode
    );
  }

  patchQueryParams(queryParams) {
    let selectedTab = !!queryParams.verificationStatus
      ? this.statusTabs.find((x) => x.status == queryParams.verificationStatus).tab
      : 0;
    this.selectedIndex.set(selectedTab);

    if (this.selectedIndex() == 0) {
      if (!this.displayedColumns.includes('verificationStatus')) {
        this.displayedColumns.splice(this.displayedColumns.length - 1, 0, 'verificationStatus');
      }
    } else {
      this.displayedColumns = this.displayedColumns.filter((name) => name != 'verificationStatus');
    }

    if (!!this.checkQueryParams(queryParams)) {
      this.filterForm.patchValue(queryParams, { emitEvent: false });
      this.filterDrawerOpened.set(true);

      if (queryParams.releaseDateStart) {
        this.filterForm
          .get('releaseDateStart')
          .patchValue(new Date(queryParams.releaseDateStart), { emitEvent: false });
      }

      if (queryParams.releaseDateEnd) {
        this.filterForm
          .get('releaseDateEnd')
          .patchValue(new Date(queryParams.releaseDateEnd), { emitEvent: false });
      }
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  moveAhead(property: MovablePropertyInfoResponse) {
    this.changeStatus(property, 'ahead');
  }

  moveBack(property: MovablePropertyInfoResponse) {
    this.changeStatus(property, 'back');
  }

  reject(property: MovablePropertyInfoResponse) {
    this.changeStatus(property, 'reject');
  }

  changeStatus(property: MovablePropertyInfoResponse, direction: 'ahead' | 'back' | 'reject') {
    const dialogRef = this.dialog.open(ChangeStatusComponent, {
      data: {
        entityId: property.id,
        informationType: InformationType.MovableProperty,
        direction: direction,
        title: 'changeStatus.' + direction + '.movableProperty',
        currentStatus: property.verificationStatus,
        titleValue: '',
      } as ChangeStatusData,
      width: '30%',
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        filter((res) => !!res),
        concatMap((_) => {
          this.router.navigated = false;
          return this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: {
              pageNumber:
                this.dataSource.data.length == 1 && this.pageIndex != 0
                  ? this.pageIndex
                  : this.pageIndex + 1,
            },
            queryParamsHandling: 'merge',
          });
        }),
      )
      .subscribe();
  }

  export() {
    this.isLoading = true;
    const queryParams = this.activatedRoute.snapshot.queryParams;
    let query = Object.assign(new GetMovablePropertiesQuery(), queryParams);

    this.lostProperties
      .exportMovableProperties(query)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          const blob = new Blob([res.data], {
            type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
          });
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = 'movable-properties.xlsx';
          a.click();
          window.URL.revokeObjectURL(url);
        }),
        catchError((res) => {
          this.snackbar.error(this.translate.instant('messages.fileDownloadFailed'));
          return throwError(() => res);
        }),
        finalize(() => (this.isLoading = false)),
      )
      .subscribe();
  }

  protected readonly getActionType = getActionType;
  protected readonly InformationType = InformationType;
}
