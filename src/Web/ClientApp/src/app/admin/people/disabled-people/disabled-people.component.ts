import { Component, inject, OnInit, signal, ViewChild } from '@angular/core';
import { ConfirmDialogComponent } from '../../../shared/confirm-dialog/confirm-dialog.component';
import { Messages } from '../../../core/constants/messages';
import { concatMap, debounceTime, filter, finalize, Subject, takeUntil } from 'rxjs';
import { MatDialog } from '@angular/material/dialog';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { UserService } from '../../user/user.service';
import { ActivatedRoute, Router } from '@angular/router';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatPaginator, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatButton, MatIconButton } from '@angular/material/button';
import { DatePipe, NgForOf } from '@angular/common';
import { map, tap } from 'rxjs/operators';
import { MatMenuModule } from '@angular/material/menu';
import { MatCheckbox } from '@angular/material/checkbox';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { AddressFormComponent } from '../../../shared/address-form/address-form.component';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatDrawer, MatDrawerContainer } from '@angular/material/sidenav';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { IdentityDocumentType, PersonResponse, VerificationStatus } from '../../../web-api-client';
import { VerificationStatusComponent } from '../../../shared/verification-status/verification-status.component';
import { AppConstants } from '../../../core/constants/app.constants';
import { TableSettingsService } from '../../../core/services/table-settings.service';

@Component({
  selector: 'app-disabled-people',
  standalone: true,
  imports: [
    MatTableModule,
    TranslateModule,
    MatPaginatorModule,
    MatIconModule,
    MatTooltipModule,
    MatIconButton,
    DatePipe,
    MatMenuModule,
    MatCheckbox,
    FormsModule,
    MatButton,
    NgForOf,
    AddressFormComponent,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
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
    VerificationStatusComponent,
  ],
  templateUrl: './disabled-people.component.html',
  styleUrl: './disabled-people.component.css',
})
export class DisabledPeopleComponent implements OnInit {
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #user = inject(UserService);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #tableSettings = inject(TableSettingsService);
  isLoading = false;
  dataSource = new MatTableDataSource<PersonResponse>([]);
  filterForm: FormGroup;
  filterDrawerOpened = signal<boolean>(false);

  statuses = Object.keys(VerificationStatus)
    .filter((key) => !isNaN(Number(key))) // Get numeric keys
    .map((key) => Number(key));

  private _onDestroy = new Subject<void>();

  @ViewChild(MatPaginator) paginator: MatPaginator;
  length = 50;
  pageSize = 10;
  pageIndex = 0;
  pageSizeOptions = AppConstants.ItemsPerPages;
  hidePageSize = false;
  showPageSizeOptions = true;
  showFirstLastButtons = true;
  disabled = false;
  pageEvent: PageEvent;

  columnDefinitions = [
    { def: 'fullname', visible: true },
    { def: 'socialCard', visible: true },
    { def: 'identityDocumentNumber', visible: true },
    { def: 'birthdate', visible: true },
    { def: 'registrationAddress', visible: true },
    { def: 'email', visible: true },
    { def: 'isPreverified', visible: true },
    { def: 'status', visible: true },
    { def: 'disableReason', visible: true },
    { def: 'actions', visible: true },
  ];

  getDisplayedColumns(): string[] {
    return this.columnDefinitions.filter((cd) => cd.visible).map((cd) => cd.def);
  }

  handlePageEvent(e: PageEvent) {
    this.isLoading = true;
    this.pageEvent = e;
    this.length = e.length;
    this.pageSize = e.pageSize;
    this.pageIndex = e.pageIndex;

    // Update query params
    this.#router.navigate([], {
      relativeTo: this.#activatedRoute,
      queryParams: {
        pageNumber: this.pageIndex + 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge', // merge with existing query params
    });
    this.isLoading = false;
  }

  ngOnInit() {
    this.columnDefinitions = this.#tableSettings.applyColumnVisibility(
      'admin-disabled-people',
      this.columnDefinitions,
    );
    this.buildFilterForm();
    this.subscribeToFilter();

    this.#activatedRoute.data
      .pipe(
        takeUntil(this._onDestroy),
        map((data: any) => data.paginatedList),
        tap((data) => {
          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<any>(data.items);
          } else {
            this.dataSource.data = data.items;
          }
          const queryParams = this.#activatedRoute.snapshot.queryParams;

          let formValue = Object.assign(queryParams, new PersonResponse());

          if (this.checkQueryParams(formValue)) {
            this.filterDrawerOpened.set(true);
          }
          if (this.checkFilterForm()) {
            const addressFields = ['republicId', 'provinceId', 'communityId', 'streetAndNumber'];

            // Extract address-related fields
            const address = {} as any;
            const rest = { ...queryParams };

            for (const key of addressFields) {
              if (key in queryParams) {
                address[key] = queryParams[key];
                delete rest[key];
              }
            }
            this.filterForm.patchValue(
              {
                ...rest,
                address: address,
              },
              { emitEvent: false },
            );
            //  this.filterForm.patchValue(formValue, {emitEvent: false});
          }

          this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
        }),
        finalize(() => (this.isLoading = false)),
      )
      .subscribe();
  }

  checkQueryParams(query: any) {
    return (
      !!query.firstName ||
      !!query.lastName ||
      !!query.middleName ||
      !!query.email ||
      !!query.phoneNumber ||
      !!query.socialCard ||
      !!query.identityDocumentType ||
      !!query.identityDocumentNumber ||
      !!query.birthdateStart ||
      !!query.birthdateEnd ||
      !!query.republicId ||
      !!query.provinceId ||
      !!query.communityId ||
      !!query.streetAndNumber ||
      !!query.status
    );
  }

  checkFilterForm(): boolean {
    return Object.keys(this.filterForm.controls).some((key) => {
      const control = this.filterForm.get(key);
      return control?.value !== null && control?.value !== '';
    });
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        debounceTime(500),
        takeUntil(this._onDestroy),
        tap((value) => {
          this.isLoading = true;
          const queryParams = {
            ...value,
            ...value.address,
            //  ...this.#activatedRoute.snapshot.queryParams
          };
          delete queryParams.address; // optional: remove nested object
          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
            queryParams: queryParams,
            queryParamsHandling: 'merge',
          });
          this.isLoading = false;
        }),
      )
      .subscribe();
  }

  buildFilterForm() {
    this.filterForm = new FormGroup({
      status: new FormControl(),
      firstName: new FormControl(),
      lastName: new FormControl(),
      middleName: new FormControl(),
      email: new FormControl(),
      phoneNumber: new FormControl(),
      socialCard: new FormControl(),
      identityDocumentType: new FormControl(),
      identityDocumentNumber: new FormControl(),
      birthdateStart: new FormControl(),
      birthdateEnd: new FormControl(),
      address: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl(),
      }),
    });
  }

  get address(): FormGroup {
    return this.filterForm.get('address') as FormGroup;
  }

  clearFilters() {
    this.filterForm.reset();
  }

  restorePerson(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.RESTORE_PERSON, {
      name: data.fullName,
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntil(this._onDestroy),
        filter((res) => !!res),
        concatMap((x) => this.#user.enable(data.userId)),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            queryParams: this.#activatedRoute.snapshot.queryParams,
          });
        }),
        finalize(() => (this.isLoading = false)),
      )
      .subscribe();
  }

  personDetails(id: string) {
    this.#router.navigate([id], { relativeTo: this.#activatedRoute });
  }

  saveColumnVisibility() {
    this.#tableSettings.saveColumnVisibility('admin-disabled-people', this.columnDefinitions);
  }

  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly VerificationStatus = VerificationStatus;
}
