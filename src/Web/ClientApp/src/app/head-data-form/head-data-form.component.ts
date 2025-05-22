import {Component, OnInit, ViewEncapsulation} from '@angular/core';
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
import {TranslatePipe} from "@ngx-translate/core";
import {Gender} from "../core/enums/gender.enum";
import {IdentityDocumentType} from "../core/enums/identity-document-type.enum";

@Component({
  selector: 'app-head-data-form',
  standalone: true,
  imports: [MatRadioModule, MatFormFieldModule, MatInputModule, MatIconModule, MatSelectModule, MatDatepickerModule,
    AddressFormComponent, MatCheckboxModule, MatButton, FormsModule, ReactiveFormsModule, NgIf, TranslatePipe],
  templateUrl: './head-data-form.component.html',
  styleUrl: './head-data-form.component.css',
  encapsulation: ViewEncapsulation.None,
  animations: [
    trigger('fadeInOut', [
      transition(':enter', [style({ opacity: 0 }), animate('300ms ease-in', style({ opacity: 1 }))]),
      transition(':leave', [animate('200ms ease-out', style({ opacity: 0 }))]),
    ])
  ]
})
export class HeadDataFormComponent implements OnInit {

  formGroup: FormGroup;

  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.formGroup = this.fb.group({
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
