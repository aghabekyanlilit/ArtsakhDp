import {
  Component,
  DestroyRef,
  inject,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { AddressFormComponent } from '../../shared/address-form/address-form.component';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { MatSelectModule } from '@angular/material/select';
import {
  DatePipe,
  Location,
  NgForOf,
  NgIf,
  NgTemplateOutlet,
} from '@angular/common';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { animate, style, transition, trigger } from '@angular/animations';
import {
  FileParameter,
  Gender,
  Language,
  PersonRelationshipsClient,
  RelationshipType,
  IdentityDocumentType,
  PersonSearchMinimalResponse,
  RepublicFilter,
  AttachFamilyMemberRequest,
} from '../../web-api-client';
import { EMPTY } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { PeopleService } from '../../admin/people/people.service';
import { SnackbarService } from '../../core/services/snackbar.service';
import { MatCardModule } from '@angular/material/card';
import { MatIcon } from '@angular/material/icon';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { ActivatedRoute, Router } from '@angular/router';
import { FileSelectorComponent } from '../../shared/file-selector/file-selector.component';
import { LanguageValidatorService } from '../../core/services/language-validator.service';
import { MatStep, MatStepLabel, MatStepper } from '@angular/material/stepper';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { BreadcrumbService } from '../../shared/breadcrumb/breadcrumb.service';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';
import { ServerErrorHandlerService } from '../../core/services/server-error-handler.service';


@Component({
  selector: 'app-family-member-form',
  standalone: true,
  imports: [
    AddressFormComponent,
    MatButton,
    MatCheckbox,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInput,
    MatRadioButton,
    MatRadioGroup,
    MatSelectModule,
    MatSuffix,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    FormsModule,
    MatCardModule,
    MatIcon,
    NgForOf,
    NgxIntlTelInputModule,
    FileSelectorComponent,
    DatePipe,
    MatStepper,
    MatStep,
    MatStepLabel,
    NgTemplateOutlet,
    LoaderComponent,
  ],
  templateUrl: './family-member-form.component.html',
  styleUrl: './family-member-form.component.css',
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [
        style({ opacity: 0 }),
        animate('300ms ease-in', style({ opacity: 1 })),
      ]),
      transition(':leave', [animate('200ms ease-out', style({ opacity: 0 }))]),
    ]),
  ],
})
export class FamilyMemberFormComponent implements OnInit {
  formGroup: FormGroup;
  searchMemberForm: FormGroup;
  attachMemberForm: FormGroup;
  ssnSearchValue: string = '';
  #people = inject(PeopleService);
  #breadcrumb = inject(BreadcrumbService);
  #fb = inject(FormBuilder);
  #snackbar = inject(SnackbarService);
  #languageService = inject(LanguageSupportService);
  #personRelationships = inject(PersonRelationshipsClient);
  #translate = inject(TranslateService);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #languageValidator = inject(LanguageValidatorService);
  #location = inject(Location);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #serverErrorHandler = inject(ServerErrorHandlerService);


  private destroyRef = inject(DestroyRef);
  relationshipTypes = Object.keys(RelationshipType).filter(
    (key) => !isNaN(Number(key)),
  );
  languages = Object.keys(Language).filter((key) => !isNaN(Number(key)));
  currentLanguage = this.#languageService.currentLanguageEnum;
  selectedLanguage =
    this.#languageService.currentLanguage[0].toUpperCase() +
    this.#languageService.currentLanguage.slice(1);
  files: FileParameter[] = [];
  filesAreRequiredError = false;
  searchResultUser = signal<PersonSearchMinimalResponse | null>(null);
  isLoading = signal<boolean>(false);
  @ViewChild(MatStepper) stepper!: MatStepper;
  @ViewChild('selector') selector!: FileSelectorComponent;

  //for birthdate picker
  readonly maxDate = new Date();

  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;
  protected readonly Language = Language;
  protected readonly RelationshipType = RelationshipType;
  protected readonly RepublicFilter = RepublicFilter;

