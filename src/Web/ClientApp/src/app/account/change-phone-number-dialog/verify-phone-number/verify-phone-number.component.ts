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
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {
  CheckVerificationCodeCommand,
  ContactType,
  VerificationCodesClient,
  VerificationCodeType
} from "../../../web-api-client";
import {SnackbarService} from "../../../core/services/snackbar.service";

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
        TranslatePipe
    ],
  templateUrl: './verify-phone-number.component.html',
  styleUrl: './verify-phone-number.component.css'
})
export class VerifyPhoneNumberComponent implements OnInit {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyPhoneNumberComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #fb = inject(FormBuilder);
  #verificationCodesClient = inject(VerificationCodesClient)
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  private _onDestroy = new Subject<void>();

  onNoClick(): void {
    this.dialogRef.close();
  }

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      code: ['', Validators.required]
    })
  }
  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const command = new CheckVerificationCodeCommand();
    command.code = this.formGroup.value.code;
    command.subscriberId = this.data.requestPhoneChangeVerificationCommand.subscriberId;
    command.codeType = VerificationCodeType.ChangePhoneNumber;
    command.contactType = ContactType.Phone;

    this.#verificationCodesClient.verificationCodes_CheckVerificationCode(command).pipe(
      takeUntil(this._onDestroy),
      tap(x=>{
        this.dialogRef.close(true);
      }),
      catchError(err=> {
        console.log(err)
        this.formGroup.setErrors({ serverError: err.error?.message });
        this.formGroup.get('code')?.setErrors({ invalidCode: true });
        return EMPTY;
      })
    ).subscribe();
  }


  resend() {
    this.#verificationCodesClient.verificationCodes_RequestPhoneChangeVerification(this.data.requestPhoneChangeVerificationCommand).pipe(
      takeUntil(this._onDestroy),
      tap(() => {
        this.dialogRef.close(true);
        this.#snackbar.success(this.#translate.instant('messages.phoneChangeVerificationFailed'));
      }),
      catchError(res => {
        const message = this.#translate.instant('messages.phoneChangeVerificationFailed');
        this.#snackbar.error(message);
        return EMPTY;
      })
    ).subscribe();

  }
}
