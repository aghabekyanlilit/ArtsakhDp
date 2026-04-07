import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import {
  ActionType,
  BuildingInfoResponse,
  BuildingType,
  InformationType,
  PaginatedListOfBuildingInfoResponse,
  RepublicFilter,
  VerificationStatus,
} from '../../../web-api-client';
import { MatTab, MatTabGroup, MatTabLabel } from '@angular/material/tabs';
import { NgClass, NgIf, NgTemplateOutlet } from '@angular/common';
import { StatusTab } from '../../people/people.component';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, filter, map, switchMap, tap } from 'rxjs/operators';
import { concatMap, debounceTime, distinctUntilChanged, finalize, throwError } from 'rxjs';
import { AddressFormComponent } from '../../../shared/address-form/address-form.component';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { MatDialog } from '@angular/material/dialog';
import {
  PropertyDetails,
  PropertyDetailsDialogComponent,
  PropertyType,
} from '../property-details-dialog/property-details-dialog.component';
import { GetBuildingsQuery, LostPropertiesService } from '../lost-properties.service';
import { ChangeStatusComponent, ChangeStatusData } from '../change-status/change-status.component';
import { HasPermissionDirective } from '../../../core/directives/permissions/has-permission.directive';
import { getActionType } from '../change-status/getActionType';
import { LoaderComponent } from '../../../shared/loader/loader.component';
import { MatMenu, MatMenuContent, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { VerificationStatusComponent } from '../../../shared/verification-status/verification-status.component';
import { EmptyViewComponent } from '../../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../../core/constants/app.constants';
import { FilterUtils } from '../../../core/utils/filter-utils';
import { UserStateService } from '../../../core/services/user-state.service';

@Component({
  selector: 'app-buildings',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDrawer,
    MatDrawerContainer,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatPaginator,
    MatTab,
    MatTabGroup,
    MatTabLabel,
    NgTemplateOutlet,
    MatTableModule,
    AddressFormComponent,
    MatOption,
    MatSelect,
    NgIf,
    RouterLink,
    HasPermissionDirective,
    LoaderComponent,
    MatMenuTrigger,
    MatMenu,
    MatMenuItem,
    MatMenuContent,
    VerificationStatusComponent,
    EmptyViewComponent,
    NgClass,
  ],
  templateUrl: './buildings.component.html',
  styleUrl: './buildings.component.css',
})
export class BuildingsComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private dialog = inject(MatDialog);
  private lostProperties = inject(LostPropertiesService);
  private translate = inject(TranslateService);
  private snackbar = inject(SnackbarService);
  protected userStateService = inject(UserStateService);
  protected readonly BuildingType = BuildingType;
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  selectedIndex = signal<number>(0);
  displayedColumns = [
    'code',
    'buildingType',
    'registrationNumber',
    'square',
    'registrationAddress',
    'owner',
    'coOwners',
    'actions',
  ];
  dataSource = new MatTableDataSource<BuildingInfoResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  protected readonly VerificationStatus = VerificationStatus;
  protected readonly ActionType = ActionType;
  protected readonly InformationType = InformationType;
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
        map((data: any) => data.paginatedList as PaginatedListOfBuildingInfoResponse),
        tap((data) => {
          this.isLoading = true;
          const queryParams = Object.assign(
            new GetBuildingsQuery(),
            this.activatedRoute.snapshot.queryParams,
          );
          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<BuildingInfoResponse>(data.items);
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

  buildFilterForm() {
    this.filterForm = new FormGroup({
      code: new FormControl(),
      certificateNumber: new FormControl(),
      minArea: new FormControl(),
      maxArea: new FormControl(),
      buildingType: new FormControl(),
      address: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl(),
      }),
    });
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        debounceTime(800),
        distinctUntilChanged(),
        tap((value) => {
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

  showDetails(building: BuildingInfoResponse) {
    this.isLoading = true;

    this.lostProperties
      .getBuildingById(building.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((res) => {
          let buildingData = new PropertyDetails();
          buildingData.propertyType = PropertyType.buildings;
          buildingData.propertyData = res;
          return buildingData;
        }),
        tap(() => (this.isLoading = false)),
        switchMap((buildingData) =>
          this.dialog
            .open(PropertyDetailsDialogComponent, {
              data: buildingData,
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

  checkQueryParams(query: GetBuildingsQuery) {
    return (
      !!query.code ||
      !!query.certificateNumber ||
      !!query.minArea ||
      !!query.maxArea ||
      !!query.buildingType ||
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
    }
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  moveAhead(building: BuildingInfoResponse) {
    this.changeStatus(building, 'ahead');
  }

  moveBack(building: BuildingInfoResponse) {
    this.changeStatus(building, 'back');
  }

  reject(building: BuildingInfoResponse) {
    this.changeStatus(building, 'reject');
  }

  changeStatus(building: BuildingInfoResponse, direction: 'ahead' | 'back' | 'reject') {
    const dialogRef = this.dialog.open(ChangeStatusComponent, {
      data: {
        entityId: building.id,
        informationType: InformationType.Building,
        direction: direction,
        title: 'changeStatus.' + direction + '.building',
        currentStatus: building.verificationStatus,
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

  exportBuildings() {
    this.isLoading = true;
    const queryParams = this.activatedRoute.snapshot.queryParams;
    let query = Object.assign(new GetBuildingsQuery(), queryParams);

    this.lostProperties
      .exportBuildings(query)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          const blob = new Blob([res.data], {
            type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
          });
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = 'buildings.xlsx';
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
  protected readonly RepublicFilter = RepublicFilter;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
