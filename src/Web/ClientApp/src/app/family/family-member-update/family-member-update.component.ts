import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { DateAdapter } from '@angular/material/core';
import { AddressFormComponent } from '../../shared/address-form/address-form.component';
import { NgForOf, NgIf } from '@angular/common';
import { FileSelectorComponent } from '../../shared/file-selector/file-selector.component';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { MatSelectModule } from '@angular/material/select';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import {
  DeletePersonFileCommand,
  FamilyMemberDetailResponse,
  FileMetadataResponse,
  FileParameter,
  Gender,
  IdentityDocumentType,
  Language,
  PersonFilesClient,
  PersonRelationshipsClient,
  RelationshipType,
  RepublicFilter,
} from '../../web-api-client';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { LanguageValidatorService } from '../../core/services/language-validator.service';
import { LoaderComponent } from '../../shared/loader/loader.component';
import { EMPTY, finalize, Subject, take, takeUntil } from 'rxjs';
import { PeopleService } from '../../admin/people/people.service';
import { ActivatedRoute, Router } from '@angular/router';
import { animate, style, transition, trigger } from '@angular/animations';
import { FileViewComponent } from '../../shared/file-view/file-view.component';
import { catchError, map, tap } from 'rxjs/operators';
import { SnackbarService } from '../../core/services/snackbar.service';
import { ServerErrorHandlerService } from '../../core/services/server-error-handler.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';

