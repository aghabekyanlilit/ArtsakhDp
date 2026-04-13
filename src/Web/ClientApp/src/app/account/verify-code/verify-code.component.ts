import { Component, inject } from '@angular/core';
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
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgIf, NgStyle } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe } from '@ngx-translate/core';
import { EMPTY, finalize, Subject, takeUntil, interval, Subscription } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import { AuthClient, SmsResponse, VerifyCodeCommand } from '../../web-api-client';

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
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    NgStyle,
  ],
  templateUrl: './verify-code.component.html',
  styleUrl: './verify-code.component.css',
})
export class VerifyCodeComponent {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyCodeComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #auth = inject(AuthClient);
  private _onDestroy = new Subject<void>();
  code: string = '';
  isLoading: boolean = false;
  resendDisabled: boolean = true;
  remainingTime: string = '';
  private timerSubscription?: Subscription;

  onNoClick(): void {
    this.dialogRef.close();
  }
  constructor(private fb: FormBuilder) {}

  ngOnInit(): void {
    this.buildForm();
    this.code = this.data?.code;
    if (this.data?.resendTime) {
      this.startTimer(this.data.resendTime);
    }
  }

  ngOnDestroy(): void {
    this._onDestroy.next();
    this._onDestroy.complete();
    this.timerSubscription?.unsubscribe();
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      code: ['', Validators.required],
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
        tap((x) => {
          this.dialogRef.close(true);
        }),
        catchError((x) => {
          return EMPTY;
        }),
        finalize(() => {
          this.isLoading = false;
        }),
      )
      .subscribe();
  }

  resend() {
    if (this.resendDisabled) return;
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

  startTimer(resendTime: Date) {
    if (this.timerSubscription) {
      this.timerSubscription.unsubscribe();
    }

    const resendAt = new Date(resendTime).getTime();

    this.timerSubscription = interval(1000)
      .pipe(
        takeUntil(this._onDestroy),
        map(() => {
          const now = new Date().getTime();
          return resendAt - now;
        }),
        tap((diff) => {
          if (diff <= 0) {
            this.resendDisabled = false;
            this.remainingTime = '';
            this.timerSubscription?.unsubscribe();
          } else {
            this.resendDisabled = true;
            const minutes = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));
            const seconds = Math.floor((diff % (1000 * 60)) / 1000);
            this.remainingTime = `${minutes}:${seconds < 10 ? '0' : ''}${seconds}`;
          }
        }),
      )
      .subscribe();
  }
}
