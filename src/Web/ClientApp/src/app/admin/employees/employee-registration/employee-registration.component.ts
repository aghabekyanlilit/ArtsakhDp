import {Component, OnInit, signal, ViewEncapsulation} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {
  FormArray,
  FormBuilder,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators
} from "@angular/forms";
import {MatButtonModule} from "@angular/material/button";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgFor, NgIf} from "@angular/common";
import {CountryISO, PhoneNumberFormat, SearchCountryField, NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {MatIcon} from "@angular/material/icon";
import {MatTooltip} from "@angular/material/tooltip";

@Component({
  selector: 'app-employee-registration',
  standalone: true,
  imports: [
    TranslatePipe,
    FormsModule,
    MatButtonModule,
    MatFormField,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
    NgIf,
    ReactiveFormsModule,
    NgxIntlTelInputModule,
    MatIcon,
    MatSuffix,
    MatTooltip,
    NgFor
  ],
  templateUrl: './employee-registration.component.html',
  styleUrl: './employee-registration.component.css',
  encapsulation: ViewEncapsulation.None
})
export class EmployeeRegistrationComponent implements OnInit {
  formGroup: FormGroup;

  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      name: ['', Validators.required],
      lastname: ['', Validators.required],
      middlename: ['', Validators.required],
      role: ['', Validators.required],
      phone: ['', Validators.required],
      email: ['', Validators.required],
      password: ['', Validators.required],
      actions: new FormArray([
        new FormGroup(
          {
            informationType: new FormControl(null, Validators.required),
            actionType: new FormControl(null, Validators.required)
          }
        )
      ], Validators.required)
    })
  }

  get actions(): FormArray {
    return this.formGroup.get('actions') as FormArray;
  }

  addAction() {
    let group = new FormGroup({
      informationType: new FormControl(null, Validators.required),
      actionType: new FormControl(null, Validators.required)
    });
    this.actions.push(group)
  }

  removeAction(index: number) {
    this.actions.removeAt(index); // Remove field from the array
  }

  onSubmit() {
  }

  hide = signal(true);

  clickEvent(event: MouseEvent) {
    this.hide.set(!this.hide());
    event.stopPropagation();
  }

  separateDialCode = false;
  SearchCountryField = SearchCountryField;
  CountryISO = CountryISO;
  PhoneNumberFormat = PhoneNumberFormat;
  preferredCountries: CountryISO[] = [CountryISO.Armenia, CountryISO.Russia];

}
