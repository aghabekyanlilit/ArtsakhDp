import {Component, inject, OnInit, signal} from '@angular/core';
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {NgForOf, NgIf} from "@angular/common";
import {FileSelectorComponent} from "../../shared/file-selector/file-selector.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatDatepickerModule} from "@angular/material/datepicker";
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatRadioButton, MatRadioGroup} from "@angular/material/radio";
import {MatSelectModule} from "@angular/material/select";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormBuilder, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators} from "@angular/forms";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {
  DeletePersonFileCommand,
  FamilyMemberDetailResponse,
  FileMetadataResponse,
  FileParameter,
  Gender,
  IdentityDocumentType,
  Language, PersonFilesClient,
  PersonRelationshipsClient,
  RelationshipType,
  RepublicFilter
} from "../../web-api-client";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {LanguageValidatorService} from "../../core/services/language-validator.service";
import {LoaderComponent} from "../../shared/loader/loader.component";
import {EMPTY, finalize, Subject, take, takeUntil} from "rxjs";
import {PeopleService} from "../../admin/people/people.service";
import {ActivatedRoute, Router} from "@angular/router";
import {animate, style, transition, trigger} from "@angular/animations";
import {FileViewComponent} from "../../shared/file-view/file-view.component";
import {catchError, map, tap} from "rxjs/operators";
import {SnackbarService} from "../../core/services/snackbar.service";
import { ServerErrorHandlerService } from '../../core/services/server-error-handler.service';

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
    NgForOf
  ],
  templateUrl: './family-member-update.component.html',
  styleUrl: './family-member-update.component.css',
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [style({opacity: 0}), animate('300ms ease-in', style({opacity: 1}))]),
      transition(':leave', [animate('200ms ease-out', style({opacity: 0}))]),
    ])
  ]
})
export class FamilyMemberUpdateComponent implements OnInit {
  formGroup: FormGroup;
  filesAreRequiredError = false;
  files: FileParameter[] = [];
  personFiles: FileMetadataResponse[] = [];

  private _onDestroy = new Subject<void>();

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

  relationshipTypes = Object.keys(RelationshipType).filter(key => !isNaN(Number(key)));

  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  currentLanguage = this.#languageService.currentLanguageEnum;
  selectedLanguage = this.#languageService.currentLanguage[0].toUpperCase() + this.#languageService.currentLanguage.slice(1);

  isLoading = signal(true);
  toPersonId: string;
  fromPersonId: string;
  //for birthdate picker
  readonly maxDate = new Date();

  ngOnInit(): void {
    this.buildForm();
    this.#route.data.pipe(
      takeUntil(this._onDestroy),
      take(1),
      map(x => x.data),
      tap((data: FamilyMemberDetailResponse) => {
        this.personFiles = data.personFiles;
        this.selectedLanguage = this.#languageService.convertEnumToString(data.language);
        this.formGroup.patchValue(data);
        this.formGroup.get('registrationAddress').patchValue(data.registrationAddressResponse);
        this.formGroup.get('residentialAddress').patchValue(data.residentialAddressResponse);
        this.formGroup.get('birthplace').patchValue(data.birthplaceResponse);
      }),
      finalize(() => this.isLoading.set(false)),
      catchError(err => {
        return EMPTY;
      })
    ).subscribe();

    this.#route.params
      .pipe(
        takeUntil(this._onDestroy),
        tap((params: any) => {
          this.toPersonId = params.toPersonId;
        })
      )
      .subscribe();

    this.#route.queryParams
      .pipe(
        takeUntil(this._onDestroy),
        tap((query: any) => {
          this.fromPersonId = query.fromPersonId ?? null;
        })
      )
      .subscribe();

