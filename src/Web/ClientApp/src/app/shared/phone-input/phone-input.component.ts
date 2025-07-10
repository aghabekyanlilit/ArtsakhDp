import {Component, Input, ViewEncapsulation} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {MatFormFieldModule} from "@angular/material/form-field";
import {CountryISO, PhoneNumberFormat, SearchCountryField, NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {AbstractControl, FormControl, ReactiveFormsModule} from "@angular/forms";
import {NgIf} from "@angular/common";

@Component({
  selector: 'app-phone-input',
  standalone: true,
  imports: [
    TranslatePipe, MatFormFieldModule, NgxIntlTelInputModule, ReactiveFormsModule, NgIf
  ],
  templateUrl: './phone-input.component.html',
  styleUrl: './phone-input.component.scss',
  encapsulation: ViewEncapsulation.None
})
export class PhoneInputComponent {
  @Input() control!: AbstractControl;

  get formControl(): FormControl {
    return this.control as FormControl;
  }

  separateDialCode = true;
  SearchCountryField = SearchCountryField;
  CountryISO = CountryISO;
  PhoneNumberFormat = PhoneNumberFormat;
  preferredCountries: CountryISO[] = [CountryISO.Armenia, CountryISO.Russia];
}
