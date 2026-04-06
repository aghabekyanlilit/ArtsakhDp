import { Component, inject, OnInit, signal, ViewChild, ViewEncapsulation } from '@angular/core';
import { MatRadioModule } from '@angular/material/radio';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatStepper, MatStepperModule } from '@angular/material/stepper';
import { StepperSelectionEvent } from '@angular/cdk/stepper';
import { AddressFormComponent } from '../shared/address-form/address-form.component';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatButton } from '@angular/material/button';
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
import { NgForOf, NgIf, NgTemplateOutlet } from '@angular/common';
import { animate, style, transition, trigger } from '@angular/animations';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { catchError, EMPTY, finalize, map, Subject, switchMap, take, takeUntil, tap } from 'rxjs';
import { SnackbarService } from '../core/services/snackbar.service';
import { ActivatedRoute, Router } from '@angular/router';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import {
  DeletePersonFileCommand,
  FileMetadataResponse,
  FileParameter,
  Gender,
  IdentityDocumentType,
  Language,
  PeopleCommandsClient,
  PeopleQueriesClient,
  PersonDetailResponse,
  PersonFilesClient,
  PersonStep2DataResponse,
  RepublicFilter,
  VerificationStatus,
} from '../web-api-client';
import { FileViewComponent } from '../shared/file-view/file-view.component';
import { LoaderComponent } from '../shared/loader/loader.component';
import { LanguageValidatorService } from '../core/services/language-validator.service';
import { UserStateService } from '../core/services/user-state.service';
import { ServerErrorHandlerService } from '../core/services/server-error-handler.service';
import { PeopleService } from '../admin/people/people.service';
import { BreadcrumbService } from '../shared/breadcrumb/breadcrumb.service';
import { WhiteSpaceValidatorService } from '../core/services/white-space-validator.service';
import { MatDialog } from '@angular/material/dialog';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';
import { ValidationPatterns } from '../core/constants/validation-patterns';

