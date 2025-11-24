import {AfterViewInit, Component, Input, OnInit, ViewChild, ViewEncapsulation} from '@angular/core';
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
export class PhoneInputComponent implements AfterViewInit {
  @Input() dialCode? = '';
  @Input() control!: AbstractControl;
  @ViewChild('phoneInput') phoneInput: any;

  selectedCountry: CountryISO = CountryISO.Armenia;

  get formControl(): any {
    return this.control as FormControl;
  }

  ngAfterViewInit() {
    const country = this.phoneInput.allCountries.find(c => '+' + c.dialCode === this.dialCode);

    setTimeout(()=>{
      if (/^\+7(9|8|6|5|4|3|2|1)/.test(this.dialCode + this.formControl.value)) {
        this.selectedCountry = CountryISO.Russia;
      } else {
        this.selectedCountry = country?.iso2?.toUpperCase();
      }
    })
  }

  separateDialCode = true;
  SearchCountryField = SearchCountryField;
  CountryISO = CountryISO;
  PhoneNumberFormat = PhoneNumberFormat;
  preferredCountries: CountryISO[] = [CountryISO.Armenia, CountryISO.Russia];
}
