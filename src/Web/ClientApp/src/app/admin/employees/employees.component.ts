import { Component, inject, OnInit, signal, ViewChild, ViewEncapsulation } from '@angular/core';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatButtonModule } from '@angular/material/button';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatIconModule } from '@angular/material/icon';
import { MatDivider } from '@angular/material/divider';
import { MatTabsModule } from '@angular/material/tabs';
import { NgClass, NgForOf, NgTemplateOutlet } from '@angular/common';
import { MatTooltip } from '@angular/material/tooltip';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption } from '@angular/material/autocomplete';
import { MatSelect } from '@angular/material/select';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { EmployeePasswordChangeComponent } from './employee-password-change/employee-password-change.component';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
import { Messages } from '../../core/constants/messages';
import { concatMap, debounceTime, filter, finalize, Subject, takeUntil } from 'rxjs';
import { map, switchMap, tap } from 'rxjs/operators';
import { EmployeesResponse } from '../../resolvers/employees/employees.resolver';
import { MatMenuModule } from '@angular/material/menu';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { Role } from '../../core/enums/role.enum';
import { UserService } from '../user/user.service';
import { DisableUserDialogComponent } from '../user/disable-user-dialog/disable-user-dialog.component';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../core/constants/app.constants';
import { DisableUserCommand, EmployeeResponse, UsersClient } from '../../web-api-client';
import { SnackbarService } from '../../core/services/snackbar.service';
import { FilterUtils } from '../../core/utils/filter-utils';
import { TableSettingsService } from '../../core/services/table-settings.service';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import { delay, of } from 'rxjs';

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [
    MatTableModule,
    MatSidenavModule,
    MatButtonModule,
    TranslatePipe,
    MatIconModule,
    MatDivider,
    MatTabsModule,
    NgTemplateOutlet,
    MatTooltip,
    FormsModule,
    MatFormField,
    MatInput,
    MatLabel,
    ReactiveFormsModule,
    MatOption,
    MatSelect,
    MatPaginator,
    MatMenuModule,
    MatCheckboxModule,
    NgForOf,
    NgxIntlTelInputModule,
    EmptyViewComponent,
    NgClass,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './employees.component.html',
  styleUrl: './employees.component.css',
  encapsulation: ViewEncapsulation.None,
})
export class EmployeesComponent implements OnInit {
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  showFiller = false;
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #user = inject(UserService);
  #snackbar = inject(SnackbarService);
  #usersController = inject(UsersClient);
  #tableSettings = inject(TableSettingsService);
  filterForm: FormGroup;

  private _onDestroy = new Subject<void>();
  isLoading = signal<boolean>(false);
  columnDefinitions = this.#activatedRoute.snapshot.data['isDisabled']
    ? [
      { def: 'fullname', visible: true },
      { def: 'phoneNumber', visible: true },
      { def: 'email', visible: true },
      { def: 'role', visible: true },
      { def: 'disableReason', visible: true },
      { def: 'actions', visible: true },
    ]
    : [
      { def: 'fullname', visible: true },
      { def: 'phoneNumber', visible: true },
      { def: 'email', visible: true },
      { def: 'role', visible: true },
      { def: 'actions', visible: true },
    ];

  getDisplayedColumns(): string[] {
    return this.columnDefinitions.filter((cd) => cd.visible).map((cd) => cd.def);
  }

  dataSource = new MatTableDataSource<EmployeesResponse>([]);
  selectedIndex = signal<number>(0);
  filterDrawerOpened = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);

  roles = Object.values(Role);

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

  handlePageEvent(e: PageEvent) {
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
  }

  onTabChange(index: number) {
    const route = index === 1 ? 'inactive' : 'active';

    this.#router.navigate(['admin/employees', route], {
      queryParamsHandling: 'merge',
    });
  }

  ngOnInit() {
    this.isLoading.set(true);
    const isDisabled = this.#activatedRoute.snapshot.data['isDisabled'];
    this.selectedIndex.set(isDisabled ? 1 : 0);

    const tableKey = isDisabled ? 'admin-employees-inactive' : 'admin-employees-active';
    this.columnDefinitions = this.#tableSettings.applyColumnVisibility(
      tableKey,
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

          let formValue = Object.assign(queryParams, new EmployeeResponse());

          if (this.checkQueryParams(formValue)) {
            this.filterDrawerOpened.set(true);
          }

          if (!this.checkFilterForm()) {
            this.filterForm.patchValue(formValue, { emitEvent: false });
          }

          this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
          this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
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
      firstName: new FormControl(),
      lastName: new FormControl(),
      middleName: new FormControl(),
      email: new FormControl(),
      phoneNumber: new FormControl(),
      roles: new FormControl(),
    });
  }

  checkQueryParams(query: any) {
    return (
      !!query.firstName ||
      !!query.lastName ||
      !!query.middleName ||
      !!query.email ||
      !!query.phoneNumber ||
      !!query.roles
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
          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
            queryParams: value,
          });
        }),
      )
      .subscribe();
  }

  clearFilters() {
    this.filterForm.reset();
  }

  addEmployee() {
    this.#router.navigate(['../register'], { relativeTo: this.#activatedRoute });
  }

  updateEmployee(id: string) {
    this.#router.navigate([id, 'update'], { relativeTo: this.#activatedRoute });
  }

  openChangePasswordDialog(employee: any): void {
    const dialogRef = this.#dialog.open(EmployeePasswordChangeComponent, {
      data: {
        userId: employee.id,
        name: employee.fullName,
      },
    });
    dialogRef
      .afterClosed()
      .pipe(
        takeUntil(this._onDestroy),
        filter((res) => !!res),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            queryParams: this.#activatedRoute.snapshot.queryParams,
          });
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  disableEmployee(data: any) {
    const dialogRef = this.#dialog.open(DisableUserDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.DISABLE_EMPLOYEE, {
      name: data.fullName,
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntil(this._onDestroy),
        filter((res) => !!res),
        concatMap((x) => {
          const command = new DisableUserCommand({
            userId: data.id,
            reason: x.reason,
          });
          return this.#user.disable(command);
        }),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            queryParams: this.#activatedRoute.snapshot.queryParams,
          });
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  restoreEmployee(data: any) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.RESTORE_EMPLOYEE, {
      name: data.fullName,
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntil(this._onDestroy),
        filter((res) => !!res),
        concatMap((x) => this.#user.enable(data.id)),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            queryParams: this.#activatedRoute.snapshot.queryParams,
          });
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  resetVerificationAttempts(userId: string) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent);

    dialogRef.componentInstance.message = this.#translate.instant(
      Messages.REST_VERIFICATION_ATTEMPTS,
    );

    dialogRef
      .afterClosed()
      .pipe(
        takeUntil(this._onDestroy),
        filter(Boolean),
        switchMap(() => this.#usersController.users_ResetVerificationAttempts(userId)),
        tap(() => {
          this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
        }),
      )
      .subscribe();
  }

  restorePerson(userId: any, fullName: string) {
    const dialogRef = this.#dialog.open(ConfirmDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.RESTORE_PERSON, {
      name: fullName,
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntil(this._onDestroy),
        filter((res) => !!res),
        concatMap((x) => this.#user.enable(userId)),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            queryParams: this.#activatedRoute.snapshot.queryParams,
          });
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  saveColumnVisibility() {
    const isDisabled = this.#activatedRoute.snapshot.data['isDisabled'];
    const tableKey = isDisabled ? 'admin-employees-inactive' : 'admin-employees-active';
    this.#tableSettings.saveColumnVisibility(tableKey, this.columnDefinitions);
  }

  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
