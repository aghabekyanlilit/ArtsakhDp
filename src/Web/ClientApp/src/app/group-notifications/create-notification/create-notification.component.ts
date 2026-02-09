import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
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
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import {
  MAT_DATE_LOCALE,
  provideNativeDateAdapter,
} from '@angular/material/core';
import { MatSelectModule } from '@angular/material/select';
import { DatePipe, formatDate, NgForOf, NgIf } from '@angular/common';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatIcon } from '@angular/material/icon';
import { MatButton, MatIconButton } from '@angular/material/button';
import { Editor, NgxEditorModule } from 'ngx-editor';
import {
  GetReceiversQuery,
  GroupNotificationsService,
} from '../group-notifications.service';
import { finalize } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { map, tap } from 'rxjs/operators';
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
import { atLeastOneRequired } from '../../core/validators/one-required';
import { AppConstants } from '../../core/constants/app.constants';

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
  ],
  templateUrl: './create-notification.component.html',
  styleUrl: './create-notification.component.css',
  providers: [
    DatePipe,
    provideNativeDateAdapter(),
    { provide: MAT_DATE_LOCALE, useValue: 'hy-am' },
  ],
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
  isLoading = false;
  length = 100; // total number of items
  pageSize = AppConstants.DefaultPageSize; // items per page
  pageIndex = 0;
  receiversQueryParams = signal<GetPeopleForNotificationQuery>(null);
  receiversCount = signal<number>(0);
  addresses = new Addresses();
  submittedFormValues: any = null;

  constructor() {
    /*    this.translate.onLangChange.pipe(takeUntilDestroyed()).subscribe(() => {
      const url = this.router.url;
      this.router.navigate([url]).then();
    });*/
    this.translate.onLangChange.pipe(takeUntilDestroyed()).subscribe(() => {
      this.router.navigate([], {
        relativeTo: this.activatedRoute,
        queryParamsHandling: 'preserve', // Keep your filters/pagination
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
        map(
          (data: any) =>
            data.paginatedList as PaginatedListOfPersonForNotificationResponse,
        ),
        tap((data) => {
          if (!this.dataSource) {
            this.dataSource =
              new MatTableDataSource<PersonForNotificationResponse>(data.items);
          } else {
            this.dataSource.data = data.items;
          }

          const queryParams = this.activatedRoute.snapshot.queryParams;
          this.patchQueryParams(queryParams);
          this.receiversCount.set(data.totalCount);

          this.pageSize =
            queryParams['pageSize'] || AppConstants.DefaultPageSize;
          this.pageIndex = data.pageNumber - 1;
          this.length = data.totalCount;
          this.isLoading = false;
        }),
        finalize(() => (this.isLoading = false)),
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

  visibleFilters(): string[] {
    if (!this.submittedFormValues) return [];

    const filters: string[] = [];
    const form = this.submittedFormValues;

    // Registration Address
    if (form.registrationAddress?.republicId) {
      const text = this.#buildAddressText(
        this.addresses.registration,
        form.registrationAddress,
      );
      if (text) {
        filters.push(
          `${this.translate.instant('person.registrationAddress')}: ${text}`,
        );
      }
    }

    // Residential Address
    if (form.residentialAddress?.republicId) {
      const text = this.#buildAddressText(
        this.addresses.residential,
        form.residentialAddress,
      );
      if (text) {
        filters.push(
          `${this.translate.instant('person.residentialAddress')}: ${text}`,
        );
      }
    }

    // Birth Address
    if (form.birthAddress?.republicId) {
      const text = this.#buildAddressText(
        this.addresses.birthPlace,
        form.birthAddress,
      );
      if (text) {
        filters.push(`${this.translate.instant('person.birthplace')}: ${text}`);
      }
    }

    // Gender
    if (form.gender != null) {
      filters.push(
        `${this.translate.instant('person.gender')}: ${this.translate.instant(form.gender == 1 ? 'person.male' : 'person.female')}`,
      );
    }

    // Status
    if (form.status) {
      const statusKey =
        'people.stages.' + VerificationStatus[Number.parseInt(form.status)];
      filters.push(
        `${this.translate.instant('person.status')}: ${this.translate.instant(statusKey)}`,
      );
    }

    // Birthdate range
    if (form.birthDateRange?.start || form.birthDateRange?.end) {
      const birthStart = this.receiversQueryParams().birthdateStart;
      const birthEnd = this.receiversQueryParams().birthdateEnd;
      const startStr = birthStart
        ? this.datePipe.transform(birthStart, 'dd/MM-yyyy')
        : '';
      const endStr = birthEnd
        ? this.datePipe.transform(birthEnd, 'dd/MM-yyyy')
        : '';
      filters.push(
        `${this.translate.instant('notifications.birthRange')} ${startStr}${endStr ? ' - ' + endStr : ''}`,
      );
    }

    return filters;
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
      title: new FormControl('', [
        Validators.required,
        this.whiteSpace.noWhitespaceValidator,
      ]),
      body: new FormControl('', [
        Validators.required,
        this.whiteSpace.requiredValidatorForEditor,
        this.whiteSpace.noWhitespaceValidatorForEditor,
      ]),
      sendingTypes: new FormGroup(
        {
          email: new FormControl(false),
          sms: new FormControl(false),
        },
        { validators: atLeastOneRequired(['email', 'sms']) },
      ),
    });
  }

  submit() {
    this.isLoading = true;
    this.secondForm.markAllAsTouched();
    if (this.secondForm.invalid) return;
    let command = new CreateNotificationByFilterCommand();
    command.sendingTypes = [];
    command.query = new GetPeopleForNotificationQuery();
    command.title = this.secondForm.get('title').value;
    command.body = this.secondForm.get('body').value;
    if (!!this.secondForm.get('sendingTypes.email').value)
      command.sendingTypes.push(NotificationSendingType.Email);
    if (!!this.secondForm.get('sendingTypes.sms').value)
      command.sendingTypes.push(NotificationSendingType.Sms);
    command.query = new GetPeopleForNotificationQuery(
      this.receiversQueryParams(),
    );
    command.query.language = this.languageService.currentLanguageEnum;
    this.groupNotificationsService
      .createNotification(command)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap(() => this.router.navigate(['admin/group-notifications'])),
        finalize(() => {
          this.isLoading = false;
        }),
      )
      .subscribe();
    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: {
        pageNumber: 1,
        pageSize: this.pageSize,
      },
      queryParamsHandling: 'merge', // merge with existing query params
    });
  }

  findReceivers() {
    this.submittedFormValues = this.firstForm.value;

    let query: GetReceiversQuery = new GetReceiversQuery();
    query.gender = this.firstForm.get('gender').value;
    query.status = this.firstForm.get('status').value;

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

    query.registrationAddressRepublicId =
      this.registrationAddress.get('republicId')?.value;
    query.registrationAddressProvinceId =
      this.registrationAddress.get('provinceId')?.value;
    query.registrationAddressCommunityId =
      this.registrationAddress.get('communityId')?.value;
    query.residentialAddressRepublicId =
      this.residentialAddress.get('republicId')?.value;
    query.residentialAddressProvinceId =
      this.residentialAddress.get('provinceId')?.value;
    query.residentialAddressCommunityId =
      this.residentialAddress.get('communityId')?.value;
    query.birthplaceRepublicId = this.birthAddress.get('republicId')?.value;
    query.birthplaceProvinceId = this.birthAddress.get('provinceId')?.value;
    query.birthplaceCommunityId = this.birthAddress.get('communityId')?.value;

    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: query,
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

  residentialAddressChanges(address: AddressName) {
    this.addresses.residential = address;
  }

  birthAddressChanges(address: AddressName) {
    this.addresses.birthPlace = address;
  }

  registrationAddressChanges(address: AddressName) {
    this.addresses.registration = address;
  }

  ngOnDestroy(): void {
    this.editor.destroy();
  }

  patchQueryParams(queryParams) {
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
    const startDate = query.birthdateStart
      ? new Date(query.birthdateStart)
      : null;
    const endDate = query.birthdateEnd ? new Date(query.birthdateEnd) : null;

    this.birthDateRange.patchValue(
      { start: startDate, end: endDate },
      { emitEvent: false },
    );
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

  protected readonly Gender = Gender;
  protected readonly NotificationSendingType = NotificationSendingType;
  protected readonly RepublicFilter = RepublicFilter;
  protected readonly ItemsPerPages = AppConstants.ItemsPerPages;
}
