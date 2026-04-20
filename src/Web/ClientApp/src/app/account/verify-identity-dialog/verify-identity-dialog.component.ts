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
import {MatFormFieldModule, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgIf} from "@angular/common";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import { ContactType, RequestIdentityVerificationCommand, VerificationCodesClient, VerifyIdentityCommand } from '../../web-api-client';
import { SnackbarService } from '../../core/services/snackbar.service';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';
import { ServerErrorHandlerService } from '../../core/services/server-error-handler.service';

@Component({
  selector: 'app-verify-identity-dialog',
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
    ReactiveFormsModule,
    TranslatePipe
  ],
  templateUrl: './verify-identity-dialog.component.html',
  styleUrl: './verify-identity-dialog.component.css'
})
export class VerifyIdentityDialogComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyIdentityDialogComponent>);
  #fb = inject(FormBuilder);
  #verificationCodesClient = inject(VerificationCodesClient)
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #serverErrorHandler = inject(ServerErrorHandlerService);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  private _onDestroy = new Subject<void>();
  isCodeSent: boolean = false;
  isLoading: boolean = false;
  code: string = '';
  timer: number = 0;
  timerInterval: any;

  get changeType(): ContactType {
    return this.data?.type === 'email' ? ContactType.Email : ContactType.Phone;
  }

  get title(): string {
    if (this.data?.type === 'email') {
      return 'account.changeEmailVerificationTitle';
    } else if (this.data?.type === 'phone') {
      return 'account.changePhoneVerificationTitle';
    }
    return 'account.verifyIdentity';
  }

  get description(): string {
    if (this.data?.type === 'email') {
      return 'account.changeEmailVerificationDescription';
    } else if (this.data?.type === 'phone') {
      return 'account.changePhoneVerificationDescription';
    }
    return 'account.verifyIdentityDescription';
  }

  ngOnInit(): void {
    this.buildForm();
    this.formGroup.get('code')?.valueChanges.pipe(takeUntil(this._onDestroy)).subscribe(() => {
      if (this.formGroup.hasError('serverError')) {
        this.formGroup.setErrors(null);
      }
      if (this.formGroup.get('code')?.hasError('invalidCode')) {
        this.formGroup.get('code')?.setErrors(null);
        this.formGroup.get('code')?.updateValueAndValidity({ emitEvent: false });
      }
    });
  }

  buildForm(): void {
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

  sendCode(): void {
    this.isLoading = true;
    this.#verificationCodesClient.verificationCodes_RequestIdentityVerification(new RequestIdentityVerificationCommand({ changeType: this.changeType })).pipe(
      takeUntil(this._onDestroy),
      tap((res: any) => {
        this.isLoading = false;
        if (res && res.succeeded === false) {
          this.#serverErrorHandler.handleServerError(res.error?.metadata, this.formGroup);
          this.#snackbar.error(this.#translate.instant('serverErrors.' + res.error?.code));
          return;
        }
        this.isCodeSent = true;
        this.code = res.value?.code;
        this.startTimer();
      }),
      catchError(err => {
        this.isLoading = false;
        const errorData = err.error || err;
        this.#serverErrorHandler.handleServerError(errorData.metadata || errorData.errors, this.formGroup);
        const errorCode = errorData.code || 'UNKNOWN_ERROR';
        const message = this.#translate.instant('serverErrors.' + errorCode) || this.#translate.instant('messages.identityVerificationRequestFailed');
        this.#snackbar.error(message);
        return EMPTY;
      })
    ).subscribe();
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

  onSubmit(): void {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    this.isLoading = true;
    const command = new VerifyIdentityCommand({ code: this.formGroup.value.code, changeType: this.changeType });

    this.#verificationCodesClient.verificationCodes_VerifyIdentity(command).pipe(
      takeUntil(this._onDestroy),
      tap((res: any) => {
        this.isLoading = false;
        if (res && res.succeeded === false) {
          this.#serverErrorHandler.handleServerError(res.error?.metadata, this.formGroup);
          this.#snackbar.error(this.#translate.instant('serverErrors.' + res.error?.code));
          return;
        }
        this.dialogRef.close(true);
      }),
      catchError((err: any) => {
        this.isLoading = false;
        const errorData = err.error || err;
        this.#serverErrorHandler.handleServerError(errorData.metadata || errorData.errors, this.formGroup);
        const errorCode = errorData.code || 'UNKNOWN_ERROR';
        this.#snackbar.error(this.#translate.instant('serverErrors.' + errorCode));
        return EMPTY;
      })
    ).subscribe();
  }

  resend(): void {
    this.sendCode();
  }

  onNoClick(): void {
    this.dialogRef.close();
  }
}
