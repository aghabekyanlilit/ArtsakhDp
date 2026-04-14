import { Component, inject, OnInit } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialog,
  MatDialogModule,
  MatDialogRef,
} from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgIf } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { SnackbarService } from '../../core/services/snackbar.service';
import { ServerErrorHandlerService } from '../../core/services/server-error-handler.service';
import {
  ChangeEmailCommand,
  RequestEmailChangeVerificationCommand,
  UsersClient,
  VerificationCodesClient,
} from '../../web-api-client';
import { concatMap, EMPTY, filter, Subject, switchMap, takeUntil } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { VerifyEmailComponent } from './verify-email/verify-email.component';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { ValidationPatterns } from '../../core/constants/validation-patterns';

@Component({
  selector: 'app-change-contact-info-dialog',
  standalone: true,
  imports: [
    MatButton,
    MatDialogModule,
    MatFormFieldModule,
    MatInput,
    NgIf,
    ReactiveFormsModule,
    TranslatePipe,
  ],
  templateUrl: './change-email-dialog.component.html',
  styleUrl: './change-email-dialog.component.css',
})
export class ChangeEmailDialogComponent implements OnInit {
  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  #dialog = inject(MatDialog);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #user = inject(UsersClient);
  #verificationCodesClient = inject(VerificationCodesClient);
  #serverErrorHandler = inject(ServerErrorHandlerService);
  readonly dialogRef = inject(MatDialogRef<ChangeEmailDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #oidcSecurityService = inject(OidcSecurityService);
  private _onDestroy = new Subject<void>();
  isLoading: boolean = false;

  ngOnInit(): void {
    this.buildForm();
    this.formGroup
      .get('email')
      ?.valueChanges.pipe(takeUntil(this._onDestroy))
      .subscribe(() => {
        if (this.formGroup.get('email')?.hasError('serverError')) {
          this.formGroup.get('email')?.setErrors(null);
          this.formGroup.get('email')?.updateValueAndValidity({ emitEvent: false });
        }
      });
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      email: [
        '',
        [
          Validators.required,
          Validators.maxLength(254),
          Validators.pattern(ValidationPatterns.EMAIL),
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
    const command = new RequestEmailChangeVerificationCommand();
    command.newEmail = this.formGroup.get('email').value;
    command.subscriberId = this.data.subscriberId;

    this.#verificationCodesClient
      .verificationCodes_RequestEmailChangeVerification(command)
      .pipe(
        takeUntil(this._onDestroy),
        tap((res: any) => {
          this.isLoading = false;
          if (res && res.succeeded === false) {
            this.#serverErrorHandler.handleServerError(res.error?.metadata, this.formGroup);
            this.#snackbar.error(this.#translate.instant('serverErrors.' + res.error?.code));
            return;
          } else {
            this.dialogRef.close();
            this.#dialog.open(VerifyEmailComponent, {
              width: '600px',
              data: {
                requestEmailChangeVerificationCommand: command,
                newEmail: command.newEmail,
                code: res.value?.code,
              },
              disableClose: true,
            });
          }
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

  onNoClick(): void {
    this.dialogRef.close();
  }
}
