import {Component, OnInit} from '@angular/core';
import {AddressFormComponent} from "../../shared/address-form/address-form.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from "@angular/material/datepicker";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatRadioButton, MatRadioGroup} from "@angular/material/radio";
import {MatSelect} from "@angular/material/select";
import {NgIf} from "@angular/common";
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {IdentityDocumentType} from "../../core/enums/identity-document-type.enum";
import {Gender} from "../../core/enums/gender.enum";
import {animate, style, transition, trigger} from "@angular/animations";

@Component({
  selector: 'app-family-member-form',
  standalone: true,
  imports: [
    AddressFormComponent,
    MatButton,
    MatCheckbox,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatFormField,
    MatInput,
    MatLabel,
    MatOption,
    MatRadioButton,
    MatRadioGroup,
    MatSelect,
    MatSuffix,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    FormsModule
  ],
  templateUrl: './family-member-form.component.html',
  styleUrl: './family-member-form.component.css',
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [style({ opacity: 0 }), animate('300ms ease-in', style({ opacity: 1 }))]),
      transition(':leave', [animate('200ms ease-out', style({ opacity: 0 }))]),
    ])
  ]
})
export class FamilyMemberFormComponent implements OnInit {
  formGroup: FormGroup;
  ssnSearchValue: string = '';

  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      language: ['', Validators.required],
      relationDegree: ['', Validators.required],
      ssn: ['', Validators.required],
      identityDocumentType: ['', Validators.required],
      identityDocumentNumber: ['', Validators.required],
      documentIssueDate: ['', Validators.required],
      documentExpiryDate: ['', Validators.required],
      documentIssuer: ['', Validators.required],
      gender: ['', Validators.required],
      addressNotMatch: [],
      registrationAddress: this.fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      }),
      residentialAddress: this.fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      }),
      birthplace: this.fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      }),
      firstname: ['', Validators.required],
      lastname: ['', Validators.required],
      middlename: ['', Validators.required],
      socialCard: ['', Validators.required],
      birthdate: ['', Validators.required],
      phoneNumber: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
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
    });
  }

  onSubmit() {
    if (this.formGroup.valid) {
      console.log('Form submitted:', this.formGroup.value);
    } else {
      this.formGroup.markAllAsTouched(); // Show validation errors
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

  protected readonly FormGroup = FormGroup;
  protected readonly Gender = Gender;
  protected readonly IdentityDocumentType = IdentityDocumentType;
}
