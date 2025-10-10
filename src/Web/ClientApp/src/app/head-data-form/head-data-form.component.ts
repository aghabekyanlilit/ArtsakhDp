import {Component, inject, OnInit, signal, ViewEncapsulation} from '@angular/core';
import {MatRadioModule} from '@angular/material/radio';
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInputModule} from "@angular/material/input";
import {MatIconModule} from "@angular/material/icon";
import {MatSelectModule} from "@angular/material/select";
import {MatDatepickerModule} from '@angular/material/datepicker';
import {AddressFormComponent} from "../shared/address-form/address-form.component";
import {MatCheckboxModule} from '@angular/material/checkbox';
import {MatButton} from "@angular/material/button";
import {
  FormBuilder,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from "@angular/forms";
import { NgIf, NgForOf } from "@angular/common";
import {animate, style, transition, trigger} from "@angular/animations";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {catchError, map, switchMap, tap} from "rxjs/operators";
import {EMPTY, Subject, take, takeUntil} from "rxjs";
import { SnackbarService } from "../core/services/snackbar.service";
import {ActivatedRoute, Router} from "@angular/router";
import {OidcSecurityService} from "angular-auth-oidc-client";
import {
  DeletePersonFileCommand,
  FileMetadataResponse,
  FileParameter,
  Gender,
  IdentityDocumentType,
  PeopleClient,
  PersonFilesClient,
  RepublicFilter,
  PersonDetailResponse,
  VerificationStatus,
  Language
} from "../web-api-client";
import {FileSelectorComponent} from "../shared/file-selector/file-selector.component";
import {FileViewComponent} from "../shared/file-view/file-view.component";
import {LoaderComponent} from "../shared/loader/loader.component";
import { LanguageValidatorService } from "../core/services/language-validator.service";
import { UserStateService } from "../core/services/user-state.service";

@Component({
  selector: 'app-head-data-form',
  standalone: true,
  imports: [MatRadioModule, MatFormFieldModule, MatInputModule, MatIconModule, MatSelectModule, MatDatepickerModule,
    AddressFormComponent, MatCheckboxModule, MatButton, FormsModule, ReactiveFormsModule, NgIf, TranslatePipe, FileSelectorComponent, FileViewComponent, LoaderComponent, NgForOf],
  templateUrl: './head-data-form.component.html',
  styleUrl: './head-data-form.component.css',
  encapsulation: ViewEncapsulation.None,
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [style({opacity: 0}), animate('300ms ease-in', style({opacity: 1}))]),
      transition(':leave', [animate('200ms ease-out', style({opacity: 0}))]),
    ])
  ]
})
export class HeadDataFormComponent implements OnInit {

  formGroup: FormGroup;
  #person = inject(PeopleClient);
  #personFile = inject(PersonFilesClient);
  #fb = inject(FormBuilder);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #router = inject(Router);
  #route = inject(ActivatedRoute);
  #languageValidator = inject(LanguageValidatorService);
  #userStateService = inject(UserStateService);

  hasVerificationProgress = false;

