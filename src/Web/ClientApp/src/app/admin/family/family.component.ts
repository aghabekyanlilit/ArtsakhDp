import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import {
  FamilyHeadResponse,
  IdentityDocumentType,
  OrganizationType,
  PaginatedListOfFamilyHeadResponse,
  VerificationStatus,
} from '../../web-api-client';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { concatMap, debounceTime, delay, distinctUntilChanged, finalize, of, throwError } from 'rxjs';
import { FamilyService, GetFamilyHeadsQuery } from './family.service';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { AddressFormComponent } from '../../shared/address-form/address-form.component';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { DatePipe, NgClass, NgForOf, NgIf, NgTemplateOutlet } from '@angular/common';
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
import { VerificationStatusComponent } from '../../shared/verification-status/verification-status.component';
import { SnackbarService } from '../../core/services/snackbar.service';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../core/constants/app.constants';
import { FilterUtils } from '../../core/utils/filter-utils';

@Component({
  selector: 'app-family',
  standalone: true,
  imports: [
    MatTableModule,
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
    MatSelect,
    MatSuffix,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatPaginator,
    MatTooltip,
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatEndDate,
    MatStartDate,
    NgForOf,
    RouterLink,
    DatePipe,
    VerificationStatusComponent,
    LoaderComponent,
    EmptyViewComponent,
    NgClass,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './family.component.html',
  styleUrl: './family.component.css',
})
export class FamilyComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private familyService = inject(FamilyService);
  private translate = inject(TranslateService);
  private snackbar = inject(SnackbarService);
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  protected readonly identityDocumentType = IdentityDocumentType;
  identityDocumentTypes = Object.keys(IdentityDocumentType).filter((key) => !isNaN(Number(key)));

  displayedColumns = [
    'fullName',
    'socialCard',
    'identityDocumentNumber',
    'birthdate',
    'registrationAddress',
    'phoneNumber',
    'email',
    'verificationStatus',
    'familyMembersCount',
    'actions',
  ];
  dataSource = new MatTableDataSource<FamilyHeadResponse>([]);
  @ViewChild(MatPaginator) paginator: MatPaginator;
  verificationStatuses = Object.keys(VerificationStatus).filter((key) => !isNaN(Number(key)));
  filterForm: FormGroup;
  isLoading = signal<boolean>(false);
  length = 100;
  pageSize = AppConstants.DefaultPageSize;
  pageIndex = 0;

  ngOnInit() {
    this.isLoading.set(true);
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
        map((data: any) => data.paginatedList as PaginatedListOfFamilyHeadResponse),
        tap((data) => {
          const queryParams = Object.assign(
            new GetFamilyHeadsQuery(),
            this.activatedRoute.snapshot.queryParams,
          );
          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<FamilyHeadResponse>(data.items);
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
      .subscribe({
        error: () => this.isLoading.set(false),
      });
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      firstname: new FormControl(),
      lastname: new FormControl(),
      middleName: new FormControl(),
      phoneNumber: new FormControl(),
      email: new FormControl(),
      socialCard: new FormControl(),
      identityDocumentType: new FormControl(),
      identityDocumentNumber: new FormControl(),
      birthdateStart: new FormControl(),
      birthdateEnd: new FormControl(),
      verificationStatus: new FormControl(),
      minFamilyMembersCount: new FormControl(),
      maxFamilyMembersCount: new FormControl(),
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
        map((val) => this.getCleanParams(val)),
        distinctUntilChanged((p, c) => JSON.stringify(p) === JSON.stringify(c)),
        tap((queryParams) => {
          const current = this.getCleanParams(this.activatedRoute.snapshot.queryParams);
          if (JSON.stringify(queryParams) === JSON.stringify(current)) return;

          this.router.navigate([], { relativeTo: this.activatedRoute, queryParams });
        }),
      )
      .subscribe();
  }

  private getCleanParams(value: any): any {
    const { address, pageNumber, pageSize, ...rest } = value;
    const params = { ...rest, ...address };
    const cleaned = {};
    Object.keys(params).forEach((key) => {
      const val = params[key];
      if (val !== null && val !== undefined && val !== '') {
        cleaned[key] = val instanceof Date ? val.toISOString() : String(val);
      }
    });
    return cleaned;
  }

  clearFilters() {
    this.filterForm.reset();
  }
  onPageChange(event: PageEvent) {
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
  }

  checkQueryParams(query: GetFamilyHeadsQuery) {
    return (
      !!query.firstname ||
      !!query.lastname ||
      !!query.middleName ||
      !!query.phoneNumber ||
      !!query.birthdateEnd ||
      !!query.socialCard ||
      !!query.identityDocumentNumber ||
      !!query.identityDocumentType ||
      !!query.birthdateStart ||
      !!query.email ||
      !!query.verificationStatus ||
      !!query.minFamilyMembersCount ||
      !!query.maxFamilyMembersCount ||
      !!query.republicId ||
      !!query.provinceId ||
      !!query.communityId ||
      !!query.streetAndNumber
    );
  }

  patchQueryParams(queryParams) {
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

      if (queryParams.birthdateStart) {
        this.filterForm
          .get('birthdateStart')
          .patchValue(new Date(queryParams.birthdateStart), { emitEvent: false });
      }

      if (queryParams.birthdateEnd) {
        this.filterForm
          .get('birthdateEnd')
          .patchValue(new Date(queryParams.birthdateEnd), { emitEvent: false });
      }
    }

    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  get address() {
    return this.filterForm.get('address') as FormGroup;
  }

  focusField(event: Event) {
    event.stopPropagation();
  }

  export() {
    this.isLoading.set(true);
    const queryParams = this.activatedRoute.snapshot.queryParams;
    let query = Object.assign(new GetFamilyHeadsQuery(), queryParams);

    this.familyService
      .exportFamily(query)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          const blob = new Blob([res.data], {
            type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
          });
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = 'family.xlsx';
          a.click();
          window.URL.revokeObjectURL(url);
        }),
        catchError((res) => {
          this.snackbar.error(this.translate.instant('messages.fileDownloadFailed'));
          return throwError(() => res);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  clearValue(controlName: string) {
    this.filterForm.get(controlName)?.reset();
  }

  protected readonly organizationType = OrganizationType;
  protected readonly VerificationStatus = VerificationStatus;
  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
