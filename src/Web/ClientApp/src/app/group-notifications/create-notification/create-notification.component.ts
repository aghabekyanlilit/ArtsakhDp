import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild
} from '@angular/core';
import {MatDrawer, MatDrawerContainer} from "@angular/material/sidenav";
import {MatStep, MatStepLabel, MatStepper, MatStepperNext, MatStepperPrevious} from "@angular/material/stepper";
import {MatFormFieldModule, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {MatDatepickerModule} from "@angular/material/datepicker";
import {MAT_DATE_LOCALE, provideNativeDateAdapter} from "@angular/material/core";
import {MatSelectModule} from "@angular/material/select";
import {DatePipe, formatDate, NgClass, NgForOf, NgIf} from "@angular/common";
import {MatTableDataSource, MatTableModule} from "@angular/material/table";
import {MatIcon} from "@angular/material/icon";
import {MatButton, MatIconButton} from "@angular/material/button";
import {Editor, NgxEditorModule, toHTML} from 'ngx-editor';
import {GetReceiversQuery, GroupNotificationsService} from "../group-notifications.service";
import {finalize, from} from "rxjs";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {map, tap} from "rxjs/operators";
import {
  CreateNotificationByFilterCommand,
  CreateTechnicalNotificationRequest,
  Gender,
  GetPeopleForNotificationQuery,
  NotificationSendingType,
  PaginatedListOfPersonForNotificationResponse,
  PersonForNotificationResponse,
  RepublicFilter,
  VerificationStatus
} from "../../web-api-client";
import {AddressFormComponent, AddressName} from "../../shared/address-form/address-form.component";
import {MatPaginator, PageEvent} from "@angular/material/paginator";
import {ActivatedRoute, Router} from "@angular/router";
import {MatCheckbox} from "@angular/material/checkbox";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {VerificationStatusComponent} from "../../shared/verification-status/verification-status.component";
import {WhiteSpaceValidatorService} from "../../core/services/white-space-validator.service";
import {atLeastOneRequired} from "../../core/validators/one-required";

export class Addresses{
  residential: AddressName;
  birthPlace: AddressName;
  registration: AddressName;
}

@Component({
  selector: 'app-create-notification',
  standalone: true,
  imports: [
    MatDrawer,
    MatDrawerContainer,
    MatStepper,
    MatStep,
    MatStepLabel,
    MatInput,
    MatLabel,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatFormFieldModule, MatDatepickerModule, MatSelectModule, DatePipe, MatTableModule, MatIcon, MatIconButton, MatButton,
    NgxEditorModule, AddressFormComponent, MatPaginator, MatCheckbox, NgIf, MatStepperNext, MatStepperPrevious, NgForOf, VerificationStatusComponent, NgClass
  ],
  templateUrl: './create-notification.component.html',
  styleUrl: './create-notification.component.css',
  providers: [DatePipe, provideNativeDateAdapter(),  { provide: MAT_DATE_LOCALE, useValue: 'hy-am' }],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CreateNotificationComponent implements OnInit, OnDestroy{
  private groupNotificationsService = inject(GroupNotificationsService);
  private languageService = inject(LanguageSupportService);
  private destroyRef = inject(DestroyRef);
  private activatedRoute = inject(ActivatedRoute);
  private router = inject(Router);
  private translate = inject(TranslateService);
  private datePipe = inject(DatePipe);
  private whiteSpace = inject(WhiteSpaceValidatorService);
  public firstForm: FormGroup;
  public secondForm: FormGroup;
  dataSource = new MatTableDataSource<PersonForNotificationResponse>([]);
  filterDrawerOpened = signal<boolean>(false);
  displayedColumns = ['fullname', 'ssn', 'birthdate', 'registrationAddress', 'phone', 'email', 'isPreverified'];
  editor: Editor;
  progressStatusEnum = VerificationStatus;
  @ViewChild(MatPaginator) paginator: MatPaginator;
  isLoading = false;
  length = 100; // total number of items
  pageSize = 5; // items per page
  pageIndex = 0;
  receiversQueryParams = signal<GetPeopleForNotificationQuery>(null);
  receiversCount = signal<number>(0);
  addresses = new Addresses();

  ngOnInit() {
    this.buildFirstForm();
    this.buildSecondForm();
    this.isLoading = true;
    this.activatedRoute.data.pipe(
      takeUntilDestroyed(this.destroyRef),
      map((data: any) => data.paginatedList as PaginatedListOfPersonForNotificationResponse),
      tap(data=>{
        if (!this.dataSource) {
          this.dataSource = new MatTableDataSource<PersonForNotificationResponse>(data.items);
        } else {
          this.dataSource.data = data.items;
        }

        const queryParams = this.activatedRoute.snapshot.queryParams;
        this.patchQueryParams(queryParams);
        this.receiversCount.set(data.totalCount);

        this.pageSize = queryParams['pageSize'] || 5;
        this.pageIndex = data.pageNumber - 1;
        this.length = data.totalCount;
        this.isLoading = false;
      }),
      finalize(() => this.isLoading = false)
    ).subscribe();
  }

  buildFirstForm(){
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
    })
  }

  get residentialAddress(){
    return this.firstForm.get('residentialAddress') as FormGroup;
  }

  get birthAddress(){
    return this.firstForm.get('birthAddress') as FormGroup;
  }

  get registrationAddress(){
    return this.firstForm.get('registrationAddress') as FormGroup;
  }

  get birthDateRange(){
    return this.firstForm.get('birthDateRange') as FormGroup;
  }

  buildSecondForm(){
    this.editor = new Editor();
    this.secondForm = new FormGroup({
      title: new FormControl('', [Validators.required, this.whiteSpace.noWhitespaceValidator]),
      body: new FormControl('', [Validators.required, this.whiteSpace.requiredValidatorForEditor,
        this.whiteSpace.noWhitespaceValidatorForEditor]),
      sendingTypes: new FormGroup({
        email: new FormControl(false),
        sms: new FormControl(false)
      }, { validators: atLeastOneRequired(['email','sms'])})
    })
  }

  submit(){
    this.secondForm.markAllAsTouched();
    if(this.secondForm.invalid)
      return;

    let command = new CreateNotificationByFilterCommand();
    command.sendingTypes = [];
    command.query = new GetPeopleForNotificationQuery();
    command.title = this.secondForm.get('title').value;
    command.body = this.secondForm.get('body').value;

    if(!!this.secondForm.get('sendingTypes.email').value)
      command.sendingTypes.push(NotificationSendingType.Email);

    if(!!this.secondForm.get('sendingTypes.sms').value)
      command.sendingTypes.push(NotificationSendingType.Sms);

    command.query = new GetPeopleForNotificationQuery(this.receiversQueryParams());
    command.query.language = this.languageService.currentLanguageEnum;

    this.groupNotificationsService.createNotification(command).pipe(
      takeUntilDestroyed(this.destroyRef),
      tap(() => this.router.navigate(['admin/group-notifications']))
    ).subscribe()
  }

  findReceivers(){
    let query: GetReceiversQuery = new GetReceiversQuery();
    query.gender = this.firstForm.get('gender').value;
    query.status = this.firstForm.get('status').value;

    if(!!this.birthDateRange.get('start')?.value){
      query.birthdateStart = formatDate(this.birthDateRange.get('start')?.value, 'yyyy-MM-dd HH:mm', 'hy-AM');
    }

    if(!!this.birthDateRange.get('end')?.value){
      query.birthdateEnd = formatDate(this.birthDateRange.get('end')?.value, 'yyyy-MM-dd HH:mm', 'hy-AM');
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

    this.router.navigate([], {
      relativeTo: this.activatedRoute,
      queryParams: query
    })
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
        pageSize: this.pageSize
      },
      queryParamsHandling: 'merge' // merge with existing query params
    });
    this.isLoading = false;
  }

  residentialAddressChanges(address: AddressName){
    this.addresses.residential = address;
  }

  birthAddressChanges(address: AddressName){
    this.addresses.birthPlace = address;
  }

  registrationAddressChanges(address: AddressName){
    this.addresses.registration = address;
  }

  ngOnDestroy(): void {
    this.editor.destroy();
  }

  visibleFilters(): string[] {
    const filters: string[] = [];

    if (this.addresses.registration) {
      filters.push(`${this.translate.instant('lostProperties.registrationAddress')}:
      ${this.addresses.registration.republic}, ${this.addresses.registration.province},
      ${this.addresses.registration.community}`);
    }

    if (this.addresses.residential) {
      filters.push(`${this.translate.instant('lostProperties.residentialAddress')}:
      ${this.addresses.residential.republic}, ${this.addresses.residential.province},
      ${this.addresses.residential.community}`);
    }

    if (this.addresses.birthPlace) {
      filters.push(`${this.translate.instant('person.birthplace')}:
      ${this.addresses.birthPlace.republic}, ${this.addresses.birthPlace.province},
       ${this.addresses.birthPlace.community}`);
    }

    const gender = this.receiversQueryParams().gender;
    if (gender) {
      filters.push(`${this.translate.instant('person.gender')}:
      ${this.translate.instant(gender == 1 ? 'person.male' : 'person.female')}`);
    }

    const status = this.receiversQueryParams().status;
    if (status) {
      const statusKey = 'people.stages.' + this.progressStatusEnum[status];
      filters.push(`${this.translate.instant('person.status')}: ${this.translate.instant(statusKey)}`);
    }

    const birthStart = this.receiversQueryParams().birthdateStart;
    const birthEnd = this.receiversQueryParams().birthdateEnd;
    if (birthStart || birthEnd) {
      const startStr = birthStart ? this.datePipe.transform(birthStart, 'dd/MM-yyyy') : '';
      const endStr = birthEnd ? this.datePipe.transform(birthEnd, 'dd/MM-yyyy') : '';
      filters.push(`${this.translate.instant('notifications.birthRange')} ${startStr} - ${endStr}`);
    }

    return filters;
  }

  patchQueryParams(queryParams){
    const query = Object.assign(new GetReceiversQuery(), queryParams);

    if (query.gender != null) {
      query.gender = Gender[Gender[query.gender]];
    }

    if (query.status != null) {
      query.status = VerificationStatus[VerificationStatus[query.status]];
    }

    this.receiversQueryParams.set(query);
    this.firstForm.patchValue(query, { emitEvent: false });

    this.firstForm.get('birthAddress')?.patchValue(queryParams.birthplaceResponse, { emitEvent: false });
    this.firstForm.get('residentialAddress')?.patchValue(queryParams.residentialAddressResponse, { emitEvent: false });
    this.firstForm.get('registrationAddress')?.patchValue(queryParams.registrationAddressResponse, { emitEvent: false });

    const startDate = query.birthdateStart ? new Date(query.birthdateStart) : null;
    const endDate = query.birthdateEnd ? new Date(query.birthdateEnd) : null;

    this.birthDateRange.patchValue({ start: startDate, end: endDate }, { emitEvent: false });
  }

  protected readonly Gender = Gender;
  protected readonly NotificationSendingType = NotificationSendingType;
  protected readonly RepublicFilter = RepublicFilter;
}
