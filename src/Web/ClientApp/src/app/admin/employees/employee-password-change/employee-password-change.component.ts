import {Component, inject, OnInit, signal} from '@angular/core';
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatButton, MatIconButton} from "@angular/material/button";
import {MatError, MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe} from "@ngx-translate/core";
import {NgIf} from "@angular/common";
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from "@angular/material/dialog";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {EmployeesService} from "../employees.service";
import {PasswordMatchValidatorService} from "../../../core/services/password-match-validator.service";
import { ResetPasswordCommand } from '../../../web-api-client';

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
    MatDialogModule,
    MatError
  ],
  templateUrl: './employee-password-change.component.html',
  styleUrl: './employee-password-change.component.css'
})
export class EmployeePasswordChangeComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<EmployeePasswordChangeComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #employees = inject(EmployeesService);
  #passwordMatchValidator = inject(PasswordMatchValidatorService);
  private _onDestroy = new Subject<void>();

  hidePassword = true;
  hideConfirm = true;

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
      newPassword: ['', [Validators.required,
      Validators.pattern(/^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/)]],
      confirmNewPassword: ['', Validators.required],
    }, {
      validators: this.#passwordMatchValidator.passwordMatchValidator('newPassword', 'confirmNewPassword')
    })
  }


  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    let command = Object.assign(new ResetPasswordCommand(), this.formGroup.value);
    command.userId = this.data.userId;

    this.#employees.resetPassword(command).pipe(
      takeUntil(this._onDestroy),
      tap(x => {
        this.dialogRef.close(true);
      }),
      catchError(x => {
        return EMPTY;
      })
    ).subscribe();
  }
}