@Component({
  selector: 'app-head-data-form',
  standalone: true,
  imports: [
    MatRadioModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatSelectModule,
    MatDatepickerModule,
    AddressFormComponent,
    MatCheckboxModule,
    MatButton,
    FormsModule,
    ReactiveFormsModule,
    NgIf,
    TranslatePipe,
    FileViewComponent,
    LoaderComponent,
    NgForOf,
    NgTemplateOutlet,
    MatStepperModule,
  ],
  templateUrl: './head-data-form.component.html',
  styleUrl: './head-data-form.component.css',
  encapsulation: ViewEncapsulation.None,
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
export class HeadDataFormComponent implements OnInit {
  @ViewChild('stepper') stepper!: MatStepper;
  formGroup: FormGroup;
  #peopleCommands = inject(PeopleCommandsClient);
  #peopleQueries = inject(PeopleQueriesClient);
  #personFile = inject(PersonFilesClient);
  #fb = inject(FormBuilder);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #router = inject(Router);
  #route = inject(ActivatedRoute);
  #languageValidator = inject(LanguageValidatorService);
  #userStateService = inject(UserStateService);
  #serverErrorHandler = inject(ServerErrorHandlerService);
  #people = inject(PeopleService);
  #breadcrumb = inject(BreadcrumbService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #dialog = inject(MatDialog);

  hasVerificationProgress = false;

  private _onDestroy = new Subject<void>();
  oidcSecurityService = inject(OidcSecurityService);
  files: FileParameter[] = [];
  personFiles: FileMetadataResponse[] = [];
  filesAreRequiredError = false;
  isLoading = signal<boolean>(false);
  personId = signal<string | null>(null);
  //for issue date picker
  readonly maxDate = new Date();
  submitted = signal(false);
  currentStep = signal(0);

  languages = Object.keys(Language).filter((key) => !isNaN(Number(key)));

  ngOnInit(): void {
    const personId = this.getResolvedId();
    this.#people
      .getPersonDetails(personId)
      .pipe(
        takeUntil(this._onDestroy),
        tap((res) => {
          const fullName = `${res.firstName} ${res.lastName}`;
          this.#breadcrumb.setPersonName(fullName);
        }),
      )
      .subscribe();

    this.buildForm();
    this.subscribeToDocumentTypeChanges();
    this.#route.queryParams.pipe(takeUntil(this._onDestroy)).subscribe((params) => {
      const step = params['step'];
      if (step !== undefined && step !== null) {
        this.currentStep.set(+step);
      }
      this.personId.set(this.getResolvedId());
    });

    this.#route.data
      .pipe(
        take(1),
        map((x) => x.data),
      )
      .subscribe((data: PersonDetailResponse) => {
        if (data) {
          this.personFiles = data.personFiles;
          this.hasVerificationProgress =
            data.verificationStatus != VerificationStatus.None &&
            !this.#route.snapshot.queryParamMap.has('step');

          if (data.verificationStatus != VerificationStatus.None) {
            this.addAdditionalControls();
          }

          this.setupConditionalValidators();
          this.formGroup.get('isLocalCitizen')?.updateValueAndValidity({ emitEvent: true });
          this.formGroup.get('documentIssueDate')?.valueChanges.subscribe(() => {
            this.formGroup.updateValueAndValidity();
          });
          this.formGroup.get('documentExpiryDate')?.valueChanges.subscribe(() => {
            this.formGroup.updateValueAndValidity();
          });

          this.patchFormValues(data);
        }
      });
  }

  buildForm() {
    this.formGroup = this.#fb.group(
      {
        identityDocumentType: [IdentityDocumentType.Passport, Validators.required],
        identityDocumentNumber: ['', [Validators.required, this.#whiteSpace.noWhitespaceValidator]],
        documentIssueDate: ['', Validators.required],
        gender: ['', Validators.required],
        addressMatches: [false],
        isLocalCitizen: [false],
        socialCard: ['', [Validators.required, Validators.pattern(ValidationPatterns.SSN)]],
        residentialAddress: this.#fb.group({
          id: [''],
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: [''],
        }),
        birthplace: this.#fb.group({
          id: [''],
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: [],
        }),
        education: [],
        degree: [],
        profession: [],
        occupation: [],
        studyInstitution: [],
        healthCondition: [],
        dependentsCount: [],
        fatherTribeName: [],
        motherTribeName: [],
        isWillingToReturnToHomeland: [false],
        returnToHomelandComment: [],
        needsFinancialAssistance: [false],
        financialAssistanceNeedComment: [],
        isWillingToProvideFinancialAssistance: [false],
        financialAssistanceOfferComment: [],
        hasPropertyInArtsakh: [false],
      },
      { validators: this.dateRangeValidator },
    );
  }

  get registrationAddress(): FormGroup {
    return this.formGroup?.get('registrationAddress') as FormGroup;
  }

  get residentialAddress(): FormGroup {
    return this.formGroup.get('residentialAddress') as FormGroup;
  }

  get birthplace(): FormGroup {
    return this.formGroup.get('birthplace') as FormGroup;
  }

  private getResolvedId(): string | null {
    const snapshot = this.#route.snapshot;
    const id =
      snapshot.paramMap.get('personId') ??
      snapshot.paramMap.get('id') ??
      snapshot.parent?.paramMap.get('personId') ??
      snapshot.parent?.paramMap.get('id') ??
      snapshot.parent?.parent?.paramMap.get('personId') ??
      snapshot.parent?.parent?.paramMap.get('id') ??
      snapshot.queryParamMap.get('id');
    return id || null;
  }

  buildRegistrationAddressForm() {
    return this.#fb.group({
      id: [''],
      republicId: ['', Validators.required],
      provinceId: ['', Validators.required],
      communityId: ['', Validators.required],
      streetAndNumber: [''],
    });
  }

  dateRangeValidator(group: any): ValidationErrors | null {
    const fromCtrl = group.get('documentIssueDate');
    const toCtrl = group.get('documentExpiryDate');
    const from = fromCtrl?.value;
    const to = toCtrl?.value;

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

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    this.submitted.set(true);
    this.proceedWithSave().subscribe();
  }

  onStep1Continue() {
    const isLocalCitizen = this.formGroup.get('isLocalCitizen')?.value;
    const socialCardCtrl = this.formGroup.get('socialCard');

    if (isLocalCitizen) {
      this.updateStepInUrl(1);
      return;
    }

    if (!isLocalCitizen && socialCardCtrl?.invalid) {
      socialCardCtrl.markAsTouched();
      return;
    }

    const socialCard = socialCardCtrl?.value;

    this.isLoading.set(true);
    this.#peopleQueries
      .peopleQueries_CheckSocialCard(socialCard, this.personId())
      .pipe(
        takeUntil(this._onDestroy),
        switchMap((response) => {
          this.isLoading.set(false);

          if (response.hasUser) {
            socialCardCtrl?.setErrors({ userExists: true });
            return EMPTY;
          }

          const existingPersonId = response.personId;
          if (existingPersonId && existingPersonId !== this.personId()) {
            const dialogRef = this.#dialog.open(ConfirmDialogComponent, {
              data: {
                message: this.#translate.instant('messages.personAlreadyExistsMergePrompt'),
              },
            });

            return dialogRef.afterClosed().pipe(
              switchMap((result) => {
                if (result) {
                  this.isLoading.set(true);
                  return this.#peopleCommands
                    .peopleCommands_SelfMerge(this.personId(), socialCard)
                    .pipe(
                      switchMap(() => {
                        const urlId = this.getResolvedId();
                        return this.#peopleQueries.peopleQueries_GetPersonStep2DataById(
                          urlId || null,
                          undefined,
                        );
                      }),
                      tap((res: PersonStep2DataResponse) => {
                        const newId = existingPersonId;
                        this.personId.set(newId);

                        this.#router.navigate([], {
                          relativeTo: this.#route,
                          queryParams: { step: 1, id: newId },
                          queryParamsHandling: 'merge',
                        });

                        this.hasVerificationProgress = false;
                        if (res.verificationStatus != VerificationStatus.None) {
                          this.addAdditionalControls();
                          this.subscribeToLanguageChanges();
                        }
                        this.patchFormValues(res as any);
                        this.personFiles = res.personFiles;

                        this.#snackbar.success(this.#translate.instant('messages.mergeSucceeded'));
                      }),
                      catchError((err) => {
                        if (err.status !== 0) {
                          this.#snackbar.error(
                            err.message || this.#translate.instant('messages.mergeFailed'),
                          );
                        }
                        return EMPTY;
                      }),
                      finalize(() => this.isLoading.set(false)),
                    );
                }
                return EMPTY;
              }),
            );
          } else {
            this.updateStepInUrl(1);
            return EMPTY;
          }
        }),
        catchError((err) => {
          this.isLoading.set(false);
          if (err.status !== 0) {
            this.#snackbar.error(
              err.message || this.#translate.instant('messages.checkSocialCardFailed'),
            );
          }
          return EMPTY;
        }),
      )
      .subscribe();
  }

  formatDate(val: any): string | undefined {
    if (!val) return undefined;
    if (typeof val.toISOString === 'function') {
      const iso = val.toISOString();
      if (!iso || iso.startsWith('0001-') || iso.startsWith('0000-') || iso.startsWith('-'))
        return undefined;
      return iso;
    }
    if (typeof val === 'string') {
      const d = new Date(val);
      return isNaN(d.getTime()) || d.getFullYear() <= 1 ? undefined : d.toISOString();
    }
    return undefined;
  }

  proceedWithSave() {
    let request$: any;

    const isCustomer = this.#userStateService.user()?.roles?.includes('Customer');
    const idToSend = isCustomer ? null : this.personId();

    const isWillingToReturnToHomeland =
      this.formGroup.get('isWillingToReturnToHomeland')?.value ?? false;
    const needsFinancialAssistance = this.formGroup.get('needsFinancialAssistance')?.value ?? false;
    const isWillingToProvideFinancialAssistance =
      this.formGroup.get('isWillingToProvideFinancialAssistance')?.value ?? false;

    const returnToHomelandComment = isWillingToReturnToHomeland
      ? this.formGroup.get('returnToHomelandComment').value
      : null;
    const financialAssistanceNeedComment = needsFinancialAssistance
      ? this.formGroup.get('financialAssistanceNeedComment').value
      : null;
    const financialAssistanceOfferComment = isWillingToProvideFinancialAssistance
      ? this.formGroup.get('financialAssistanceOfferComment').value
      : null;

    if (!this.hasVerificationProgress) {
      request$ = this.#peopleCommands.peopleCommands_CompleteProfile(
        idToSend,
        !(this.formGroup.get('isLocalCitizen')?.value ?? false),
        (!this.formGroup.get('isLocalCitizen')?.value
          ? this.formGroup.get('socialCard')?.value
          : null) || null,
        this.formGroup.get('identityDocumentType')?.value,
        this.formGroup.get('identityDocumentNumber')?.value,
        this.formatDate(this.formGroup.get('documentIssueDate')?.value),
        this.formatDate(this.formGroup.get('documentExpiryDate')?.value),
        this.formGroup.get('documentIssuer')?.value,
        this.formGroup.get('gender')?.value,
        this.formGroup.get('addressMatches')?.value ?? false,
        this.formGroup.get('registrationAddress')?.get('id')?.value || null,
        this.formGroup.get('registrationAddress')?.get('republicId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('provinceId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('communityId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('streetAndNumber')?.value || null,
        this.formGroup.get('residentialAddress')?.get('id')?.value,
        this.formGroup.get('residentialAddress')?.get('republicId')?.value,
        this.formGroup.get('residentialAddress')?.get('provinceId')?.value,
        this.formGroup.get('residentialAddress')?.get('communityId')?.value,
        this.formGroup.get('residentialAddress')?.get('streetAndNumber')?.value,
        this.formGroup.get('birthplace')?.get('id')?.value,
        this.formGroup.get('birthplace')?.get('republicId')?.value,
        this.formGroup.get('birthplace')?.get('provinceId')?.value,
        this.formGroup.get('birthplace')?.get('communityId')?.value,
        this.formGroup.get('birthplace')?.get('streetAndNumber')?.value,
        this.formGroup.get('education')?.value,
        this.formGroup.get('degree')?.value,
        this.formGroup.get('profession')?.value,
        this.formGroup.get('occupation')?.value,
        this.formGroup.get('studyInstitution')?.value,
        this.formGroup.get('healthCondition')?.value,
        this.formGroup.get('dependentsCount')?.value,
        this.formGroup.get('fatherTribeName')?.value,
        this.formGroup.get('motherTribeName')?.value,
        isWillingToReturnToHomeland,
        returnToHomelandComment,
        needsFinancialAssistance,
        financialAssistanceNeedComment,
        isWillingToProvideFinancialAssistance,
        financialAssistanceOfferComment,
        this.formGroup.get('hasPropertyInArtsakh')?.value ?? false,
        [],
      );
    } else {
      request$ = this.#peopleCommands.peopleCommands_UpdatePerson(
        idToSend,
        this.formGroup.get('language')?.value,
        this.formGroup.get('firstName')?.value,
        this.formGroup.get('lastName')?.value,
        this.formGroup.get('middleName')?.value,
        this.formatDate(this.formGroup.get('birthdate')?.value),
        !(this.formGroup.get('isLocalCitizen')?.value ?? false),
        (!this.formGroup.get('isLocalCitizen')?.value
          ? this.formGroup.get('socialCard')?.value
          : null) || null,
        this.formGroup.get('identityDocumentType')?.value,
        this.formGroup.get('identityDocumentNumber')?.value,
        this.formatDate(this.formGroup.get('documentIssueDate')?.value),
        this.formatDate(this.formGroup.get('documentExpiryDate')?.value),
        this.formGroup.get('documentIssuer')?.value,
        this.formGroup.get('gender')?.value,
        this.formGroup.get('addressMatches')?.value ?? false,
        this.formGroup.get('registrationAddress')?.get('id')?.value,
        this.formGroup.get('registrationAddress')?.get('republicId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('provinceId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('communityId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('streetAndNumber')?.value || null,
        this.formGroup.get('residentialAddress')?.get('id')?.value,
        this.formGroup.get('residentialAddress')?.get('republicId')?.value,
        this.formGroup.get('residentialAddress')?.get('provinceId')?.value,
        this.formGroup.get('residentialAddress')?.get('communityId')?.value,
        this.formGroup.get('residentialAddress')?.get('streetAndNumber')?.value,
        this.formGroup.get('birthplace')?.get('id')?.value,
        this.formGroup.get('birthplace')?.get('republicId')?.value,
        this.formGroup.get('birthplace')?.get('provinceId')?.value,
        this.formGroup.get('birthplace')?.get('communityId')?.value,
        this.formGroup.get('birthplace')?.get('streetAndNumber')?.value,
        this.formGroup.get('education')?.value,
        this.formGroup.get('degree')?.value,
        this.formGroup.get('profession')?.value,
        this.formGroup.get('occupation')?.value,
        this.formGroup.get('studyInstitution')?.value,
        this.formGroup.get('healthCondition')?.value,
        this.formGroup.get('dependentsCount')?.value,
        this.formGroup.get('fatherTribeName')?.value,
        this.formGroup.get('motherTribeName')?.value,
        isWillingToReturnToHomeland,
        returnToHomelandComment,
        needsFinancialAssistance,
        financialAssistanceNeedComment,
        isWillingToProvideFinancialAssistance,
        financialAssistanceOfferComment,
        this.formGroup.get('hasPropertyInArtsakh')?.value ?? false,
        [],
      );
    }

    return request$.pipe(
      takeUntil(this._onDestroy),
      tap((_) => {
        this.#snackbar.success(this.#translate.instant('messages.dataRegistrationSucceeded'));

        if (this.hasVerificationProgress) {
          const firstName = this.formGroup.get('firstName')?.value;
          const lastName = this.formGroup.get('lastName')?.value;
          const language = this.formGroup.get('language')?.value;

          this.#userStateService.updateName(firstName, lastName);
          this.#userStateService.updateLanguage(language);
        }
        this.submitted.set(false);
        if (this.#router.url.includes('/admin')) {
          this.#router.navigate(['../'], { relativeTo: this.#route });
        } else {
          this.#router.navigate(['/person-details']);
        }
      }),
      catchError((res) => {
        if (res.errors && Object.keys(res.errors).length > 0) {
          const mappedErrors: Record<string, string[]> = {};
          Object.keys(res.errors).forEach((key) => {
            let errors = res.errors[key];
            if (Array.isArray(errors) && errors.includes('SocialCardLinkedRelationships')) {
              this.#snackbar.error(
                this.#translate.instant('validationMessages.SocialCardLinkedRelationships'),
              );
              errors = errors.filter((e) => e !== 'SocialCardLinkedRelationships');
            }

            if (errors.length > 0) {
              const newKey = key.replace('identity.', '').replace('Identity.', '');
              mappedErrors[newKey] = errors;
            }
          });

          if (Object.keys(mappedErrors).length > 0) {
            this.#serverErrorHandler.handleServerError(mappedErrors, this.formGroup);
          }
        } else if (res.status !== 0) {
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.dataRegistrationFailed'),
          );
        }
        this.submitted.set(false);
        return EMPTY;
      }),
    );
  }

  handleFiles(files: FileParameter[]) {
    this.files = files;
    this.filesAreRequiredError = this.files.length === 0 && this.personFiles.length === 0;
  }

  originalValidatorsMap = new Map<string, ValidatorFn | ValidatorFn[] | null>();

  private setupConditionalValidators(): void {
    if (this.hasVerificationProgress) {
      this.subscribeToLanguageChanges();
    }

    this.formGroup?.get('isLocalCitizen').valueChanges.subscribe((value) => {
      const showSocialCard = !value;
      if (showSocialCard) {
        this.formGroup.get('socialCard')?.enable();
        this.formGroup
          .get('socialCard')
          ?.setValidators([Validators.required, Validators.pattern(ValidationPatterns.SSN)]);
      } else {
        this.formGroup.get('socialCard')?.disable();
        this.formGroup.get('socialCard')?.setValue('');
        this.formGroup.get('socialCard')?.clearValidators();
      }
      this.formGroup.get('socialCard')?.updateValueAndValidity();
    });

    this.formGroup
      .get('addressMatches')
      .valueChanges.pipe(
        takeUntil(this._onDestroy),
        tap((res) => {
          if (res) {
            if (!!this.formGroup.get('registrationAddress')) {
              this.formGroup.removeControl('registrationAddress');
            }
          } else {
            this.formGroup.addControl('registrationAddress', this.buildRegistrationAddressForm());
          }
        }),
      )
      .subscribe();
  }

  deleteFile(id: string) {
    let command = new DeletePersonFileCommand();
    command.fileMetadataId = id;
    this.isLoading.set(true);

    this.#personFile
      .personFiles_Delete(command)
      .pipe(
        takeUntil(this._onDestroy),
        tap((_) => {
          this.personFiles = this.personFiles.filter((pf) => pf.id != id);
          this.isLoading.set(false);
          this.#snackbar.success(this.#translate.instant('messages.fileDeleted'));
        }),
        catchError((res) => {
          this.isLoading.set(false);
          if (res.status !== 0 && !res.errors)
            this.#snackbar.error(
              res.message || this.#translate.instant('messages.fileDeleteFailed'),
            );
          return EMPTY;
        }),
      )
      .subscribe();
  }

  addAdditionalControls() {
    const required = this.hasVerificationProgress ? [Validators.required] : [];
    this.formGroup.addControl('language', this.#fb.control('', required));
    this.formGroup.addControl('firstName', this.#fb.control('', required));
    this.formGroup.addControl('lastName', this.#fb.control('', required));
    this.formGroup.addControl('middleName', this.#fb.control('', required));
    this.formGroup.addControl('birthdate', this.#fb.control('', required));
  }

  subscribeToLanguageChanges() {
    this.formGroup
      .get('language')
      .valueChanges.pipe(
        takeUntil(this._onDestroy),
        tap((res) => {
          if (this.formGroup.get('language').dirty) {
            this.formGroup.get('firstName').reset();
            this.formGroup.get('lastName').reset();
            this.formGroup.get('middleName').reset();
          }

          const validators = [
            this.#whiteSpace.noWhitespaceValidator,
            this.#languageValidator.getPattern(res),
          ];

          if (this.hasVerificationProgress) {
            validators.push(Validators.required);
          }

          this.formGroup.get('firstName').setValidators(validators);
          this.formGroup.get('lastName').setValidators(validators);
          this.formGroup.get('middleName').setValidators(validators);

          this.formGroup.get('firstName').updateValueAndValidity({ emitEvent: false });
          this.formGroup.get('lastName').updateValueAndValidity({ emitEvent: false });
          this.formGroup.get('middleName').updateValueAndValidity({ emitEvent: false });
        }),
      )
      .subscribe();
  }

  patchFormValues(data: PersonDetailResponse) {
    this.formGroup.patchValue(data);
    if (data.isLocalCitizen !== undefined && data.isLocalCitizen !== null) {
      this.formGroup.get('isLocalCitizen').patchValue(!data.isLocalCitizen);
    }
    this.formGroup.get('hasPropertyInArtsakh').patchValue(data.hasPropertyInArtsakh ?? false);
    this.formGroup
      .get('needsFinancialAssistance')
      .patchValue(data.needsFinancialAssistance ?? false);
    this.formGroup
      .get('isWillingToReturnToHomeland')
      .patchValue(data.isWillingToReturnToHomeland ?? false);
    this.formGroup
      .get('isWillingToProvideFinancialAssistance')
      .patchValue(data.isWillingToProvideFinancialAssistance ?? false);
    this.formGroup.get('residentialAddress').patchValue(data.residentialAddressResponse);
    this.formGroup.get('birthplace').patchValue(data.birthplaceResponse);
    this.formGroup
      .get('identityDocumentType')
      .patchValue(
        !!data.identityDocumentType ? data.identityDocumentType : IdentityDocumentType.Passport,
      );

    if (!data.addressMatches) {
      this.formGroup.addControl('registrationAddress', this.buildRegistrationAddressForm());
      this.formGroup.get('registrationAddress').patchValue(data.registrationAddressResponse);
    }
  }

  subscribeToDocumentTypeChanges() {
    this.formGroup
      .get('identityDocumentType')
      .valueChanges.pipe(
        takeUntil(this._onDestroy),
        tap((res) => {
          if (res == IdentityDocumentType.BirthCertificate) {
            this.formGroup.removeControl('documentIssuer');
            this.formGroup.removeControl('documentExpiryDate');
          } else {
            this.formGroup.addControl(
              'documentIssuer',
              new FormControl('', [Validators.required, this.#whiteSpace.noWhitespaceValidator]),
            );
            this.formGroup.addControl(
              'documentExpiryDate',
              new FormControl('', Validators.required),
            );
          }
        }),
      )
      .subscribe();
  }

  onStepChange(event: StepperSelectionEvent) {
    this.updateStepInUrl(event.selectedIndex);
  }

  private updateStepInUrl(step: number) {
    this.#router.navigate([], {
      relativeTo: this.#route,
      queryParams: { step },
      queryParamsHandling: 'merge',
    });
  }

  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;
  protected readonly RepublicFilter = RepublicFilter;
  protected readonly Language = Language;
}
