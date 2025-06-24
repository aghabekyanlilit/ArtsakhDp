import {Component, inject, OnInit} from '@angular/core';
import {MatButton, MatIconButton} from "@angular/material/button";
import {
  MAT_DIALOG_DATA, MatDialog,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {MatFormField, MatLabel, MatSuffix} from "@angular/material/form-field";
import {MatIcon} from "@angular/material/icon";
import {MatInput} from "@angular/material/input";
import {NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {AuthClient, ChangePasswordCommand} from "../../auth-api-client";
import {VerifyCodeComponent} from "../verify-code/verify-code.component";
import {concatMap, EMPTY, filter, Subject, switchMap, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {SnackbarService} from "../../core/services/snackbar.service";

@Component({
  selector: 'app-change-password-dialog',
  standalone: true,
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatSuffix,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe
  ],
  templateUrl: './change-password-dialog.component.html',
  styleUrl: './change-password-dialog.component.css'
})
export class ChangePasswordDialogComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<ChangePasswordDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #auth = inject(AuthClient);
  #dialog = inject(MatDialog);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  private _onDestroy = new Subject<void>();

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
      currentPassword: ['', Validators.required],
      newPassword: ['', Validators.required],
      confirmPassword: ['', Validators.required],
    })
  }

  hideCurrent = true;
  hidePassword = true;
  hideConfirm = true;

  onSubmit() {
    debugger
    if (this.formGroup.invalid) return;

    let cmd = Object.assign(this.formGroup.value, new ChangePasswordCommand());
    cmd.userName = this.data.phoneNumber;

    this.#auth.auth_SendOneTimeCode().pipe(
      takeUntil(this._onDestroy),
      switchMap(() => {
        const dialogRef = this.#dialog.open(VerifyCodeComponent);
        return dialogRef.afterClosed().pipe(
          filter(result => !!result),
          concatMap(() =>
            this.#auth.auth_ChangePassword(cmd).pipe(
              tap(() => {
                this.dialogRef.close(true);
                this.#snackbar.success(this.#translate.instant('messages.passwordResetSucceeded'));
              }),
              catchError(res => {
                const message = res.message || this.#translate.instant('messages.passwordResetFailed');
                this.#snackbar.error(message);
                return EMPTY;
              })
            )
          )
        );
      })
    ).subscribe();
  }
}