  private _onDestroy = new Subject<void>();
  oidcSecurityService = inject(OidcSecurityService);
  files: FileParameter[] = [];
  personFiles: FileMetadataResponse[] = [];
  filesAreRequiredError = false;
  isLoading = signal<boolean>(false)
  personId = signal<string | null>(null);
  //for issue date picker
  readonly maxDate = new Date();

  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));

  ngOnInit(): void {
    this.#route.queryParams
      .pipe(
        takeUntil(this._onDestroy),
        tap(params => this.personId.set(params['id'] ?? null)),
        switchMap(() => this.#route.data.pipe(take(1), map(x => x.data)))
      )
      .subscribe((data: PersonDetailResponse) => {
        this.personFiles = data.personFiles;
        this.buildForm(data);
        this.hasVerificationProgress = data.verificationStatus != VerificationStatus.None;
      });

    this.setupConditionalValidators();
    this.formGroup.get('documentIssueDate')?.valueChanges.subscribe(() => {
      this.formGroup.updateValueAndValidity();
    });
    this.formGroup.get('documentExpiryDate')?.valueChanges.subscribe(() => {
      this.formGroup.updateValueAndValidity();
    });
  }

  buildForm(data?: PersonDetailResponse) {
    this.formGroup = this.#fb.group({
        identityDocumentType: [data?.identityDocumentType || IdentityDocumentType.Passport, Validators.required],
        identityDocumentNumber: [data?.identityDocumentNumber, Validators.required],
        documentIssueDate: [data?.documentIssueDate, Validators.required],
        documentExpiryDate: [data?.documentExpiryDate, Validators.required],
        documentIssuer: [data?.documentIssuer, Validators.required],
        gender: [data?.gender, Validators.required],
        addressMatches: [data?.addressMatches],
        registrationAddress: this.#fb.group({
          id: [data?.registrationAddressResponse?.id],
          republicId: [data?.registrationAddressResponse?.republicId, Validators.required],
          provinceId: [data?.registrationAddressResponse?.provinceId, Validators.required],
          communityId: [data?.registrationAddressResponse?.communityId, Validators.required],
          streetAndNumber: [data?.registrationAddressResponse?.streetAndNumber],
        }),
      residentialAddress: this.#fb.group({
          id: [data?.residentialAddressResponse?.id],
          republicId: [data?.residentialAddressResponse?.republicId, Validators.required],
          provinceId: [data?.residentialAddressResponse?.provinceId, Validators.required],
          communityId: [data?.residentialAddressResponse?.communityId, Validators.required],
          streetAndNumber: [data?.residentialAddressResponse?.streetAndNumber]
        }),
      birthplace: this.#fb.group({
          id: [data?.birthplaceResponse?.id],
          republicId: [data?.birthplaceResponse?.republicId, Validators.required],
          provinceId: [data?.birthplaceResponse?.provinceId, Validators.required],
          communityId: [data?.birthplaceResponse?.communityId, Validators.required],
          streetAndNumber: [data?.birthplaceResponse?.streetAndNumber]
        }),
        education: [data?.education],
        degree: [data?.degree],
        profession: [data?.profession],
        occupation: [data?.occupation],
        studyInstitution: [data?.studyInstitution],
        healthCondition: [data?.healthCondition],
        dependentsCount: [data?.dependentsCount],
        tribeName: [data?.tribeName, Validators.required],
        isWillingToReturnToHomeland: [data?.isWillingToReturnToHomeland ?? false],
        returnToHomelandComment: [data?.returnToHomelandComment],
        needsFinancialAssistance: [data?.needsFinancialAssistance ?? false],
        financialAssistanceNeedComment: [data?.financialAssistanceNeedComment],
        isWillingToProvideFinancialAssistance: [data?.isWillingToProvideFinancialAssistance ?? false],
        financialAssistanceOfferComment: [data?.financialAssistanceOfferComment],
        hasPropertyInArtsakh: [data?.hasPropertyInArtsakh ?? false]
      },
      {validators: this.dateRangeValidator}
    );

    if (data?.verificationStatus) {
      this.formGroup.addControl('language', this.#fb.control(data?.language, Validators.required));
      this.formGroup.addControl('firstName', this.#fb.control(data?.firstName, Validators.required));
      this.formGroup.addControl('lastName', this.#fb.control(data?.lastName, Validators.required));
      this.formGroup.addControl('middleName', this.#fb.control(data?.middleName, Validators.required));
      this.formGroup.addControl('isLocalCitizen', this.#fb.control(data?.isLocalCitizen));
      this.formGroup.addControl('socialCard', this.#fb.control(data?.socialCard));
      this.formGroup.addControl('birthdate', this.#fb.control(data?.birthdate, Validators.required));
    }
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

  dateRangeValidator(group: any): ValidationErrors | null {
    const fromCtrl = group.get('documentIssueDate');
    const toCtrl = group.get('documentExpiryDate');
    const from = fromCtrl?.value;
    const to = toCtrl?.value;

    if (from && to && from > to) {
      fromCtrl?.setErrors({fromAfterTo: true});
      toCtrl?.setErrors({toBeforeFrom: true});
      return {dateRangeInvalid: true};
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
      if (this.files.length === 0)
        this.filesAreRequiredError = true;
      return;
    }

    let request$: any;

    const isWillingToReturnToHomeland = this.formGroup.get('isWillingToReturnToHomeland').value;
    const needsFinancialAssistance = this.formGroup.get('needsFinancialAssistance').value;
    const isWillingToProvideFinancialAssistance = this.formGroup.get('isWillingToProvideFinancialAssistance').value;

    const returnToHomelandComment = isWillingToReturnToHomeland ? this.formGroup.get('returnToHomelandComment').value : null;
    const financialAssistanceNeedComment = needsFinancialAssistance ? this.formGroup.get('financialAssistanceNeedComment').value : null;
    const financialAssistanceOfferComment = isWillingToProvideFinancialAssistance ? this.formGroup.get('financialAssistanceOfferComment').value : null;

    if (!this.hasVerificationProgress) {
      request$ = this.#person.people_CompleteProfile(
        this.formGroup.get('identityDocumentType').value,
        this.formGroup.get('identityDocumentNumber').value,
        this.formGroup.get('documentIssueDate').value?.toISOString(),
        this.formGroup.get('documentExpiryDate').value?.toISOString(),
        this.formGroup.get('documentIssuer').value,
        this.formGroup.get('gender').value,
        this.formGroup.get('addressMatches').value,
        null,
        this.formGroup.get('registrationAddress')?.get('republicId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('provinceId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('communityId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('streetAndNumber')?.value || null,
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
        this.formGroup.get('tribeName').value,
        isWillingToReturnToHomeland,
        returnToHomelandComment,
        needsFinancialAssistance,
        financialAssistanceNeedComment,
        isWillingToProvideFinancialAssistance,
        financialAssistanceOfferComment,
        this.formGroup.get('hasPropertyInArtsakh').value,
        this.files
      );
    } else {
      request$ = this.#person.people_UpdatePerson(
        this.personId(),
        this.formGroup.get('language')?.value,
        this.formGroup.get('firstName')?.value,
        this.formGroup.get('lastName')?.value,
        this.formGroup.get('middleName')?.value,
        this.formGroup.get('isLocalCitizen').value,
        this.formGroup.value.isLocalCitizen && this.formGroup.value.socialCard || null,
        this.formGroup.get('birthdate').value?.toISOString(),
        this.formGroup.get('identityDocumentType').value,
        this.formGroup.get('identityDocumentNumber').value,
        this.formGroup.get('documentIssueDate').value?.toISOString(),
        this.formGroup.get('documentExpiryDate').value?.toISOString(),
        this.formGroup.get('documentIssuer').value,
        this.formGroup.get('gender').value,
        this.formGroup.get('addressMatches').value,
        this.formGroup.get('registrationAddress')?.get('id')?.value,
        this.formGroup.get('registrationAddress')?.get('republicId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('provinceId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('communityId')?.value || null,
        this.formGroup.get('registrationAddress')?.get('streetAndNumber')?.value || null,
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
        this.formGroup.get('tribeName').value,
        isWillingToReturnToHomeland,
        returnToHomelandComment,
        needsFinancialAssistance,
        financialAssistanceNeedComment,
        isWillingToProvideFinancialAssistance,
        financialAssistanceOfferComment,
        this.formGroup.get('hasPropertyInArtsakh').value,
        this.files
      );
    }

    request$.pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.#snackbar.success(this.#translate.instant('messages.dataRegistrationSucceeded'))

        if (this.hasVerificationProgress) {
          const firstName = this.formGroup.get('firstName')?.value;
          const lastName = this.formGroup.get('lastName')?.value;
          const language = this.formGroup.get('language')?.value;

          this.#userStateService.updateName(firstName, lastName);
          this.#userStateService.updateLanguage(language);
        }

        this.#router.navigate(['/'])
      }),
      catchError(res => {
        if (!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.dataRegistrationFailed'));
        return EMPTY
      })
    ).subscribe();
  }

  handleFiles(files: FileParameter[]) {
    this.files = files;
  }

  originalValidatorsMap = new Map<string, ValidatorFn | ValidatorFn[] | null>();

  private setupConditionalValidators(): void {
    if (this.hasVerificationProgress) {
      this.formGroup.get('language')?.valueChanges.subscribe(() => {
        this.formGroup.get('firstName')?.setValidators([
          this.#languageValidator.getPattern(this.formGroup.get('language').value)
        ]);
        this.formGroup.get('firstName')?.updateValueAndValidity();

        this.formGroup.get('lastName')?.setValidators([
          this.#languageValidator.getPattern(this.formGroup.get('language').value)
        ]);
        this.formGroup.get('lastName')?.updateValueAndValidity();

        this.formGroup.get('middleName')?.setValidators([
          this.#languageValidator.getPattern(this.formGroup.get('language').value)
        ]);
        this.formGroup.get('middleName')?.updateValueAndValidity();
      });

      this.formGroup?.get('isLocalCitizen').valueChanges.subscribe(value => {
        if (value) {
          this.formGroup.get('socialCard')?.setValidators([Validators.required]);
        } else {
          this.formGroup.get('socialCard')?.clearValidators();
          this.formGroup.get('socialCard')?.updateValueAndValidity();
        }
      });
    }

    const addressMatchesControl = this.formGroup.get('addressMatches');
    const registrationAddressGroup = this.formGroup.get('registrationAddress') as FormGroup;

    const toggleValidators = (addressMatches: boolean) => {
      Object.entries(registrationAddressGroup.controls).forEach(([key, control]) => {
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
      });
    }
    // Initial state
    toggleValidators(addressMatchesControl?.value);

    // Subscribe to changes
    addressMatchesControl?.valueChanges.subscribe(toggleValidators);
  }

  deleteFile(id: string){
    let command = new DeletePersonFileCommand();
    command.fileMetadataId = id;
    this.isLoading.set(true);

    this.#personFile.personFiles_Delete(command).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.personFiles = this.personFiles.filter(pf => pf.id != id);
        this.isLoading.set(false);
        this.#snackbar.success(this.#translate.instant('messages.fileDeleted'))
      }),
      catchError(res => {
        this.isLoading.set(false);
        if (!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.fileDeleteFailed'));
        return EMPTY
      })
    ).subscribe()
  }

  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;
  protected readonly RepublicFilter = RepublicFilter;
  protected readonly Language = Language;
}
