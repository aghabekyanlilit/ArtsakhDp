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
  ChangePhoneNumberCommand,
} from '../../../web-api-client';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { ServerErrorHandlerService } from '../../../core/services/server-error-handler.service';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { WhiteSpaceValidatorService } from '../../../core/services/white-space-validator.service';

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
  templateUrl: './verify-phone-number.component.html',
  styleUrl: './verify-phone-number.component.css',
})
export class VerifyPhoneNumberComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyPhoneNumberComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #fb = inject(FormBuilder);
  #verificationCodesClient = inject(VerificationCodesClient);
  #user = inject(UsersClient);
  #oidcSecurityService = inject(OidcSecurityService);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #serverErrorHandler = inject(ServerErrorHandlerService);
  private _onDestroy = new Subject<void>();
  timer: number = 0;
  timerInterval: any;
  isLoading: boolean = false;
  code: string = '';

  onNoClick(): void {
    this.dialogRef.close();
  }

  ngOnInit(): void {
    this.buildForm();
    this.startTimer();
    this.code = this.data.code;
    this.formGroup
      .get('code')
      ?.valueChanges.pipe(takeUntil(this._onDestroy))
      .subscribe(() => {
        if (this.formGroup.hasError('serverError')) {
          this.formGroup.setErrors(null);
        }
        if (this.formGroup.get('code')?.hasError('invalidCode')) {
          this.formGroup.get('code')?.setErrors(null);
          this.formGroup.get('code')?.updateValueAndValidity({ emitEvent: false });
        }
      });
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
      code: [
        '',
        [
          Validators.required,
          Validators.pattern('^[0-9]*$'),
          Validators.minLength(6),
          Validators.maxLength(6),
          this.#whiteSpace.noWhitespaceValidator,
        ],
      ],
    });
  }
  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    this.isLoading = true;
    const command = new CheckVerificationCodeCommand();
    command.code = this.formGroup.value.code;
    command.subscriberId = this.data.requestPhoneChangeVerificationCommand.subscriberId;
    command.codeType = VerificationCodeType.ChangePhoneNumber;
    command.contactType = ContactType.Phone;

    this.#verificationCodesClient
      .verificationCodes_CheckVerificationCode(command)
      .pipe(
        takeUntil(this._onDestroy),
        switchMap((res: any) => {
          if (res && res.succeeded === false) {
            this.isLoading = false;
            this.#serverErrorHandler.handleServerError(res.error?.metadata, this.formGroup);
            this.#snackbar.error(this.#translate.instant('serverErrors.' + res.error?.code));
            return EMPTY;
          }
          const cmd = new ChangePhoneNumberCommand();
          cmd.countryCode = this.data.countryCode;
          cmd.newPhoneNumber = this.data.newPhoneNumber;
          return this.#user.users_ChangePhoneNumber(cmd).pipe(
            tap((changeRes: any) => {
              this.isLoading = false;
              console.log('_______changeRes______');
              console.log(changeRes);
              if (changeRes && changeRes.succeeded === false) {
                this.#serverErrorHandler.handleServerError(
                  changeRes.error?.metadata,
                  this.formGroup,
                );
                this.#snackbar.error(
                  this.#translate.instant('serverErrors.' + changeRes.error?.code),
                );
                return;
              } else {
                this.dialogRef.close(true);
                this.#snackbar.success(
                  this.#translate.instant('messages.phoneNumberChangeSucceeded'),
                );
                localStorage.setItem('logout', Date.now().toString());
                this.#oidcSecurityService.logoff().subscribe();
              }
            }),
            catchError((error) => {
              this.isLoading = false;
              const errorData = error.error || error;
              this.#serverErrorHandler.handleServerError(
                errorData.metadata || errorData.errors,
                this.formGroup,
              );
              const errorCode = errorData.code || 'UNKNOWN_ERROR';
              this.#snackbar.error(this.#translate.instant('serverErrors.' + errorCode));
              return EMPTY;
            }),
          );
        }),
        catchError((err) => {
          this.isLoading = false;
          const errorData = err.error || err;
          this.#serverErrorHandler.handleServerError(
            errorData.metadata || errorData.errors,
            this.formGroup,
          );
          const errorCode = errorData.code || 'UNKNOWN_ERROR';
          this.#snackbar.error(this.#translate.instant('serverErrors.' + errorCode));
          return EMPTY;
        }),
      )
      .subscribe();
  }

  resend() {
    this.isLoading = true;
    this.#verificationCodesClient
      .verificationCodes_RequestPhoneChangeVerification(
        this.data.requestPhoneChangeVerificationCommand,
      )
      .pipe(
        takeUntil(this._onDestroy),
        tap((res: any) => {
          this.isLoading = false;
          if (res && res.succeeded === false) {
            this.#serverErrorHandler.handleServerError(res.error?.metadata, this.formGroup);
            this.#snackbar.error(this.#translate.instant('serverErrors.' + res.error?.code));
            return;
          }
          this.startTimer();
          this.code = res.value?.code;
          this.#snackbar.success(
            this.#translate.instant('messages.phoneChangeVerificationSucceeded'),
          );
        }),
        catchError((err) => {
          this.isLoading = false;
          const errorData = err.error || err;
          this.#serverErrorHandler.handleServerError(
            errorData.metadata || errorData.errors,
            this.formGroup,
          );
          const errorCode = errorData.code || 'UNKNOWN_ERROR';
          this.#snackbar.error(this.#translate.instant('serverErrors.' + errorCode));
          return EMPTY;
        }),
      )
      .subscribe();
  }
}
