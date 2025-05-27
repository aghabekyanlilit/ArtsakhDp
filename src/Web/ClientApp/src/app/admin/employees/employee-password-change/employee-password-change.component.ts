import {Component, inject, OnInit, signal} from '@angular/core';
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatButton, MatIconButton} from "@angular/material/button";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe} from "@ngx-translate/core";
import {NgIf} from "@angular/common";
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from "@angular/material/dialog";

@Component({
  selector: 'app-employee-password-change',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatSuffix,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    NgIf,
    MatDialogModule
  ],
  templateUrl: './employee-password-change.component.html',
  styleUrl: './employee-password-change.component.css'
})
export class EmployeePasswordChangeComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<EmployeePasswordChangeComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);

  onNoClick(): void {
    this.dialogRef.close();
  }
  constructor(private fb: FormBuilder) {
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      newPassword: ['', Validators.required],
      confirmNewPassword: ['', Validators.required],
    })
  }
  hidePassword = true;
  hideConfirm = true;

  onSubmit() {}
}
