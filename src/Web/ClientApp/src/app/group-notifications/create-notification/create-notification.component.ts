import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
  ChangeDetectorRef,
} from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import {
  MatStep,
  MatStepLabel,
  MatStepper,
  MatStepperNext,
  MatStepperPrevious,
} from '@angular/material/stepper';
import { MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatDatepickerModule } from '@angular/material/datepicker';

import { MatSelectModule } from '@angular/material/select';
import { DatePipe, formatDate, NgForOf, NgIf, Location } from '@angular/common';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatButton, MatIconButton } from '@angular/material/button';
import { Editor, NgxEditorModule } from 'ngx-editor';
import { GetReceiversQuery, GroupNotificationsService } from '../group-notifications.service';
import { delay, filter, finalize } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, tap } from 'rxjs/operators';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
import { Messages } from '../../core/constants/messages';
import {
  CreateNotificationByFilterCommand,
  Gender,
  GetPeopleForNotificationQuery,
  NotificationSendingType,
  PaginatedListOfPersonForNotificationResponse,
  PersonForNotificationResponse,
  RepublicFilter,
  VerificationStatus,
} from '../../web-api-client';
import {
  AddressFormComponent,
  AddressName,
} from '../../shared/address-form/address-form.component';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { MatCheckbox } from '@angular/material/checkbox';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { VerificationStatusComponent } from '../../shared/verification-status/verification-status.component';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';
import { AppConstants } from '../../core/constants/app.constants';
import { EmptyViewComponent } from '../../shared/empty-view/empty-view.component';
import { PageLoaderComponent } from '../../shared/page-loader/page-loader.component';

export class Addresses {
  residential: AddressName;
  birthPlace: AddressName;
  registration: AddressName;
}

