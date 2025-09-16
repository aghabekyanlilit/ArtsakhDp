import {Component, inject, OnInit} from '@angular/core';
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatDatepickerModule} from "@angular/material/datepicker";
import {MatFormFieldModule, MatSuffix} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatRadioButton, MatRadioGroup} from "@angular/material/radio";
import {MatSelectModule} from "@angular/material/select";
import {DatePipe, NgForOf, NgIf} from "@angular/common";
import {
  FormBuilder,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from "@angular/forms";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {animate, style, transition, trigger} from "@angular/animations";
import {
  FileParameter,
  Gender,
  Language,
  PersonRelationshipsClient,
  RelationshipType,
  IdentityDocumentType, PersonSearchMinimalResponse, RepublicFilter
} from "../../web-api-client";
import {concatMap, EMPTY, filter, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {PeopleService} from "../../admin/people/people.service";
import {SnackbarService} from "../../core/services/snackbar.service";
import {MatCardModule} from "@angular/material/card";
import {MatIcon} from "@angular/material/icon";
import {LanguageSupportService} from "../../core/services/language-support.service";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {ActivatedRoute, Router} from "@angular/router";
import {FileSelectorComponent} from "../../shared/file-selector/file-selector.component";
import {LanguageValidatorService} from "../../core/services/language-validator.service";
import {AttachFamilyMemberDialogComponent} from "../attach-family-member-dialog/attach-family-member-dialog.component";
import {MatDialog} from "@angular/material/dialog";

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
    DatePipe
  ],
  templateUrl: './family-member-form.component.html',
  styleUrl: './family-member-form.component.css',
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [style({opacity: 0}), animate('300ms ease-in', style({opacity: 1}))]),
      transition(':leave', [animate('200ms ease-out', style({opacity: 0}))]),
    ])
  ]
})
export class FamilyMemberFormComponent implements OnInit {
  formGroup: FormGroup;
  ssnSearchValue: string = '';
  #people = inject(PeopleService);
  #fb = inject(FormBuilder);
  #snackbar = inject(SnackbarService);
  #languageService = inject(LanguageSupportService);
  #personRelationships = inject(PersonRelationshipsClient);
  #translate = inject(TranslateService);
  #router = inject(Router);
  #activatedRoute = inject(ActivatedRoute);
  #languageValidator = inject(LanguageValidatorService);
  #dialog = inject(MatDialog);

  private _onDestroy = new Subject<void>();

  relationshipTypes = Object.keys(RelationshipType).filter(key => !isNaN(Number(key)));

  languages = Object.keys(Language).filter(key => !isNaN(Number(key)));
  currentLanguage = this.#languageService.currentLanguageEnum;
  selectedLanguage = this.#languageService.currentLanguage[0].toUpperCase() + this.#languageService.currentLanguage.slice(1);

  files: FileParameter[] = [];
  filesAreRequiredError = false;
  searchResultUser: PersonSearchMinimalResponse;
  userNotFoundMessage: string;

