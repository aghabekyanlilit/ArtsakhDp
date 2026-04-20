import { Component, inject, OnDestroy, OnInit } from '@angular/core';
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
import { MatFormField, MatLabel, MatError } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgIf } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { EMPTY, finalize, Subject, takeUntil } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { AuthClient, SmsResponse, VerifyCodeCommand } from '../../web-api-client';
import { WhiteSpaceValidatorService } from '../../core/services/white-space-validator.service';
import { SnackbarService } from '../../core/services/snackbar.service';

@Component({
  selector: 'app-verify-code',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatInput,
    MatLabel,
    MatError,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
  ],
  templateUrl: './verify-code.component.html',
  styleUrl: './verify-code.component.css',
})
export class VerifyCodeComponent implements OnInit, OnDestroy {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyCodeComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #fb = inject(FormBuilder);
  #auth = inject(AuthClient);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  private _onDestroy = new Subject<void>();
  code: string = '';
  isLoading: boolean = false;
  timer: number = 0;
  timerInterval: any;

  onNoClick(): void {
    this.dialogRef.close();
  }

  ngOnInit(): void {
    this.buildForm();
    this.code = this.data?.code;
    if (this.data?.resendTime) {
      this.startTimer(this.data.resendTime);
    }
    this.formGroup.get('code')?.valueChanges.pipe(takeUntil(this._onDestroy)).subscribe(() => {
      if (this.formGroup.get('code')?.hasError('invalidCode')) {
        this.formGroup.get('code')?.setErrors(null);
        this.formGroup.get('code')?.updateValueAndValidity({ emitEvent: false });
      }
    });
  }

  ngOnDestroy(): void {
    this._onDestroy.next();
    this._onDestroy.complete();
    if (this.timerInterval) {
      clearInterval(this.timerInterval);
    }
  }

  startTimer(resendTime?: Date) {
    if (resendTime) {
      const resendAt = new Date(resendTime).getTime();
      const now = new Date().getTime();
      this.timer = Math.max(0, Math.floor((resendAt - now) / 1000));
    } else {
      this.timer = 120;
    }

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
    const command = Object.assign(new VerifyCodeCommand(), this.formGroup.value);
    this.#auth
      .auth_VerifyOneTimeCode(command)
      .pipe(
        takeUntil(this._onDestroy),
        tap((res) => {
          if (res?.succeeded === false) {
            this.#snackbar.error(this.#translate.instant('serverErrors.' + res.error?.code));
            return;
          }
          this.dialogRef.close(true);
        }),
        catchError((err) => {
          const code = err?.error?.code || 'UNKNOWN_ERROR';
          this.#snackbar.error(this.#translate.instant('serverErrors.' + code));
          return EMPTY;
        }),
        finalize(() => {
          this.isLoading = false;
        }),
      )
      .subscribe();
  }

  resend() {
    this.isLoading = true;
    this.#auth
      .auth_SendOneTimeCode()
      .pipe(
        takeUntil(this._onDestroy),
        tap((res: SmsResponse) => {
          this.isLoading = false;
          this.code = res.code;
          if (res.resendTime) {
            this.startTimer(res.resendTime);
          }
        }),
        catchError(() => {
          this.isLoading = false;
          return EMPTY;
        }),
      )
      .subscribe();
  }
}
