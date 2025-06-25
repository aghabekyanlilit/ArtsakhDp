import {Component, inject, OnInit} from '@angular/core';
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatButton} from "@angular/material/button";
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {MatFormField, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {PhoneInputComponent} from "../../shared/phone-input/phone-input.component";
import {TranslatePipe} from "@ngx-translate/core";

@Component({
  selector: 'app-change-phone-number-dialog',
  standalone: true,
    imports: [
        FormsModule,
        MatButton,
        MatDialogActions,
        MatDialogContent,
        MatDialogTitle,
        NgIf,
        NgxIntlTelInputModule,
        PhoneInputComponent,
        ReactiveFormsModule,
        TranslatePipe
    ],
  templateUrl: './change-phone-number-dialog.component.html',
  styleUrl: './change-phone-number-dialog.component.css'
})
export class ChangePhoneNumberDialogComponent implements OnInit {
  formGroup: FormGroup;
  #fb = inject(FormBuilder);

  readonly dialogRef = inject(MatDialogRef<ChangePhoneNumberDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
      phone: ['', Validators.required]
    })
  }

  onSubmit() {
    console.log(this.formGroup)
  }


  onNoClick(): void {
    this.dialogRef.close();
  }
}
