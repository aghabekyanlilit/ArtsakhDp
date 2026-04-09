import { Component, inject, OnInit } from '@angular/core';
import {
  FormBuilder,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatFormFieldModule, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgIf } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { EMPTY, Subject, takeUntil } from 'rxjs';
import { catchError, tap, switchMap } from 'rxjs/operators';
import {
  CheckVerificationCodeCommand,
  ContactType,
  VerificationCodesClient,
  VerificationCodeType,
  UsersClient,
  ChangeEmailCommand,
} from '../../../web-api-client';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { OidcSecurityService } from 'angular-auth-oidc-client';

@Component({
  selector: 'app-verify-code',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    MatFormFieldModule,
    MatInput,
    MatLabel,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
  ],
  templateUrl: './verify-email.component.html',
  styleUrl: './verify-email.component.css',
})
export class VerifyEmailComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyEmailComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #fb = inject(FormBuilder);
  #verificationCodesClient = inject(VerificationCodesClient);
  #user = inject(UsersClient);
  #oidcSecurityService = inject(OidcSecurityService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  private _onDestroy = new Subject<void>();
  timer: number = 0;
  timerInterval: any;

  onNoClick(): void {
    this.dialogRef.close();
  }

  ngOnInit(): void {
    this.buildForm();
    this.startTimer();
  }

  startTimer() {
    this.timer = 120;
    if (this.timerInterval) {
      clearInterval(this.timerInterval);
    }
    this.timerInterval = setInterval(() => {
      this.timer--;
      if (this.timer <= 0) {
        clearInterval(this.timerInterval);
      }
    }, 1000);
  }

  get formattedTimer(): string {
    const m = Math.floor(this.timer / 60);
    const s = this.timer % 60;
    return `${m}:${s < 10 ? '0' : ''}${s}`;
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      code: ['', Validators.required],
    });
  }
  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const command = new CheckVerificationCodeCommand();
    command.code = this.formGroup.value.code;
    command.subscriberId = this.data.requestEmailChangeVerificationCommand.subscriberId;
    command.codeType = VerificationCodeType.ChangeEmail;
    command.contactType = ContactType.Email;

    this.#verificationCodesClient
      .verificationCodes_CheckVerificationCode(command)
      .pipe(
        takeUntil(this._onDestroy),
        switchMap(() => {
          const cmd = new ChangeEmailCommand();
          cmd.newEmail = this.data.newEmail;
          return this.#user.users_ChangeEmail(cmd).pipe(
            tap(() => {
              this.dialogRef.close(true);
              this.#snackbar.success(this.#translate.instant('messages.emailChangeSucceeded'));
              localStorage.setItem('logout', Date.now().toString());
              this.#oidcSecurityService.logoff().subscribe();
            }),
            catchError((error) => {
              this.#snackbar.error(this.#translate.instant('messages.emailChangeFailed'));
              return EMPTY;
            }),
          );
        }),
        catchError((err) => {
          this.formGroup.setErrors({ serverError: err.error?.message });
          this.formGroup.get('code')?.setErrors({ invalidCode: true });
          return EMPTY;
        }),
      )
      .subscribe();
  }

  resend() {
    this.#verificationCodesClient
      .verificationCodes_RequestEmailChangeVerification(
        this.data.requestEmailChangeVerificationCommand,
      )
      .pipe(
        takeUntil(this._onDestroy),
        tap(() => {
          this.startTimer();
          this.#snackbar.success(
            this.#translate.instant('messages.emailChangeVerificationSucceeded'),
          );
        }),
        catchError((res) => {
          const message = this.#translate.instant('messages.emailChangeVerificationFailed');
          this.#snackbar.error(message);
          return EMPTY;
        }),
      )
      .subscribe();
  }
}
