import { Component, DestroyRef, inject, OnInit, signal, ViewChild } from '@angular/core';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDividerModule } from '@angular/material/divider';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatPaginator, MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { DatePipe, formatDate, NgClass, NgForOf, NgIf, NgTemplateOutlet } from '@angular/common';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { concatMap, debounceTime, delay, filter, finalize, of, Subject, takeUntil, throwError } from 'rxjs';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';
import {
  DisableUserCommand,
  IdentityDocumentType,
  InformationType,
  Language,
  PersonResponse,
  UsersClient,
  VerificationStatus,
} from '../../web-api-client';
import { TableSettingsService } from '../../core/services/table-settings.service';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { Role } from '../../core/enums/role.enum';
import { MatTooltipModule } from '@angular/material/tooltip';
import { catchError, distinctUntilChanged, map, switchMap, tap } from 'rxjs/operators';
import { AddressFormComponent } from '../../shared/address-form/address-form.component';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatStartDate,
  MatEndDate,
} from '@angular/material/datepicker';
import { TranslateDataComponent } from './translate-data/translate-data.component';
import { Messages } from '../../core/constants/messages';
import { UserService } from '../user/user.service';
import { DisableUserDialogComponent } from '../user/disable-user-dialog/disable-user-dialog.component';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { getActionType } from '../lost-properties/change-status/getActionType';
import { HasPermissionDirective } from '../../core/directives/permissions/has-permission.directive';
import { ChangeStatusComponent } from '../lost-properties/change-status/change-status.component';
import { VerificationStatusComponent } from '../../shared/verification-status/verification-status.component';
import { CustomersResponse } from '../../resolvers/people/people.resolver';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { PeopleService } from './people.service';
import { SnackbarService } from '../../core/services/snackbar.service';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { AppConstants } from '../../core/constants/app.constants';
import { AddPersonalNotificationComponent } from './personal-notifications/add-personal-notification/add-personal-notification.component';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
import { FilterUtils } from '../../core/utils/filter-utils';

export interface StatusTab {
  tab: number;
  status: VerificationStatus;
  icon: string;
}

@Component({
  selector: 'app-people',
  standalone: true,
  imports: [
    FormsModule,
    MatButtonModule,
    MatTableModule,
    MatSidenavModule,
    MatFormFieldModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatIconModule,
    MatSelectModule,
    MatMenuModule,
    MatDividerModule,
    MatTabsModule,
    MatTooltipModule,
    MatPaginatorModule,
    MatCheckboxModule,
    NgTemplateOutlet,
    MatInputModule,
    DatePipe,
    AddressFormComponent,
    NgxIntlTelInputModule,
    MatDatepickerToggle,
    RouterLink,
    HasPermissionDirective,
    NgIf,
    NgClass,
    VerificationStatusComponent,
    NgForOf,
    LoaderComponent,
    EmptyViewComponent,
    MatDateRangeInput,
    MatDateRangePicker,
    MatStartDate,
    MatEndDate,
    PageLoaderComponent,
    NgTemplateOutlet,
  ],
  templateUrl: './people.component.html',
  styleUrl: './people.component.css',
  providers: [DatePipe],
})
export class PeopleComponent implements OnInit {
  constructor(private _languageService: LanguageSupportService) {}
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  showFiller = false;
  #dialog = inject(MatDialog);
  #translate = inject(TranslateService);
  #user = inject(UserService);
  #usersController = inject(UsersClient);
  #peopleService = inject(PeopleService);
  #snackbar = inject(SnackbarService);
  #tableSettings = inject(TableSettingsService);
  filterForm: FormGroup;
  private dialog = inject(MatDialog);
  private destroyRef = inject(DestroyRef);
  isLoading = signal<boolean>(false);
  activeFiltersCount = signal<number>(0);
  #userData = this.#user.user;
  #onDestroy = new Subject<void>();

