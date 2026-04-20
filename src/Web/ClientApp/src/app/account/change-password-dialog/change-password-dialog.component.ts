import { Component, inject, OnInit, signal } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialog,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatError, MatFormField, MatHint, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { NgIf, NgStyle } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { VerifyCodeComponent } from '../verify-code/verify-code.component';
import { concatMap, EMPTY, filter, finalize, Subject, switchMap, takeUntil } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { SnackbarService } from '../../core/services/snackbar.service';
import { PasswordMatchValidatorService } from '../../core/services/password-match-validator.service';
import { AuthClient, ChangePasswordCommand, ValidatePasswordCommand } from '../../web-api-client';
import { OidcSecurityService } from 'angular-auth-oidc-client';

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
    TranslatePipe,
    NgStyle,
    MatError,
    MatHint,
  ],
  templateUrl: './change-password-dialog.component.html',
  styleUrl: './change-password-dialog.component.css',
})
export class ChangePasswordDialogComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<ChangePasswordDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #auth = inject(AuthClient);
  #dialog = inject(MatDialog);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #passwordMatchValidator = inject(PasswordMatchValidatorService);
  #oidcSecurityService = inject(OidcSecurityService);
  private _onDestroy = new Subject<void>();
  protected loading = signal(false);
  hideCurrent = true;
  hidePassword = true;
  hideConfirm = true;

  onNoClick(): void {
    this.dialogRef.close();
  }

  constructor(private fb: FormBuilder) {}

  ngOnInit(): void {
    this.buildForm();
    this.subscribeToPassChanges();
  }

  buildForm(): any {
    this.formGroup = this.fb.group(
      {
        currentPassword: ['', Validators.required],
        newPassword: [
          '',
          [
            Validators.required,
            Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$/),
          ],
        ],
        confirmPassword: ['', Validators.required],
      },
      {
        validators: this.#passwordMatchValidator.passwordMatchValidator(
          'newPassword',
          'confirmPassword',
        ),
      },
    );
  }

  onSubmit() {
    if (this.formGroup.invalid) return;
    let cmd = Object.assign(this.formGroup.value, new ChangePasswordCommand());
    cmd.userName = this.data.phoneNumber;
    this.loading.set(true);
    if (this.data.isSuperAdmin) {
      this.#auth
        .auth_ChangePassword(cmd)
        .pipe(
          tap(() => {
            this.dialogRef.close(true);
            this.#snackbar.success(this.#translate.instant('messages.passwordResetSucceeded'));
          }),
          catchError((res) => {
            const message = res.message || this.#translate.instant('messages.passwordResetFailed');
            this.#snackbar.error(message);
            return EMPTY;
          }),
          finalize(() => {
            this.loading.set(false);
          }),
        )
        .subscribe();
    } else {
      const validateCmd = new ValidatePasswordCommand({ username: cmd.userName, currentPassword: cmd.currentPassword });
      this.#auth
        .auth_ValidatePassword(validateCmd)
        .pipe(
          takeUntil(this._onDestroy),
          switchMap(() => this.#auth.auth_SendOneTimeCode()),
          switchMap((res) => {
            const dialogRef = this.#dialog.open(VerifyCodeComponent, {
              disableClose: true,
              data: { code: res.code, resendTime: res.resendTime },
            });
            return dialogRef.afterClosed().pipe(
              filter((result) => !!result),
              concatMap(() =>
                this.#auth.auth_ChangePassword(cmd).pipe(
                  tap(() => {
                    this.dialogRef.close(true);
                    this.#snackbar.success(
                      this.#translate.instant('messages.passwordResetSucceeded'),
                    );
                    this.logout();
                  }),
                  catchError((res) => {
                    const message =
                      res.message || this.#translate.instant('messages.passwordResetFailed');
                    this.#snackbar.error(message);
                    return EMPTY;
                  }),
                ),
              ),
            );
          }),
          catchError((res) => {
            const code = res?.error?.code || res?.error?.message || 'PasswordChangeFailed';
            this.#snackbar.error(this.#translate.instant('serverErrors.' + code));
            return EMPTY;
          }),
          finalize(() => {
            this.loading.set(false);
          }),
        )
        .subscribe();
    }
  }

  logout() {
    localStorage.setItem('logout', Date.now().toString());
    this.#oidcSecurityService.logoff().subscribe();
  }

  message = '';
  passwordStrength = {
    length: false,
    uppercase: false,
    lowercase: false,
    digit: false,
    symbol: false,
  };
  private colors = ['#EC221F', '#E5A000', '#14AE5C'];
  color = '#E6E1E2';
  strength = 1;
  passwordMinLength = 8;
  passwordMaxLength = 64;
  confirmPasswordValid = false;
  checkStrength(password: string, minLength: number) {
    const lowerLetters = /[a-z]+/.test(password);
    const upperLetters = /[A-Z]+/.test(password);
    const numbers = /[0-9]+/.test(password);
    const symbols = /[\W_]/.test(password);
    const isLongEnough = password.length >= minLength;
    let score = [lowerLetters, upperLetters, numbers, symbols].filter(Boolean).length;
    return isLongEnough ? score + 1 : 1;
  }
  subscribeToPassChanges() {
    this.formGroup
      .get('newPassword')
      .valueChanges.pipe(
        takeUntil(this._onDestroy),
        tap((value) => {
          this.strength = this.checkStrength(value, this.passwordMinLength);

          if (this.strength <= 2 || !this.passwordMinLength) {
            this.color = this.colors[0];
            this.message = this.#translate.instant('validationMessages.passwordStrengthWeak');
          } else if (this.strength <= 4) {
            this.color = this.colors[1];
            this.message = this.#translate.instant('validationMessages.passwordStrengthMedium');
          } else {
            this.color = this.colors[2];
            this.message = this.#translate.instant('validationMessages.passwordStrengthStrong');
          }
        }),
      )
      .subscribe();
  }
}
