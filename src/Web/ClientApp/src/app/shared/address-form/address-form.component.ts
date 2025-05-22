import {Component, Input} from '@angular/core';
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatSelectModule} from "@angular/material/select";
import {MatInput} from "@angular/material/input";
import {FormGroup, ReactiveFormsModule} from "@angular/forms";
import {NgIf} from "@angular/common";
import {TranslateModule, TranslatePipe, TranslateService} from "@ngx-translate/core";

@Component({
  selector: 'app-address-form',
  standalone: true,
  imports: [MatFormFieldModule, MatSelectModule, MatInput, ReactiveFormsModule, NgIf, TranslateModule],
  templateUrl: './address-form.component.html',
  styleUrl: './address-form.component.css'
})
export class AddressFormComponent {
  @Input() formGroup!: FormGroup;

}
