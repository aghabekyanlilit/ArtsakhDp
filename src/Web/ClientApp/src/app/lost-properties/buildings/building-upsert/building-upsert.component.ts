import {Component, OnInit} from '@angular/core';
import {MatFormField, MatFormFieldModule, MatLabel} from "@angular/material/form-field";
import {MatInput, MatInputModule} from "@angular/material/input";
import {MatRadioButton, MatRadioGroup} from "@angular/material/radio";
import {NgFor, NgIf} from "@angular/common";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {IdentityDocumentType} from "../../../core/enums/identity-document-type.enum";
import {AddressFormComponent} from "../../../shared/address-form/address-form.component";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect, MatSelectModule} from "@angular/material/select";
import {Gender} from "../../../core/enums/gender.enum";
import {BuildingType} from "../../../web-api-client";
import {MatButtonModule} from "@angular/material/button";
import {MatIcon} from "@angular/material/icon";
import {MatCheckbox} from "@angular/material/checkbox";

@Component({
  selector: 'app-building-upsert',
  standalone: true,
  imports: [
    MatFormFieldModule,
    MatInputModule,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
    AddressFormComponent,
    NgFor,
    MatSelectModule,
    MatButtonModule,
    MatIcon,
    MatCheckbox
  ],
  templateUrl: './building-upsert.component.html',
  styleUrl: './building-upsert.component.css'
})
export class BuildingUpsertComponent implements OnInit {
  formGroup: FormGroup;

  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      buildingType: ['', Validators.required],
      certificateNumber: ['', Validators.required],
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
  }

  get registrationAddress(): FormGroup {
    return this.formGroup.get('registrationAddress') as FormGroup;
  }

  buildingTypes = Object.keys(BuildingType).filter(key => !isNaN(Number(key)));

  protected readonly BuildingType = BuildingType;
}