@Component({
  selector: 'app-family-member-update',
  standalone: true,
  imports: [
    AddressFormComponent,
    FileSelectorComponent,
    MatButton,
    MatCheckbox,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInput,
    MatRadioButton,
    MatRadioGroup,
    MatSelectModule,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    LoaderComponent,
    FileViewComponent,
    NgIf,
    NgForOf,
  ],
  templateUrl: './family-member-update.component.html',
  styleUrl: './family-member-update.component.css',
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
export class FamilyMemberUpdateComponent implements OnInit {
  private destroyRef = inject(DestroyRef);
  formGroup: FormGroup;
  filesAreRequiredError = false;
  files: FileParameter[] = [];
  personFiles: FileMetadataResponse[] = [];
  #fb = inject(FormBuilder);
  #route = inject(ActivatedRoute);
  #router = inject(Router);
  #languageService = inject(LanguageSupportService);
  #languageValidator = inject(LanguageValidatorService);
  #people = inject(PeopleService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #personRelationships = inject(PersonRelationshipsClient);
  #personFile = inject(PersonFilesClient);
  #serverErrorHandler = inject(ServerErrorHandlerService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #dateAdapter = inject(DateAdapter);

  relationshipTypes = Object.keys(RelationshipType).filter(
    (key) => !isNaN(Number(key)),
  );

  languages = Object.keys(Language).filter((key) => !isNaN(Number(key)));
  currentLanguage = this.#languageService.currentLanguageEnum;
  selectedLanguage =
    this.#languageService.currentLanguage[0].toUpperCase() +
    this.#languageService.currentLanguage.slice(1);

  isLoading = signal(true);
  toPersonId: string;
  fromPersonId: string;
  //for birthdate picker
  readonly maxDate = new Date();

  ngOnInit(): void {
    this.#dateAdapter.setLocale(this.#languageService.localeMappingValue);
    this.#translate.onLangChange
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.#dateAdapter.setLocale(this.#languageService.localeMappingValue);
      });

    this.buildForm();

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
            ?.setValidators(Validators.required);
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


    this.#route.data
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        take(1),
        map((x) => x.data),
        tap((data: FamilyMemberDetailResponse) => {
          this.setupConditionalValidators();
          this.personFiles = data.personFiles;
          this.selectedLanguage = this.#languageService.convertEnumToString(
            data.language,
          );
          this.patchForm(data);
        }),
        finalize(() => this.isLoading.set(false)),
        catchError((err) => {
          return EMPTY;
        }),
      )
      .subscribe();

    this.#route.params
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((params: any) => {
          this.toPersonId = params.toPersonId;
        }),
      )
      .subscribe();

    this.#route.queryParams
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((query: any) => {
          this.fromPersonId = query.fromPersonId ?? null;
        }),
      )
      .subscribe();
  }

  buildForm(data?: FamilyMemberDetailResponse): any {
    this.formGroup = this.#fb.group(
      {
        language: ['', Validators.required],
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
        isLocalCitizen: [''],
        socialCard: [],
        identityDocumentType: ['', Validators.required],
        identityDocumentNumber: ['', Validators.required],
        documentIssueDate: ['', Validators.required],
        gender: ['', Validators.required],
        addressMatches: [''],
        registrationAddress: this.#fb.group({
          id: [''],
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: [''],
        }),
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
          streetAndNumber: [''],
        }),
        education: [''],
        degree: [''],
        profession: [''],
        occupation: [''],
        studyInstitution: [''],
        healthCondition: [''],
        dependentsCount: [''],
      },
      { validators: this.dateRangeValidator },
    );
  }

  get registrationAddress(): FormGroup {
    return this.formGroup?.get('registrationAddress') as FormGroup;
  }

  get residentialAddress(): FormGroup {
    return this.formGroup?.get('residentialAddress') as FormGroup;
  }

  get birthplace(): FormGroup {
    return this.formGroup?.get('birthplace') as FormGroup;
  }

  originalValidatorsMap = new Map<string, ValidatorFn | ValidatorFn[] | null>();

  private setupConditionalValidators(): void {
    this.subscribeToDocumentTypeChanges();
    this.subscribeToLanguageChanges();

    //social card validation
    this.formGroup?.get('isLocalCitizen').valueChanges.subscribe((value) => {
      const showSocialCard = !value;
      if (showSocialCard) {
        this.formGroup.get('socialCard')?.enable();
        this.formGroup
          .get('socialCard')
          ?.setValidators([
            Validators.required,
            Validators.maxLength(10),
            Validators.minLength(10),
          ]);
      } else {
        this.formGroup.get('socialCard')?.disable();
        this.formGroup.get('socialCard')?.setValue('');
        this.formGroup.get('socialCard')?.clearValidators();
      }
      this.formGroup.get('socialCard')?.updateValueAndValidity();
    });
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

  handleFiles(files: FileParameter[]) {
    this.files = files;
    this.filesAreRequiredError =
      this.files.length === 0 && this.personFiles.length === 0;
  }

  onSubmit() {
    if (
      this.formGroup
        .invalid /* || (this.files.length === 0 && this.personFiles.length === 0)*/
    ) {
      this.formGroup.markAllAsTouched();
      //this.filesAreRequiredError = this.files.length === 0 && this.personFiles.length === 0;
      return;
    }

    this.isLoading.set(true);

    this.#personRelationships
      .personRelationships_UpdateFamilyMemberRelationship(
        this.fromPersonId,
        this.toPersonId,
        this.formGroup.get('language').value,
        this.formGroup.get('firstName').value,
        this.formGroup.get('lastName').value,
        this.formGroup.get('middleName').value,
        this.formGroup.get('birthdate').value?.toISOString(),
        !this.formGroup.get('isLocalCitizen').value,
        (!this.formGroup.value.isLocalCitizen &&
          this.formGroup.value.socialCard) ||
          null,
        this.formGroup.get('identityDocumentType').value,
        this.formGroup.get('identityDocumentNumber').value,
        this.formGroup.get('documentIssueDate').value?.toISOString(),
        this.formGroup.get('documentExpiryDate')?.value?.toISOString(),
        this.formGroup.get('documentIssuer')?.value,
        this.formGroup.get('gender').value,
        this.formGroup.get('addressMatches').value,
        this.formGroup.get('registrationAddress')?.get('id')?.value || null,
        this.formGroup.get('registrationAddress')?.get('republicId')?.value ||
          null,
        this.formGroup.get('registrationAddress')?.get('provinceId')?.value ||
          null,
        this.formGroup.get('registrationAddress')?.get('communityId')?.value ||
          null,
        this.formGroup.get('registrationAddress')?.get('streetAndNumber')
          ?.value || null,
        this.formGroup.get('residentialAddress').get('id').value,
        this.formGroup.get('residentialAddress').get('republicId').value,
        this.formGroup.get('residentialAddress').get('provinceId').value,
        this.formGroup.get('residentialAddress').get('communityId').value,
        this.formGroup.get('residentialAddress').get('streetAndNumber').value,
        this.formGroup.get('birthplace').get('id').value,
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
        [], //this.files,
      )
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((_) => {
          this.isLoading.set(false);
          this.#snackbar.success(
            this.#translate.instant('messages.updateSucceeded'),
          );
          this.#router.navigate([
            this.fromPersonId ? `admin/family/${this.fromPersonId}` : 'family',
          ]);
        }),
        catchError((res) => {
          this.isLoading.set(false);
          this.#serverErrorHandler.handleServerError(res, this.formGroup);
          this.#snackbar.error(
            res.message || this.#translate.instant('messages.updateFailed'),
          );
          return EMPTY;
        }),
      )
      .subscribe();
  }

  deleteFile(id: string) {
    let command = new DeletePersonFileCommand();
    command.personId = this.toPersonId;
    command.fileMetadataId = id;
    this.isLoading.set(true);

    this.#personFile
      .personFiles_Delete(command)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((_) => {
          this.personFiles = this.personFiles.filter((pf) => pf.id != id);
          this.isLoading.set(false);
          this.#snackbar.success(
            this.#translate.instant('messages.fileDeleted'),
          );
        }),
        catchError((res) => {
          this.isLoading.set(false);
          if (!res.errors)
            this.#snackbar.error(
              res.message ||
                this.#translate.instant('messages.fileDeleteFailed'),
            );
          return EMPTY;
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

  subscribeToDocumentTypeChanges() {
    this.formGroup
      .get('identityDocumentType')
      .valueChanges.pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((res) => {
          if (res == IdentityDocumentType.BirthCertificate) {
            this.formGroup.removeControl('documentIssuer');
            this.formGroup.removeControl('documentExpiryDate');
          } else {
            this.formGroup.addControl(
              'documentIssuer',
              new FormControl('', Validators.required),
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

  private patchForm(data: FamilyMemberDetailResponse): void {
    this.formGroup.patchValue({
      ...data,
      isLocalCitizen: !data.isLocalCitizen,
      registrationAddress: !data.addressMatches
        ? data.registrationAddressResponse
        : null,
      residentialAddress: data.residentialAddressResponse,
      birthplace: data.birthplaceResponse,
      identityDocumentType: !!data.identityDocumentType
        ? data.identityDocumentType
        : IdentityDocumentType.Passport,
    });
    this.formGroup.get('isLocalCitizen')?.updateValueAndValidity({ emitEvent: true });
  }


  protected readonly RelationshipType = RelationshipType;
  protected readonly Language = Language;
  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;
  protected readonly RepublicFilter = RepublicFilter;
}
