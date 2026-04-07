import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { GetLegalEntitiesQuery, LostPropertiesService } from '../lost-properties.service';
import {
  InformationType,
  LegalPersonInfoResponse,
  OrganizationType,
  PaginatedListOfLegalPersonInfoResponse,
  RepublicFilter,
  VerificationStatus,
} from '../../../web-api-client';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { StatusTab } from '../../people/people.component';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { concatMap, debounceTime, distinctUntilChanged, finalize, throwError } from 'rxjs';
import { catchError, filter, map, switchMap, tap } from 'rxjs/operators';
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
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import { ChangeStatusComponent, ChangeStatusData } from '../change-status/change-status.component';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { getActionType } from '../change-status/getActionType';
import { HasPermissionDirective } from '../../../core/directives/permissions/has-permission.directive';
import { MatMenu, MatMenuContent, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { VerificationStatusComponent } from '../../../shared/verification-status/verification-status.component';
import { EmptyViewComponent } from '../../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../../core/constants/app.constants';
import { FilterUtils } from '../../../core/utils/filter-utils';
import { UserStateService } from '../../../core/services/user-state.service';

@Component({
  selector: 'app-legal-entities',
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
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatEndDate,
    MatStartDate,
    DatePipe,
    RouterLink,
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
  templateUrl: './legal-entities.component.html',
  styleUrl: './legal-entities.component.css',
})
export class LegalEntitiesComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private dialog = inject(MatDialog);
  private lostProperties = inject(LostPropertiesService);
  private translate = inject(TranslateService);
  private snackbar = inject(SnackbarService);
  protected userStateService = inject(UserStateService);
  protected readonly organizationType = OrganizationType;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  selectedIndex = signal<number>(0);
  displayedColumns = [
    'code',
    'name',
    'organizationType',
    'registrationNumber',
    'taxNumber',
    'registrationDate',
    'ownershipPercentage',
    'lastYearTurnover',
    'assetsValue',
    'registrationAddress',
    'owner',
    'coOwners',
    'actions',
  ];
  dataSource = new MatTableDataSource<LegalPersonInfoResponse>([]);
  organizationTypes = Object.keys(OrganizationType).filter((key) => !isNaN(Number(key)));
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
        map((data: any) => data.paginatedList as PaginatedListOfLegalPersonInfoResponse),
        tap((data) => {
          this.isLoading = true;
          const queryParams = Object.assign(
            new GetLegalEntitiesQuery(),
            this.activatedRoute.snapshot.queryParams,
          );
          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<LegalPersonInfoResponse>(data.items);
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
      name: new FormControl(),
      taxNumber: new FormControl(),
      organizationType: new FormControl(),
      minOwnershipPercentage: new FormControl(),
      maxOwnershipPercentage: new FormControl(),
      registrationNumber: new FormControl(),
      registrationDateStart: new FormControl(),
      registrationDateEnd: new FormControl(),
      address: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl(),
      }),
    });
  }

  onTabChange(event: any) {
    this.isLoading = true;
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
          if (!!this.filterForm.get('registrationDateStart')?.value) {
            value.registrationDateStart = formatDate(
              this.filterForm.get('registrationDateStart')?.value,
              'yyyy-MM-dd HH:mm',
              'hy-AM',
            );
          }

          if (!!this.filterForm.get('registrationDateEnd')?.value) {
            value.registrationDateEnd = formatDate(
              this.filterForm.get('registrationDateEnd')?.value,
              'yyyy-MM-dd HH:mm',
              'hy-AM',
            );
          }

          const { address, ...rest } = value;

          const queryParams = {
            ...rest,
            ...address, // flatten address fields
          };

          this.router.navigate([], {
            relativeTo: this.activatedRoute,
            queryParams: queryParams,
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

  showDetails(legalEntity: LegalPersonInfoResponse) {
    this.isLoading = true;

    this.lostProperties
      .getLegalEntityById(legalEntity.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res) => {
          let legalEntityData = new PropertyDetails();
          legalEntityData.propertyType = PropertyType.legalEntities;
          legalEntityData.propertyData = res;
          return legalEntityData;
        }),
        tap(() => (this.isLoading = false)),
        switchMap((legalEntityData) =>
          this.dialog
            .open(PropertyDetailsDialogComponent, {
              data: legalEntityData,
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

  checkQueryParams(query: GetLegalEntitiesQuery) {
    return (
      !!query.code ||
      !!query.name ||
      !!query.taxNumber ||
      !!query.organizationType ||
      !!query.registrationNumber ||
      !!query.registrationDateStart ||
      !!query.registrationDateEnd ||
      !!query.minOwnershipPercentage ||
      !!query.maxOwnershipPercentage ||
      !!query.republicId ||
      !!query.provinceId ||
      !!query.communityId ||
      !!query.streetAndNumber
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
      const { republicId, provinceId, communityId, streetAndNumber, ...rest } = queryParams;
      this.filterForm.patchValue(
        {
          ...rest,
          address: { republicId, provinceId, communityId, streetAndNumber },
        },
        { emitEvent: false },
      );
      this.filterDrawerOpened.set(true);

      if (queryParams.registrationDateStart) {
        this.filterForm
          .get('registrationDateStart')
          .patchValue(new Date(queryParams.registrationDateStart), { emitEvent: false });
      }

      if (queryParams.registrationDateEnd) {
        this.filterForm
          .get('registrationDateEnd')
          .patchValue(new Date(queryParams.registrationDateEnd), { emitEvent: false });
      }
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  moveAhead(legalEntity: LegalPersonInfoResponse) {
    this.changeStatus(legalEntity, 'ahead');
  }

  moveBack(legalEntity: LegalPersonInfoResponse) {
    this.changeStatus(legalEntity, 'back');
  }

  reject(legalEntity: LegalPersonInfoResponse) {
    this.changeStatus(legalEntity, 'reject');
  }

  changeStatus(legalEntity: LegalPersonInfoResponse, direction: 'ahead' | 'back' | 'reject') {
    const dialogRef = this.dialog.open(ChangeStatusComponent, {
      data: {
        entityId: legalEntity.id,
        informationType: InformationType.LegalPerson,
        direction: direction,
        title: 'changeStatus.' + direction + '.legalEntity',
        currentStatus: legalEntity.verificationStatus,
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
    let query = Object.assign(new GetLegalEntitiesQuery(), queryParams);

    this.lostProperties
      .exportLegalEntities(query)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          const blob = new Blob([res.data], {
            type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
          });
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = 'legal-entities.xlsx';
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
  protected readonly RepublicFilter = RepublicFilter;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