    this.setupConditionalValidators();
  }

  buildForm(data?: FamilyMemberDetailResponse): any {
    this.formGroup = this.#fb.group({
        language: ['', Validators.required],
        relationshipType: ['', Validators.required],
        firstName: ['', [Validators.required, this.#languageValidator.getPattern(Language[this.selectedLanguage])]],
        lastName: [data?.lastName, [Validators.required, this.#languageValidator.getPattern(Language[this.selectedLanguage])]],
        middleName: [data?.middleName, [Validators.required, this.#languageValidator.getPattern(Language[this.selectedLanguage])]],
        tribeName: [data?.tribeName, Validators.required],
        birthdate: [data?.birthdate, Validators.required],
        isLocalCitizen: [data?.isLocalCitizen],
        socialCard: [data?.socialCard],
        identityDocumentType: [data?.identityDocumentType, Validators.required],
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
          streetAndNumber: [data?.registrationAddressResponse?.streetAndNumber]
        }),
        residentialAddress: this.#fb.group({
          id: [data?.residentialAddressResponse?.id],
          republicId: [data?.residentialAddressResponse.republicId, Validators.required],
          provinceId: [data?.residentialAddressResponse.provinceId, Validators.required],
          communityId: [data?.residentialAddressResponse.communityId, Validators.required],
          streetAndNumber: [data?.residentialAddressResponse.streetAndNumber]
        }),
        birthplace: this.#fb.group({
          id: [data?.birthplaceResponse?.id],
          republicId: [data?.birthplaceResponse.republicId, Validators.required],
          provinceId: [data?.birthplaceResponse.provinceId, Validators.required],
          communityId: [data?.birthplaceResponse.communityId, Validators.required],
          streetAndNumber: [data?.birthplaceResponse.streetAndNumber]
        }),
        education: [data?.education],
        degree: [data?.degree],
        profession: [data?.profession],
        occupation: [data?.occupation],
        studyInstitution: [data?.studyInstitution],
        healthCondition: [data?.healthCondition],
        dependentsCount: [data?.dependentsCount]
      },
      {validators: this.dateRangeValidator}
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
    this.formGroup?.get('identityDocumentType')?.valueChanges.subscribe(value => {
      if (value === IdentityDocumentType.Passport) {
        this.formGroup.get('documentExpiryDate')?.setValidators(Validators.required);
        this.formGroup.get('documentIssuer')?.setValidators(Validators.required);
      } else {
        this.formGroup.get('documentExpiryDate')?.clearValidators();
        this.formGroup.get('documentIssuer')?.clearValidators();
        this.formGroup.get('documentExpiryDate')?.reset();
        this.formGroup.get('documentIssuer')?.reset();
      }
      this.formGroup?.get('documentExpiryDate').updateValueAndValidity();
      this.formGroup?.get('documentIssuer').updateValueAndValidity();
    });

    this.formGroup?.get('language')?.valueChanges.subscribe(() => {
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

    //social card validation
    this.formGroup?.get('isLocalCitizen').valueChanges.subscribe(value => {
      if (value) {
        this.formGroup.get('socialCard')?.setValidators([Validators.required]);
      } else {
        this.formGroup.get('socialCard')?.clearValidators();
        this.formGroup.get('socialCard')?.updateValueAndValidity();
      }
    });
    //registration address validation
    const addressMatchesControl = this.formGroup?.get('addressMatches');
    const registrationAddressGroup = this.formGroup?.get('registrationAddress') as FormGroup;

    const toggleValidators = (addressMatches: boolean) => {
      Object.entries(registrationAddressGroup?.controls).forEach(([key, control]) => {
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

  handleFiles(files: FileParameter[]) {
    this.files = files;
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    this.#personRelationships.personRelationships_UpdateFamilyMemberRelationship(
      this.fromPersonId,
      this.toPersonId,
      this.formGroup.get('language').value,
      this.formGroup.get('firstName').value,
      this.formGroup.get('lastName').value,
      this.formGroup.get('middleName').value,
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
      this.formGroup.get('registrationAddress')?.get('id')?.value || null,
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
      this.formGroup.get('relationshipType').value,
      this.files
    ).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.#snackbar.success(this.#translate.instant('messages.updateSucceeded'))
        this.#router.navigate([
          this.fromPersonId ? `admin/family/${this.fromPersonId}` : 'family'
        ]);
      }),
      catchError(res => {
        this.#serverErrorHandler.handleServerError(res, this.formGroup);
        this.#snackbar.error(res.message || this.#translate.instant('messages.updateFailed'));
        return EMPTY;

      })
    ).subscribe();
  }

  deleteFile(id: string){
    let command = new DeletePersonFileCommand();
    command.personId = this.toPersonId;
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

  protected readonly RelationshipType = RelationshipType;
  protected readonly Language = Language;
  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;
  protected readonly RepublicFilter = RepublicFilter;
}