  ngOnInit(): void {
    this.buildForm();
    // document type depends validation
    this.formGroup.get('identityDocumentType')?.valueChanges.subscribe(value => {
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

    //social card validation
    this.formGroup.get('isLocalCitizen').valueChanges.subscribe(value => {
      if(value) {
        this.formGroup.get('socialCard')?.setValidators([Validators.required]);
      } else {
        this.formGroup.get('socialCard')?.clearValidators();
      }
    });

    this.setupConditionalValidators();
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
        language: [Language[this.selectedLanguage], Validators.required],
        relationshipType: ['', Validators.required],
        firstName: ['', [Validators.required, this.#languageValidator.getPattern(Language[this.selectedLanguage])]],
        lastName: ['', [Validators.required, this.#languageValidator.getPattern(Language[this.selectedLanguage])]],
        middleName: ['', [Validators.required, this.#languageValidator.getPattern(Language[this.selectedLanguage])]],
        tribeName: ['', Validators.required],
        birthdate: ['', Validators.required],
        isLocalCitizen: [false],
        socialCard: [''],
        identityDocumentType: [IdentityDocumentType.Passport, Validators.required],
        identityDocumentNumber: ['', Validators.required],
        documentIssueDate: ['', Validators.required],
        documentExpiryDate: [''],
        documentIssuer: [''],
        gender: ['', Validators.required],
        addressMatches: [false],
        registrationAddress: this.#fb.group({
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: ['']
        }),
        residentialAddress: this.#fb.group({
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: ['']
        }),
        birthplace: this.#fb.group({
          republicId: ['', Validators.required],
          provinceId: ['', Validators.required],
          communityId: ['', Validators.required],
          streetAndNumber: ['']
        }),
        education: [],
        degree: [],
        profession: [],
        occupation: [],
        studyInstitution: [],
        healthCondition: [],
        dependentsCount: [],
        isWillingToReturnToHomeland: [],
        returnToHomelandComment: [],
        needsFinancialAssistance: [],
        financialAssistanceNeedComment: [],
        isWillingToProvideFinancialAssistance: [],
        financialAssistanceOfferComment: [],
        hasPropertyInArtsakh: [],
      },
      {validators: this.dateRangeValidator}
    );
  }

  onSubmit() {

    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      if (this.files.length === 0)
        this.filesAreRequiredError = true;
      return;
    }

    this.#personRelationships.personRelationships_AddFamilyMember(
      this.formGroup.get('language').value,
      this.formGroup.get('firstName').value,
      this.formGroup.get('lastName').value,
      this.formGroup.get('middleName').value,
      this.formGroup.get('birthdate').value?.toISOString(),
      this.formGroup.get('isLocalCitizen').value,
      this.formGroup.get('socialCard').value,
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
      this.formGroup.get('isWillingToReturnToHomeland').value,
      this.formGroup.get('returnToHomelandComment').value,
      this.formGroup.get('needsFinancialAssistance').value,
      this.formGroup.get('financialAssistanceNeedComment').value,
      this.formGroup.get('isWillingToProvideFinancialAssistance').value,
      this.formGroup.get('financialAssistanceOfferComment').value,
      this.formGroup.get('hasPropertyInArtsakh').value,
      this.formGroup.get('tribeName').value,
      this.formGroup.get('relationshipType').value,
      this.files
    ).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.#snackbar.success(this.#translate.instant('messages.familyMemberCreateSucceeded'))
        this.#router.navigate(['../'], { relativeTo: this.#activatedRoute })
      }),
      catchError(res => {
        if (!res.errors)
          this.#snackbar.error(res.message || this.#translate.instant('messages.familyMemberCreateFailed'));
        return EMPTY
      })
    ).subscribe();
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


  checkExistingUser() {
    this.searchResultUser = null;
    if (this.ssnSearchValue) {
      this.#people.getBySocialCard(this.currentLanguage, this.ssnSearchValue, '').pipe(
        takeUntil(this._onDestroy),
        tap(res => {
          if (res) {
            this.searchResultUser = res;
          } else{
            this.userNotFoundMessage = this.#translate.instant('messages.userNotFoundWithAddOption');
          }
        }),
        catchError(err => {
          this.userNotFoundMessage = this.#translate.instant('messages.userNotFoundWithAddOption');
          return EMPTY;
        })
      ).subscribe();
    }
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

  attachFamilyMember(personId: string) {
    const dialogRef = this.#dialog.open(AttachFamilyMemberDialogComponent, {
      data: {
        member: this.searchResultUser,
        language: this.currentLanguage
      },
    });
    dialogRef.afterClosed().pipe(
      takeUntil(this._onDestroy),
      filter(res => {
        if (!res?.success && res?.error) {
          this.#snackbar.error(res.error);
          return false; 
        }
        return res?.success;
      }),
      concatMap(_ => {
        this.#router.navigated = false;
        return this.#router.navigate(['family'], {queryParams: this.#activatedRoute.snapshot.queryParams});
      }),
    ).subscribe();
  }

  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;
  protected readonly Language = Language;
  protected readonly RelationshipType = RelationshipType;
  protected readonly RepublicFilter = RepublicFilter;
}