  get userHasPermission() {
    return (
      this.#userData?.roles.includes('Admin') ||
      this.#userData?.roles.includes('SuperAdmin') ||
      this.#userData?.roles.includes('Coordinator') ||
      this.#userData?.roles.includes('Operator')
    );
  }

  columnDefinitions = [
    { def: 'fullname', visible: true },
    { def: 'socialCard', visible: true },
    { def: 'identityDocumentNumber', visible: true },
    { def: 'birthdate', visible: true },
    { def: 'registrationAddress', visible: true },
    { def: 'phoneNumber', visible: true },
    { def: 'email', visible: true },
    { def: 'isPreverified', visible: true },
    { def: 'hasAccount', visible: true },
    { def: 'status', visible: false },
    { def: 'actions', visible: true },
  ];

  getDisplayedColumns(): string[] {
    return this.columnDefinitions.filter((cd) => cd.visible).map((cd) => cd.def);
  }

  dataSource = new MatTableDataSource<PersonResponse>([]);
  selectedIndex = signal<number>(0);
  filterDrawerOpened = signal<boolean>(false);
  languages = Object.keys(Language).filter((key) => !isNaN(Number(key)));
  identityDocumentTypes = Object.keys(IdentityDocumentType).filter((key) => !isNaN(Number(key)));

  roles = Object.values(Role);
  statusTabs: StatusTab[] = [
    { tab: 0, status: null, icon: 'all_inbox' },
    { tab: 1, status: VerificationStatus.None, icon: 'hourglass_empty' },
    { tab: 2, status: VerificationStatus.Pending, icon: 'inbox' },
    { tab: 3, status: VerificationStatus.InProgress, icon: 'autorenew' },
    { tab: 4, status: VerificationStatus.UnderReview, icon: 'rule' },
    { tab: 5, status: VerificationStatus.Approved, icon: 'task_alt' },
    { tab: 6, status: VerificationStatus.Rejected, icon: 'highlight_off' },
  ];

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