@Component({
  selector: 'app-create-notification',
  standalone: true,
  imports: [
    MatStepper,
    MatStep,
    MatStepLabel,
    MatInput,
    MatLabel,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatFormFieldModule,
    MatDatepickerModule,
    MatSelectModule,
    DatePipe,
    MatTableModule,
    MatIcon,
    MatButton,
    NgxEditorModule,
    AddressFormComponent,
    MatPaginator,
    MatCheckbox,
    NgIf,
    MatStepperNext,
    MatStepperPrevious,
    NgForOf,
    VerificationStatusComponent,
    MatIconButton,
    EmptyViewComponent,
    PageLoaderComponent,
  ],
  templateUrl: './create-notification.component.html',
  styleUrl: './create-notification.component.css',
  providers: [DatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CreateNotificationComponent implements OnInit, OnDestroy {
  private groupNotificationsService = inject(GroupNotificationsService);
  private languageService = inject(LanguageSupportService);
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private translate = inject(TranslateService);
  private datePipe = inject(DatePipe);
  private whiteSpace = inject(WhiteSpaceValidatorService);
  private location = inject(Location);
  private cdr = inject(ChangeDetectorRef);
  private dialog = inject(MatDialog);
  public secondForm: FormGroup;
  protected firstForm: FormGroup;
  dataSource = new MatTableDataSource<PersonForNotificationResponse>([]);
  filterDrawerOpened = signal<boolean>(false);
  displayedColumns = [
    'fullname',
    'ssn',
    'birthdate',
    'registrationAddress',
    'phone',
    'email',
    'isPreverified',
  ];
  editor: Editor;
  progressStatusEnum = VerificationStatus;
  @ViewChild(MatPaginator) paginator: MatPaginator;
  @ViewChild('stepper') stepper: MatStepper;
  isLoading = false;
  length = 100; // total number of items
  pageSize = AppConstants.DefaultPageSize; // items per page
  pageIndex = 0;
  receiversQueryParams = signal<GetPeopleForNotificationQuery>(null);
  receiversCount = signal<number>(0);
  addresses = new Addresses();
  submittedFormValues: any = null;
  protected visibleFiltersList: string[] = [];
  private lastQueryParams: any = null;

  constructor() {
    this.translate.onLangChange.pipe(takeUntilDestroyed()).subscribe(() => {
      this.router.navigate([], {
        relativeTo: this.activatedRoute,
        queryParams: {
          ...this.getFilterQueryParams(),
          step:
            this.stepper?.selectedIndex !== undefined ? this.stepper.selectedIndex + 1 : undefined,
        },
        queryParamsHandling: 'merge',
        onSameUrlNavigation: 'reload',
      });
    });
  }

  ngOnInit() {
    this.buildFirstForm();
    this.buildSecondForm();
    this.isLoading = true;
    this.activatedRoute.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        map((data: any) => data.paginatedList as PaginatedListOfPersonForNotificationResponse),
        tap((data) => {
          if (!this.dataSource) {
            this.dataSource = new MatTableDataSource<PersonForNotificationResponse>(data.items);
          } else {
            this.dataSource.data = data.items;
          }

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(queryParams);
          this.receiversCount.set(data.totalCount);

          this.pageSize = queryParams['pageSize'] || AppConstants.DefaultPageSize;
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;

          if (queryParams['step'] === '2' && data.totalCount > 0) {
            setTimeout(() => {
              this.buildVisibleFilters();
              if (this.stepper && this.stepper.selectedIndex !== 1) {
                this.stepper.selectedIndex = 1;
              }
            });
          } else {
            setTimeout(() => {
              if (this.stepper && this.stepper.selectedIndex !== 0) {
                this.stepper.selectedIndex = 0;
              }
            });
          }
        }),
        delay(1000),
        tap(() => {
          this.isLoading = false;
          this.cdr.detectChanges();
        }),
      )
      .subscribe();
  }

  buildFirstForm() {
    this.firstForm = new FormGroup({
      birthDateRange: new FormGroup({
        start: new FormControl(),
        end: new FormControl(),
      }),
      gender: new FormControl(),
      status: new FormControl(),
      registrationAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
      }),
      residentialAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
      }),
      birthAddress: new FormGroup({
        republicId: new FormControl(),
        provinceId: new FormControl(),
        communityId: new FormControl(),
      }),
    });
  }

  buildVisibleFilters(): void {
    console.log('continue');
    this.submittedFormValues = this.firstForm.value;

    if (!this.submittedFormValues) {
      this.visibleFiltersList = [];
      return;
    }

    const filters: string[] = [];
    const form = this.submittedFormValues;

    if (form.registrationAddress?.republicId) {
      const text = this.#buildAddressText(this.addresses.registration, form.registrationAddress);
      if (text) {
        filters.push(`${this.translate.instant('person.registrationAddress')}: ${text}`);
      }
    }

    if (form.residentialAddress?.republicId) {
      const text = this.#buildAddressText(this.addresses.residential, form.residentialAddress);
      if (text) {
        filters.push(`${this.translate.instant('person.residentialAddress')}: ${text}`);
      }
    }

    if (form.birthAddress?.republicId) {
      const text = this.#buildAddressText(this.addresses.birthPlace, form.birthAddress);
      if (text) {
        filters.push(`${this.translate.instant('person.birthplace')}: ${text}`);
      }
    }

    if (form.gender != null) {
      filters.push(
        `${this.translate.instant('person.gender')}: ${this.translate.instant(
          form.gender == 1 ? 'person.male' : 'person.female',
        )}`,
      );
    }

    if (form.status != null) {
      const statusKey = 'people.stages.' + VerificationStatus[Number.parseInt(form.status)];
      filters.push(
        `${this.translate.instant('person.status')}: ${this.translate.instant(statusKey)}`,
      );
    }

    if (form.birthDateRange?.start || form.birthDateRange?.end) {
      const birthStart = this.receiversQueryParams().birthdateStart;
      const birthEnd = this.receiversQueryParams().birthdateEnd;

      const startStr = birthStart ? this.datePipe.transform(birthStart, 'dd/MM-yyyy') : '';

      const endStr = birthEnd ? this.datePipe.transform(birthEnd, 'dd/MM-yyyy') : '';

      filters.push(
        `${this.translate.instant(
          endStr ? 'notifications.birthRange' : 'notifications.birthStart',
        )} ${startStr}${endStr ? ' - ' + endStr : ''}`,
      );
    }

    this.visibleFiltersList = filters;
    console.log(this.visibleFiltersList);
  }

  #buildAddressText(address: any, submittedFormAddress: any): string {
    if (!address) return '';

    return [
      submittedFormAddress.republicId ? address.republic : '',
      submittedFormAddress.provinceId ? address.province : '',
      submittedFormAddress.communityId ? address.community : '',
    ]
      .filter((x) => !!x)
      .join(', ');
  }

  get residentialAddress() {
    return this.firstForm.get('residentialAddress') as FormGroup;
  }

  get birthAddress() {
    return this.firstForm.get('birthAddress') as FormGroup;
  }

  get registrationAddress() {
    return this.firstForm.get('registrationAddress') as FormGroup;
  }

  get birthDateRange() {
    return this.firstForm.get('birthDateRange') as FormGroup;
  }

  buildSecondForm() {
    this.editor = new Editor();
    this.secondForm = new FormGroup({
      title: new FormControl('', [Validators.required, this.whiteSpace.noWhitespaceValidator]),
      body: new FormControl('', [
        Validators.required,
        this.whiteSpace.requiredValidatorForEditor,
        this.whiteSpace.noWhitespaceValidatorForEditor,
      ]),
      sendingTypes: new FormGroup({
        email: new FormControl(false),
        sms: new FormControl(false),
      }),
    });
  }

  submit() {
    this.secondForm.markAllAsTouched();

    if (this.secondForm.invalid) {
      return;
    }

    const dialogRef = this.dialog.open(ConfirmDialogComponent);
    dialogRef.componentInstance.message = this.translate.instant(Messages.CONFIRM_SUBMIT);

    dialogRef
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) {
          this.isLoading = true;
          this.cdr.detectChanges();

          let command = new CreateNotificationByFilterCommand();
          command.sendingTypes = [];
          command.query = new GetPeopleForNotificationQuery();
          command.title = this.secondForm.get('title').value;
          command.body = this.secondForm.get('body').value;
          if (!!this.secondForm.get('sendingTypes.email').value)
            command.sendingTypes.push(NotificationSendingType.Email);
          if (!!this.secondForm.get('sendingTypes.sms').value)
            command.sendingTypes.push(NotificationSendingType.Sms);
          command.query = new GetPeopleForNotificationQuery(this.receiversQueryParams());
          command.query.language = this.languageService.currentLanguageEnum;

          this.groupNotificationsService
            .createNotification(command)
            .pipe(delay(1000), takeUntilDestroyed(this.destroyRef))
            .subscribe({
              next: () => {
                this.router
                  .navigate(['admin/group-notifications'])
                  .then((navigated) => {
                    if (!navigated) {
                      this.isLoading = false;
                      this.cdr.detectChanges();
                    }
                  })
                  .catch(() => {
                    this.isLoading = false;
                    this.cdr.detectChanges();
                  });
              },
              error: () => {
                setTimeout(() => {
                  try {
                    this.isLoading = false;
                    this.cdr.detectChanges();
                  } catch (e) {}
                }, 1000);
              },
            });
        }
      });
  }

  findReceivers() {
    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: this.getFilterQueryParams(),
    });
  }

  getFilterQueryParams(): GetReceiversQuery {
    let query: GetReceiversQuery = new GetReceiversQuery();
    query.gender = this.firstForm.get('gender')?.value;
    query.status = this.firstForm.get('status')?.value;

    if (!!this.birthDateRange.get('start')?.value) {
      query.birthdateStart = formatDate(
        this.birthDateRange.get('start')?.value,
        'yyyy-MM-dd HH:mm',
        'hy-AM',
      );
    }

    if (!!this.birthDateRange.get('end')?.value) {
      query.birthdateEnd = formatDate(
        this.birthDateRange.get('end')?.value,
        'yyyy-MM-dd HH:mm',
        'hy-AM',
      );
    }

    query.registrationAddressRepublicId = this.registrationAddress.get('republicId')?.value;
    query.registrationAddressProvinceId = this.registrationAddress.get('provinceId')?.value;
    query.registrationAddressCommunityId = this.registrationAddress.get('communityId')?.value;
    query.residentialAddressRepublicId = this.residentialAddress.get('republicId')?.value;
    query.residentialAddressProvinceId = this.residentialAddress.get('provinceId')?.value;
    query.residentialAddressCommunityId = this.residentialAddress.get('communityId')?.value;
    query.birthplaceRepublicId = this.birthAddress.get('republicId')?.value;
    query.birthplaceProvinceId = this.birthAddress.get('provinceId')?.value;
    query.birthplaceCommunityId = this.birthAddress.get('communityId')?.value;

    return query;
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

  onStepChange(event: any) {
    const urlTree = this.router.createUrlTree([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        step: event.selectedIndex + 1,
      },
      queryParamsHandling: 'merge',
    });
    this.location.replaceState(this.router.serializeUrl(urlTree));
  }

  residentialAddressChanges(address: AddressName) {
    this.addresses.residential = address;
    if (this.stepper?.selectedIndex === 1) {
      this.buildVisibleFilters();
      this.cdr.detectChanges();
    }
  }

  birthAddressChanges(address: AddressName) {
    this.addresses.birthPlace = address;
    if (this.stepper?.selectedIndex === 1) {
      this.buildVisibleFilters();
      this.cdr.detectChanges();
    }
  }

  registrationAddressChanges(address: AddressName) {
    this.addresses.registration = address;
    if (this.stepper?.selectedIndex === 1) {
      this.buildVisibleFilters();
      this.cdr.detectChanges();
    }
  }

  ngOnDestroy(): void {
    this.editor.destroy();
  }

  patchQueryParams(queryParams) {
    if (this.areQueryParamsEqual(this.lastQueryParams, queryParams)) {
      return;
    }
    this.lastQueryParams = { ...queryParams };

    // 1. Initialize query with base values
    const query = Object.assign(new GetReceiversQuery(), queryParams);

    // 2. Handle Enums (kept as per your requirement)
    if (query.gender != null) {
      query.gender = Gender[Gender[query.gender]];
    }
    if (query.status != null) {
      query.status = VerificationStatus[VerificationStatus[query.status]];
    }

    // 3. CORRECT ADDRESS ASSIGNMENT
    // Map the flat IDs from queryParams into the object structure the form expects
    const addressMapping = {
      registrationAddress: {
        republicId: queryParams.registrationAddressRepublicId,
        provinceId: queryParams.registrationAddressProvinceId,
        communityId: queryParams.registrationAddressCommunityId,
      },
      residentialAddress: {
        republicId: queryParams.residentialAddressRepublicId,
        provinceId: queryParams.residentialAddressProvinceId,
        communityId: queryParams.residentialAddressCommunityId,
      },
      birthAddress: {
        // Note: matching your form control name 'birthAddress'
        republicId: queryParams.birthplaceRepublicId,
        provinceId: queryParams.birthplaceProvinceId,
        communityId: queryParams.birthplaceCommunityId,
      },
    };

    // 4. Update the Signal/State
    this.receiversQueryParams.set(query);

    // 5. Patch the Form
    // First patch the root values (status, gender, etc.)
    this.firstForm.patchValue(query, { emitEvent: false });

    // Then patch the nested address objects specifically
    this.firstForm.patchValue(
      {
        registrationAddress: addressMapping.registrationAddress,
        residentialAddress: addressMapping.residentialAddress,
        birthAddress: addressMapping.birthAddress,
      },
      { emitEvent: false },
    );

    // 6. Handle Date Range
    const startDate = query.birthdateStart ? new Date(query.birthdateStart) : null;
    const endDate = query.birthdateEnd ? new Date(query.birthdateEnd) : null;

    this.birthDateRange.patchValue({ start: startDate, end: endDate }, { emitEvent: false });
  }

  reset() {
    this.firstForm.reset();
    this.submittedFormValues = null;
    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: null,
    });
  }

  clearValue(controlName: string) {
    this.firstForm.get(controlName).setValue(undefined);
  }

  private areQueryParamsEqual(params1: any, params2: any): boolean {
    if (!params1 || !params2) return params1 === params2;
    const keys1 = Object.keys(params1);
    const keys2 = Object.keys(params2);
    if (keys1.length !== keys2.length) return false;
    for (const key of keys1) {
      if (params1[key] !== params2[key]) return false;
    }
    return true;
  }

  protected readonly Gender = Gender;
  protected readonly NotificationSendingType = NotificationSendingType;
  protected readonly RepublicFilter = RepublicFilter;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
  protected readonly Boolean = Boolean;
}