  ngOnInit(): void {
    this.#people
      .getPersonDetails(
        this.#activatedRoute.snapshot.queryParamMap.get('fromPersonId'),
      )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          const fullName = `${res.firstName} ${res.lastName}`;
          this.#breadcrumb.setPersonName(fullName);
        }),
      )
      .subscribe();

    this.buildForm();
    // document type depends validation
    this.formGroup
      .get('identityDocumentType')
      ?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => {
        if (value === IdentityDocumentType.Passport) {
          this.formGroup
            .get('documentExpiryDate')
            ?.setValidators(Validators.required);
          this.formGroup
            .get('documentIssuer')
            ?.setValidators([Validators.required, this.#whiteSpace.noWhitespaceValidator]);
        } else {
          this.formGroup.get('documentExpiryDate')?.clearValidators();
          this.formGroup.get('documentIssuer')?.clearValidators();

          this.formGroup.get('documentExpiryDate')?.reset();
          this.formGroup.get('documentIssuer')?.reset();
        }
        this.formGroup.get('identityDocumentNumber')?.reset();
        this.formGroup.get('documentIssueDate').reset();
       // this.selector.resetFiles();
        this.formGroup?.get('documentExpiryDate').updateValueAndValidity();
        this.formGroup?.get('documentIssuer').updateValueAndValidity();
      });

    this.subscribeToLanguageChanges();
    this.subscribeToNotCitizenChanges();
    this.setupConditionalValidators();
  }

  buildForm(data?: any): any {
    this.searchMemberForm = new FormGroup({
      socialCard: new FormControl('', [
        Validators.required,
        Validators.maxLength(10),
        Validators.minLength(10),
      ]),
      birthdate: new FormControl('', Validators.required),
      notCitizen: new FormControl(),
    });

    this.formGroup = this.#fb.group(
      {
        language: [Language[this.selectedLanguage], Validators.required],
        relationshipType: ['', Validators.required],
        firstName: [
          '',
          [
            Validators.required,
            this.#whiteSpace.noWhitespaceValidator,
            this.#languageValidator.getPattern(Language[this.selectedLanguage]),
          ],
        ],
        lastName: [
          '',
          [
            Validators.required,
            this.#whiteSpace.noWhitespaceValidator,
            this.#languageValidator.getPattern(Language[this.selectedLanguage]),
          ],
        ],
        middleName: [
          '',
          [
            Validators.required,
            this.#whiteSpace.noWhitespaceValidator,
            this.#languageValidator.getPattern(Language[this.selectedLanguage]),
          ],
        ],
        fatherTribeName: [''],
        motherTribeName: [''],
        birthdate: ['', Validators.required],
        isLocalCitizen: [false],
        socialCard: [''],
        identityDocumentType: [
          IdentityDocumentType.Passport,
          Validators.required,
        ],
        identityDocumentNumber: ['', [Validators.required, this.#whiteSpace.noWhitespaceValidator]],
        documentIssueDate: ['', Validators.required],
        documentExpiryDate: ['', Validators.required],
        documentIssuer: ['', [Validators.required, this.#whiteSpace.noWhitespaceValidator]],
        gender: ['', Validators.required],
        addressMatches: [false],
        registrationAddress: this.#fb.group({
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: [''],
        }),
        residentialAddress: this.#fb.group({
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: [''],
        }),
        birthplace: this.#fb.group({
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: [''],
        }),
        education: [],
        degree: [],
        profession: [],
        occupation: [],
        studyInstitution: [],
        healthCondition: [],
        dependentsCount: [],
      },
      { validators: this.dateRangeValidator },
    );
  }

  formatDate(val: any): string | undefined {
    if (!val) return undefined;
    if (typeof val.toISOString === 'function') {
      const iso = val.toISOString();
      if (!iso || iso.startsWith('0001-') || iso.startsWith('0000-') || iso.startsWith('-')) return undefined;
      return iso;
    }
    if (typeof val === 'string') {
      const d = new Date(val);
      return isNaN(d.getTime()) || d.getFullYear() <= 1 ? undefined : d.toISOString();
    }
    return undefined;
  }

  onSubmit() {
    if (this.formGroup.invalid /* || this.files.length === 0*/) {
      this.formGroup.markAllAsTouched();
      //this.filesAreRequiredError = this.files.length === 0;
      return;
    }

    this.isLoading.set(true);
    const isLocalCitizen = !this.searchMemberForm.get('notCitizen')?.value;
    this.#personRelationships
      .personRelationships_AddFamilyMember(
        this.#activatedRoute.snapshot.queryParamMap.get('fromPersonId') ?? null,
        this.formGroup.get('language').value,
        this.formGroup.get('firstName').value,
        this.formGroup.get('lastName').value,
        this.formGroup.get('middleName').value,
        this.formatDate(this.formGroup.get('birthdate').value),
        isLocalCitizen,
        isLocalCitizen ? this.formGroup.get('socialCard').value : null,
        this.formGroup.get('identityDocumentType').value,
        this.formGroup.get('identityDocumentNumber').value,
        this.formatDate(this.formGroup.get('documentIssueDate').value),
        this.formatDate(this.formGroup.get('documentExpiryDate').value),
        this.formGroup.get('documentIssuer').value,
        this.formGroup.get('gender').value,
        !!this.formGroup.get('addressMatches').value,
        null,
        this.formGroup.get('registrationAddress')?.get('republicId')?.value ||
          null,
        this.formGroup.get('registrationAddress')?.get('provinceId')?.value ||
          null,
        this.formGroup.get('registrationAddress')?.get('communityId')?.value ||
          null,
        this.formGroup.get('registrationAddress')?.get('streetAndNumber')
          ?.value || null,
        null,
        this.formGroup.get('residentialAddress').get('republicId').value,
        this.formGroup.get('residentialAddress').get('provinceId').value,
        this.formGroup.get('residentialAddress').get('communityId').value,
        this.formGroup.get('residentialAddress').get('streetAndNumber').value,
        null,
        this.formGroup.get('birthplace').get('republicId').value,
        this.formGroup.get('birthplace').get('provinceId').value,
        this.formGroup.get('birthplace').get('communityId').value,
        this.formGroup.get('birthplace').get('streetAndNumber').value,
        this.formGroup.get('education').value,
        this.formGroup.get('degree').value,
        this.formGroup.get('profession').value,
        this.formGroup.get('occupation').value,
        this.formGroup.get('studyInstitution').value,
        this.formGroup.get('healthCondition').value,
        this.formGroup.get('dependentsCount').value,
        this.formGroup.get('fatherTribeName').value,
        this.formGroup.get('motherTribeName').value,
        this.formGroup.get('relationshipType').value,
        []//this.files,
      )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((_) => {
          this.isLoading.set(false);
          this.#snackbar.success(
            this.#translate.instant('messages.familyMemberCreateSucceeded'),
          );
          return this.#location.back();
        }),
        catchError((res) => {
          this.isLoading.set(false);
          this.#serverErrorHandler.handleServerError(res.errors, this.formGroup);
          if (!res.errors)
            this.#snackbar.error(
              res.message ||
                this.#translate.instant('messages.familyMemberCreateFailed'),
            );
          return EMPTY;
        }),
      )
      .subscribe();
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
  }

  get residentialAddress(): FormGroup {
    return this.formGroup.get('residentialAddress') as FormGroup;
  }

  get birthplace(): FormGroup {
    return this.formGroup.get('birthplace') as FormGroup;
  }

  originalValidatorsMap = new Map<string, ValidatorFn | ValidatorFn[] | null>();

  private setupConditionalValidators(): void {
    //registration address validation
    const addressMatchesControl = this.formGroup.get('addressMatches');
    const registrationAddressGroup = this.formGroup.get(
      'registrationAddress',
    ) as FormGroup;

    const toggleValidators = (addressMatches: boolean) => {
      Object.entries(registrationAddressGroup.controls).forEach(
        ([key, control]) => {
          if (!this.originalValidatorsMap.has(key)) {
            this.originalValidatorsMap.set(key, control.validator ?? null);
          }
          if (addressMatches) {
            control.reset();
            control.clearValidators();
          } else {
            const originalValidator = this.originalValidatorsMap.get(key);
            control.setValidators(originalValidator);
          }
          control.updateValueAndValidity();
        },
      );
    };
    // Initial state
    toggleValidators(addressMatchesControl?.value);

    // Subscribe to changes
    addressMatchesControl?.valueChanges.subscribe(toggleValidators);
  }

  dateRangeValidator(group: any): ValidationErrors | null {
    const fromCtrl = group.get('documentIssueDate');
    const toCtrl = group.get('documentExpiryDate');

    if (!fromCtrl || !toCtrl) {
      return null;
    }

    const from = fromCtrl.value;
    const to = toCtrl.value;

    const isDefaultDate = (val: any) => {
      if (!val) return true;
      const d = new Date(val);
      return !isNaN(d.getTime()) && d.getFullYear() <= 1;
    };

    if (isDefaultDate(from) || isDefaultDate(to)) {
      if (fromCtrl.hasError('fromAfterTo')) fromCtrl.setErrors(null);
      if (toCtrl.hasError('toBeforeFrom')) toCtrl.setErrors(null);
      return null;
    }

    if (from && to && from > to) {
      fromCtrl?.setErrors({ fromAfterTo: true });
      toCtrl?.setErrors({ toBeforeFrom: true });
      return { dateRangeInvalid: true };
    }

    // Clear errors if valid
    if (fromCtrl?.hasError('fromAfterTo')) {
      fromCtrl.setErrors(null);
    }
    if (toCtrl?.hasError('toBeforeFrom')) {
      toCtrl.setErrors(null);
    }

    return null;
  }

  handleFiles(files: FileParameter[]) {
    this.files = files;
    this.filesAreRequiredError = this.files.length === 0;
  }

  searchSubmit() {
    this.searchMemberForm.markAllAsTouched();
    if (this.searchMemberForm.invalid) return;

    if (!!this.searchMemberForm.get('notCitizen').value) {
      this.stepper.selected.completed = true;
      this.stepper.next();
      return;
    }

    this.isLoading.set(true);

    this.#people
      .getByIdentity(
        this.currentLanguage,
        this.searchMemberForm.get('socialCard').value,
        this.searchMemberForm.get('birthdate').value.toISOString(),
      )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          if (res.failed) {
            this.isLoading.set(false);
            this.#snackbar.error(
              this.#translate.instant(`serverErrors.${res.error.code}`),
            );
            return;
          }

          const person = res.value;
          if (person) {
            this.attachMemberForm = new FormGroup({
              socialCard: new FormControl(
                {
                  value: this.searchMemberForm.get('socialCard').value,
                  disabled: true,
                },
                [
                  Validators.required,
                  Validators.maxLength(10),
                  Validators.minLength(10),
                ],
              ),
              birthdate: new FormControl(
                { value: person.birthdate, disabled: true },
                Validators.required,
              ),
              relationshipType: new FormControl('', Validators.required),
            });
          }

          this.searchResultUser.set(person);
          this.patchSSNAndBirthdate();
          this.isLoading.set(false);

          this.stepper.selected.completed = true;
          this.stepper.next();
        }),
        catchError((err) => {
          this.isLoading.set(false);
          console.log('something went wrong');
          return EMPTY;
        }),
      )
      .subscribe();
  }

  attachFamilyMember() {
    this.searchMemberForm.markAllAsTouched();
    if (this.attachMemberForm.invalid) return;

    this.isLoading.set(true);
    const req = new AttachFamilyMemberRequest();
    req.personId = this.searchResultUser().id;
    req.language = this.currentLanguage;
    req.relationshipType = this.attachMemberForm.get('relationshipType').value;
    req.ownerPersonId =
      this.#activatedRoute.snapshot.queryParamMap.get('fromPersonId') ?? null;

    this.#personRelationships
      .personRelationships_AttachFamilyMember(req)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.isLoading.set(false);
          this.#snackbar.success(
            this.#translate.instant('messages.familyMemberCreateSucceeded'),
          );
          this.#location.back();
        }),
        catchError((err) => {
          this.isLoading.set(false);
          this.#snackbar.error(
            this.#translate.instant('messages.familyMemberCreateFailed'),
          );
          return EMPTY;
        }),
      )
      .subscribe();
  }

  patchSSNAndBirthdate() {
    if (
      this.searchMemberForm.get('notCitizen') &&
      this.searchMemberForm.get('notCitizen').value
    ) {
      this.formGroup.get('socialCard')?.clearValidators();
    } else {
      this.formGroup
        .get('birthdate')
        ?.patchValue(this.searchMemberForm.get('birthdate')?.value);
      this.formGroup
        .get('socialCard')
        ?.patchValue(this.searchMemberForm.get('socialCard')?.value);
      this.formGroup.get('socialCard')?.disable();
      this.formGroup.get('birthdate')?.disable();
    }
  }

  subscribeToNotCitizenChanges() {
    this.searchMemberForm
      .get('notCitizen')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((value) => {
          this.searchResultUser.set(null);
          this.formGroup.reset(
            {
              addressMatches: false,
              identityDocumentType: IdentityDocumentType.Passport,
            },
            { emitEvent: false },
          );
          if (value) {
            this.searchMemberForm.get('socialCard').reset();
            this.searchMemberForm.get('socialCard').disable();
            this.searchMemberForm
              .get('socialCard')
              .removeValidators(Validators.required);
            this.searchMemberForm.get('birthdate').reset();
            this.searchMemberForm.get('birthdate').disable();
            this.searchMemberForm
              .get('birthdate')
              .removeValidators(Validators.required);
          } else {
            this.stepper.selected.completed = false;
            this.searchMemberForm.get('socialCard').enable();
            this.searchMemberForm
              .get('socialCard')
              .addValidators(Validators.required);
            this.searchMemberForm.get('socialCard').updateValueAndValidity();
            this.searchMemberForm.get('birthdate').enable();
            this.searchMemberForm
              .get('birthdate')
              .addValidators(Validators.required);
            this.searchMemberForm.get('birthdate').updateValueAndValidity();
          }
        }),
      )
      .subscribe();
  }

  subscribeToLanguageChanges() {
    this.formGroup
      .get('language')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          this.formGroup.get('firstName').reset();
          this.formGroup.get('lastName').reset();
          this.formGroup.get('middleName').reset();

          this.formGroup
            .get('firstName')
            .setValidators([
              Validators.required,
              this.#whiteSpace.noWhitespaceValidator,
              this.#languageValidator.getPattern(res),
            ]);
          this.formGroup
            .get('lastName')
            .setValidators([
              Validators.required,
              this.#whiteSpace.noWhitespaceValidator,
              this.#languageValidator.getPattern(res),
            ]);
          this.formGroup
            .get('middleName')
            .setValidators([
              Validators.required,
              this.#whiteSpace.noWhitespaceValidator,
              this.#languageValidator.getPattern(res),
            ]);
        }),
      )
      .subscribe();
  }
}
