import {Component, inject, OnInit, ViewEncapsulation} from '@angular/core';
import {MatRadioModule} from '@angular/material/radio';
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInputModule} from "@angular/material/input";
import {MatIconModule} from "@angular/material/icon";
import {MatSelectModule} from "@angular/material/select";
import {MatDatepickerModule} from '@angular/material/datepicker';
import {AddressFormComponent} from "../shared/address-form/address-form.component";
import {MatCheckboxModule} from '@angular/material/checkbox';
import {MatButton} from "@angular/material/button";
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {NgIf} from "@angular/common";
import {animate, style, transition, trigger} from "@angular/animations";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {catchError, tap} from "rxjs/operators";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {SnackbarService} from "../core/services/snackbar.service";
import {Router} from "@angular/router";
import {UsersClient} from "../auth-api-client";
import {OidcSecurityService} from "angular-auth-oidc-client";
import {FileParameter, Gender, IdentityDocumentType, Language} from "../web-api-client";
import {FileSelectorComponent} from "../shared/file-selector/file-selector.component";

@Component({
  selector: 'app-head-data-form',
  standalone: true,
  imports: [MatRadioModule, MatFormFieldModule, MatInputModule, MatIconModule, MatSelectModule, MatDatepickerModule,
    AddressFormComponent, MatCheckboxModule, MatButton, FormsModule, ReactiveFormsModule, NgIf, TranslatePipe, FileSelectorComponent],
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
  #user = inject(UsersClient);
  #fb = inject(FormBuilder);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #router = inject(Router);

  private _onDestroy = new Subject<void>();
  oidcSecurityService = inject(OidcSecurityService);
  //personId: string = '18fe7bee-c304-4d48-a6d6-34dbd206a989';
  files: FileParameter[] = [];

  ngOnInit(): void {
/*    this.oidcSecurityService.userData$.pipe(
      takeUntil(this._onDestroy),
      map(x => x.userData),
      tap(u => this.personId = u.sub),
    ).subscribe();*/

    this.buildForm();
  }

  buildForm() {
    this.formGroup = this.#fb.group({
      identityDocumentType: [IdentityDocumentType.Passport, Validators.required],
      identityDocumentNumber: ['AP0102033', Validators.required],
      documentIssueDate: [new Date(), Validators.required],
      documentExpiryDate: [new Date(), Validators.required],
      documentIssuer: ['070', Validators.required],
      gender: [Gender.Male, Validators.required],
      addressNotMatch: [false],
      registrationAddress: this.#fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      }),
      residentialAddress: this.#fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      }),
      birthplace: this.#fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      }),
      education: [],
      degree: [''],
      profession: [],
      occupation: [],
      studyInstitution: [],
      healthCondition: [],
      dependentsCount: [],
      isWillingToReturnToHomeland: [false],
      returnToHomelandComment: [],
      needsFinancialAssistance: [false],
      financialAssistanceNeedComment: [],
      isWillingToProvideFinancialAssistance: [false],
      financialAssistanceOfferComment: [],
      hasPropertyInArtsakh: [false],
    });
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

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }
    this.#user.users_CompleteProfile(
      this.formGroup.get('identityDocumentType').value,
      this.formGroup.get('identityDocumentNumber').value,
      this.formGroup.get('documentIssueDate').value?.toISOString(),
      this.formGroup.get('documentExpiryDate').value?.toISOString(),
      this.formGroup.get('documentIssuer').value,
      this.formGroup.get('gender').value,
      this.formGroup.get('addressNotMatch').value,
      null,
      this.formGroup.get('registrationAddress').get('republicId').value,
      this.formGroup.get('registrationAddress').get('provinceId').value,
      this.formGroup.get('registrationAddress').get('communityId').value,
      this.formGroup.get('registrationAddress').get('streetAndNumber').value,
      Language.Ru.toString(),
      null,
      this.formGroup.get('residentialAddress').get('republicId').value,
      this.formGroup.get('residentialAddress').get('provinceId').value,
      this.formGroup.get('residentialAddress').get('communityId').value,
      this.formGroup.get('residentialAddress').get('streetAndNumber').value,
      Language.Ru.toString(),
      null,
      this.formGroup.get('birthplace').get('republicId').value,
      this.formGroup.get('birthplace').get('provinceId').value,
      this.formGroup.get('birthplace').get('communityId').value,
      this.formGroup.get('birthplace').get('streetAndNumber').value,
      Language.Ru.toString(),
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
      this.files
    ).pipe(
      takeUntil(this._onDestroy),
      tap(_ => {
        this.#snackbar.success(this.#translate.instant('messages.dataRegistrationSucceeded'))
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
    console.log(files)
  }

  protected readonly FormGroup = FormGroup;
  protected readonly IdentityDocumentType = IdentityDocumentType;
  protected readonly Gender = Gender;

}
