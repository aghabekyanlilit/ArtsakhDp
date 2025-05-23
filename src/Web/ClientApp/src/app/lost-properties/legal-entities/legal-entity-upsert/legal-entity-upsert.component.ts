import {Component, OnInit} from '@angular/core';
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from "@angular/material/datepicker";
import {MatFormField, MatHint, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgForOf, NgIf} from "@angular/common";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {MovablePropertyType} from "../../../web-api-client";
import {OrganizationType} from "../../../core/enums/OrganizationType";

@Component({
  selector: 'app-legal-entity-upsert',
  standalone: true,
  imports: [
    AddressFormComponent,
    MatButton,
    MatCheckbox,
    MatDatepicker,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
    MatSuffix,
    NgForOf,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    MatHint
  ],
  templateUrl: './legal-entity-upsert.component.html',
  styleUrl: './legal-entity-upsert.component.css'
})
export class LegalEntityUpsertComponent implements OnInit {
  formGroup: FormGroup;

  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      organizationType: ['', Validators.required],
      name: ['', Validators.required],
      taxNumber: ['', Validators.required],
      ownershipPercentage: ['', Validators.required],
      lastYearTurnover: ['', Validators.required],
      registrationNumber: ['', Validators.required],
      registrationDate: ['', Validators.required],
      assetsValue: ['', Validators.required],
      businessEstimatedValue: ['', Validators.required],
      isCertificateAvailable: [],
      hasRegistryExtract: [],
      registrationAddress: this.fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      })
    });
  }

  onSubmit() {
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
  }

  organizationTypeEnum = OrganizationType;
  organizationTypes = Object.keys(OrganizationType).filter(key => !isNaN(Number(key)));

  protected readonly OrganizationType = OrganizationType;
}