  onTabChange(event: any) {
    const status = this.statusTabs.find((x) => x.tab === event).status;

    this.#router.navigate(['admin/people'], {
      queryParams: { status },
      queryParamsHandling: 'merge',
    });
  }

  ngOnInit() {
    this.isLoading.set(true);
    this.columnDefinitions = this.#tableSettings.applyColumnVisibility(
      'admin-people',
      this.columnDefinitions,
    );
    this.buildFilterForm();
    this.handleShowBaseOnlyLogic();
    this.subscribeToFilter();

    this.#activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList),
        tap((data) => {
          const queryParams = this.#activatedRoute.snapshot.queryParams;
          this.patchQueryParams(queryParams);

          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<any>(data.items);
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
      !!query.isUser ||
      !!query.birthdateStart ||
      !!query.birthdateEnd ||
      !!query.republicId ||
      !!query.provinceId ||
      !!query.communityId ||
      !!query.streetAndNumber ||
      !!query.language ||
      !!query.showBaseOnly
    );
  }

  subscribeToFilter() {
    this.filterForm.valueChanges
      .pipe(
        debounceTime(500),
        takeUntilDestroyed(this.destroyRef),
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        tap((_) => {
          const value = this.filterForm.getRawValue();
          const queryParams = {
            ...value,
            ...value.address,
            pageNumber: 1,
          };

          if (queryParams.birthdateStart instanceof Date) {
            queryParams.birthdateStart = formatDate(
              queryParams.birthdateStart,
              'yyyy-MM-dd HH:mm',
              this._languageService.localeMappingValue || 'hy-AM',
            );
          }

          if (queryParams.birthdateEnd instanceof Date) {
            queryParams.birthdateEnd = formatDate(
              queryParams.birthdateEnd,
              'yyyy-MM-dd HH:mm',
              this._languageService.localeMappingValue || 'hy-AM',
            );
          }

          const currentParams = this.#activatedRoute.snapshot.queryParams;

          if (queryParams.showBaseOnly === false || queryParams.showBaseOnly === undefined) {
            queryParams.showBaseOnly = null;
          }

          if (queryParams.isUser === null || queryParams.isUser === undefined) {
            queryParams.isUser = null;
          }

          const isSame = Object.keys(queryParams).every((key) => {
            if (key === 'address') return true;
            return String(queryParams[key] || '') === String(currentParams[key] || '');
          });

          if (isSame) return;
          delete queryParams.address;

          this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
            queryParams: queryParams,
            queryParamsHandling: 'merge',
          });
        }),
      )
      .subscribe();
  }

  viewDetails(id: string) {
    this.#router.navigate([id], { relativeTo: this.#activatedRoute });
  }

  viewLostProperty(personId: string) {
    this.#router.navigate([`${personId}/lost-properties`], {
      relativeTo: this.#activatedRoute,
    });
  }

  startConversation(conversationId: string, userId: string, personId: string) {
    const isNewChat = !conversationId;
    this.#router.navigate([`../chat-support/${conversationId}`], {
      relativeTo: this.#activatedRoute,
      queryParams: { userId: userId, personId: personId, isNewChat: isNewChat },
    });
  }

  translateData(personId: string) {
    const dialogRef = this.#dialog.open(TranslateDataComponent, {
      data: {
        personId: personId,
      },
      minWidth: '80vw',
    });
    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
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

  buildFilterForm() {
    this.filterForm = new FormGroup({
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
      language: new FormControl(),
      isUser: new FormControl(),
      showBaseOnly: new FormControl(),
      address: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
        streetAndNumber: new FormControl(),
      }),
    });
  }

  handleShowBaseOnlyLogic() {
    this.filterForm
      .get('language')
      .valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((language) => {
        const showBaseOnly = this.filterForm.get('showBaseOnly');
        if (language) {
          showBaseOnly.enable();
        } else {
          showBaseOnly.patchValue(false, { emitEvent: false });
          showBaseOnly.disable();
        }
      });

    // Initial state
    if (!this.filterForm.get('language').value) {
      this.filterForm.get('showBaseOnly').disable();
    }
  }

  get address(): FormGroup {
    return this.filterForm.get('address') as FormGroup;
  }

  clearFilters() {
    this.filterForm.reset();
  }

  clearValue(controlName: string) {
    this.filterForm.get(controlName)?.reset();
  }

  export() {
    this.isLoading.set(true);
    const queryParams = this.#activatedRoute.snapshot.queryParams;
    let query = Object.assign(new CustomersResponse(), queryParams);

    this.#peopleService
      .exportPeople(query)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          const blob = new Blob([res.data], {
            type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
          });
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = 'people.xlsx';
          a.click();
          window.URL.revokeObjectURL(url);
        }),
        catchError((res) => {
          this.#snackbar.error(this.#translate.instant('messages.fileDownloadFailed'));
          return throwError(() => res);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  disablePerson(data: any) {
    const dialogRef = this.#dialog.open(DisableUserDialogComponent, {});
    dialogRef.componentInstance.message = this.#translate.instant(Messages.DISABLE_PERSON, {
      name: data.fullName,
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        filter((res) => !!res),
        concatMap((x) => {
          const command = new DisableUserCommand({
            userId: data.userId,
            reason: x.reason,
          });
          return this.#user.disable(command);
        }),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            queryParams: { pageNumber: 1 },
            queryParamsHandling: 'merge',
          });
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  openStatusHistory(personId: string) {
    this.#router.navigate([personId, 'status-history'], {
      relativeTo: this.#activatedRoute,
    });
  }

  moveAhead(person: PersonResponse) {
    this.changeStatus(person, 'ahead');
  }

  moveBack(person: PersonResponse) {
    this.changeStatus(person, 'back');
  }

  reject(person: PersonResponse) {
    this.changeStatus(person, 'reject');
  }

  changeStatus(person: PersonResponse, direction: 'ahead' | 'back' | 'reject') {
    const dialogRef = this.dialog.open(ChangeStatusComponent, {
      data: {
        entityId: person.personId,
        informationType: InformationType.Person,
        direction: direction,
        title: 'changeStatus.' + direction + '.person',
        currentStatus: person.status,
        titleValue: person.fullName,
      },
      width: '30%',
    });

    dialogRef
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        filter((res) => !!res),
        concatMap((_) => {
          this.#router.navigated = false;
          return this.#router.navigate([], {
            relativeTo: this.#activatedRoute,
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

  patchQueryParams(queryParams) {
    let selectedTab = !!queryParams.status
      ? this.statusTabs.find((x) => x.status == queryParams.status).tab
      : 0;
    this.selectedIndex.set(selectedTab);
    this.activeFiltersCount.set(FilterUtils.getActiveFiltersCount(queryParams));
    this.columnDefinitions.find((c) => c.def == 'status').visible = this.selectedIndex() == 0;
    this.columnDefinitions.find((c) => c.def == 'identityDocumentNumber').visible =
      this.selectedIndex() != 1;
    this.columnDefinitions.find((c) => c.def == 'registrationAddress').visible =
      this.selectedIndex() != 1;

    // Re-apply saved settings to respect user preference over programmatic defaults
    this.columnDefinitions = this.#tableSettings.applyColumnVisibility(
      'admin-people',
      this.columnDefinitions,
    );

    if (!!this.checkQueryParams(queryParams)) {
      const { republicId, provinceId, communityId, streetAndNumber, ...rest } = queryParams;

      const patchValue: any = {
        ...rest,
        address: { republicId, provinceId, communityId, streetAndNumber },
      };

      if (rest.birthdateStart) {
        patchValue.birthdateStart = new Date(rest.birthdateStart);
      }
      if (rest.birthdateEnd) {
        patchValue.birthdateEnd = new Date(rest.birthdateEnd);
      }

      this.filterForm.patchValue(patchValue, { emitEvent: false });

      this.filterForm
        .get('showBaseOnly')
        .patchValue(queryParams.showBaseOnly ? queryParams.showBaseOnly == 'true' : false, {
          emitEvent: false,
        });

      if (rest.language) {
        this.filterForm.get('showBaseOnly').enable();
      } else {
        this.filterForm.get('showBaseOnly').patchValue(false, { emitEvent: false });
        this.filterForm.get('showBaseOnly').disable();
      }

      this.filterForm
        .get('isUser')
        .patchValue(queryParams.isUser ? queryParams.isUser == 'true' : null, {
          emitEvent: false,
        });
      this.filterDrawerOpened.set(true);
    }

    this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
  }

  openAddNotifDialog(userId: string, fullName: string) {
    this.#dialog
      .open(AddPersonalNotificationComponent, {
        disableClose: true,
        data: { userId, fullName: fullName },
        minWidth: '500px',
        height: 'auto',
      })
      .afterClosed()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        filter(Boolean),
        tap(() => {
          this.isLoading.set(true);
          this.#router.navigated = false;
          this.#router
            .navigate([], {
              queryParams: this.#activatedRoute.snapshot.queryParams,
            })
            .then(() => {
              this.isLoading.set(false);
            });
        }),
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
        takeUntil(this.#onDestroy),
        filter(Boolean),
        switchMap(() => this.#usersController.users_ResetVerificationAttempts(userId)),
        tap(() => {
          this.#snackbar.success(this.#translate.instant('messages.actionSucceeded'));
        }),
      )
      .subscribe();
  }

  private _onDestroy = new Subject<void>();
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
    this.#tableSettings.saveColumnVisibility('admin-people', this.columnDefinitions);
  }

  protected readonly VerificationStatus = VerificationStatus;
  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly getActionType = getActionType;
  protected readonly InformationType = InformationType;
  protected readonly Language = Language;
}
