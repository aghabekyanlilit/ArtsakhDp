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
import {
  VerificationCodesClient
} from "../../web-api-client";
import {SnackbarService} from "../../core/services/snackbar.service";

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
  private _onDestroy = new Subject<void>();
  isCodeSent: boolean = false;
  timer: number = 0;
  timerInterval: any;

  ngOnInit(): void {
    this.buildForm();
  }

  buildForm(): void {
    this.formGroup = this.#fb.group({
      code: ['', Validators.required]
    });
  }

  sendCode(): void {
    this.#verificationCodesClient.verificationCodes_RequestIdentityVerification().pipe(
      takeUntil(this._onDestroy),
      tap(() => {
        this.isCodeSent = true;
        this.startTimer();
      }),
      catchError(err => {
        this.#snackbar.error(this.#translate.instant('messages.identityVerificationRequestFailed'));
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

    const command = { code: this.formGroup.value.code } as any;

    (this.#verificationCodesClient as any).verificationCodes_VerifyIdentity(command).pipe(
      takeUntil(this._onDestroy),
      tap((x: any) => {
        this.dialogRef.close(true);
      }),
      catchError((err: any) => {
        this.formGroup.setErrors({ serverError: err.error?.message });
        this.formGroup.get('code')?.setErrors({ invalidCode: true });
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
