import {Component, OnInit} from '@angular/core';
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatButton} from "@angular/material/button";
import {MatCheckbox} from "@angular/material/checkbox";
import {MatFormField, MatLabel} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgForOf, NgIf} from "@angular/common";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {BuildingType, LandType} from "../../../web-api-client";
import {OrganizationType} from "../../../core/enums/OrganizationType";

@Component({
  selector: 'app-land-upsert',
  standalone: true,
    imports: [
        AddressFormComponent,
        MatButton,
        MatCheckbox,
        MatFormField,
        MatIcon,
        MatInput,
        MatLabel,
        MatOption,
        MatSelect,
        NgForOf,
        NgIf,
        ReactiveFormsModule,
        TranslatePipe
    ],
  templateUrl: './land-upsert.component.html',
  styleUrl: './land-upsert.component.css'
})
export class LandUpsertComponent implements OnInit {
  formGroup: FormGroup;

  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      landType: ['', Validators.required],
      certificateNumber: ['', Validators.required],
      isCertificateAvailable: ['', Validators.required],
      area: ['', Validators.required],
      registrationAddress: this.fb.group({
        republicId: [''],
        provinceId: [''],
        communityId: [''],
        streetAndNumber: ['']
      })
    });
  }

  onSubmit() {
    console.log(this.formGroup)
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
  }

  landTypes = Object.keys(LandType).filter(key => !isNaN(Number(key)));
  protected readonly LandType = LandType;

}
