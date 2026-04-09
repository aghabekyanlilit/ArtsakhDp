import {Component, inject, OnInit} from '@angular/core';
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatButton} from "@angular/material/button";
import {
  MAT_DIALOG_DATA, MatDialog,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {PhoneInputComponent} from "../../shared/phone-input/phone-input.component";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {concatMap, EMPTY, filter, Subject, switchMap, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {ChangePhoneNumberCommand, RequestPhoneChangeVerificationCommand, UsersClient, VerificationCodesClient} from "../../web-api-client";
import {SnackbarService} from "../../core/services/snackbar.service";
import {VerifyPhoneNumberComponent} from "./verify-phone-number/verify-phone-number.component";
import {OidcSecurityService} from "angular-auth-oidc-client";

@Component({
  selector: 'app-change-phone-number-dialog',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    NgIf,
    NgxIntlTelInputModule,
    PhoneInputComponent,
    ReactiveFormsModule,
    TranslatePipe
  ],
  templateUrl: './change-phone-number-dialog.component.html',
  styleUrl: './change-phone-number-dialog.component.css'
})
export class ChangePhoneNumberDialogComponent implements OnInit {
  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  #dialog = inject(MatDialog);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #user = inject(UsersClient)
  #verificationCodesClient = inject(VerificationCodesClient)
  readonly dialogRef = inject(MatDialogRef<ChangePhoneNumberDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #oidcSecurityService = inject(OidcSecurityService);
  private _onDestroy = new Subject<void>();

  ngOnInit(): void {
    this.buildForm();
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
      phoneNumber: ['', Validators.required]
    })
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const phoneData = this.formGroup.get('phoneNumber').value;

    const command = new RequestPhoneChangeVerificationCommand();
    command.countryCode = phoneData.dialCode;
    command.newPhoneNumber = phoneData.e164Number.replace(phoneData.dialCode, "");
    command.subscriberId = this.data.subscriberId;

    this.#verificationCodesClient.verificationCodes_RequestPhoneChangeVerification(command).pipe(
      takeUntil(this._onDestroy),
      catchError(res => {
        const errorData = res.error || res;
        const message = errorData.message || this.#translate.instant('messages.phoneChangeVerificationFailed');
        this.#snackbar.error(message);
        this.formGroup.setErrors({ serverError: message });
        return EMPTY;
      }),
      tap(() => {
          this.dialogRef.close();
          this.#dialog.open(VerifyPhoneNumberComponent, {
              data: {
                requestPhoneChangeVerificationCommand: command,
                newPhoneNumber: command.newPhoneNumber,
                countryCode: command.countryCode
              }
            }
          );
      })
    ).subscribe();
  }




  onNoClick(): void {
    this.dialogRef.close();
  }

}
