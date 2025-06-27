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
import {ChangePhoneNumberCommand, UsersClient} from "../../auth-api-client";
import {concatMap, EMPTY, filter, Subject, switchMap, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {RequestPhoneChangeVerificationCommand, VerificationCodesClient} from "../../web-api-client";
import {SnackbarService} from "../../core/services/snackbar.service";
import {VerifyPhoneNumberComponent} from "./verify-phone-number/verify-phone-number.component";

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

    const command = new RequestPhoneChangeVerificationCommand();
    command.newPhoneNumber = this.formGroup.get('phoneNumber').value.number;
    command.countryCode = this.formGroup.get('phoneNumber').value.dialCode;
    command.subscriberId = this.data.subscriberId;

    this.#verificationCodesClient.verificationCodes_RequestPhoneChangeVerification(command).pipe(
      takeUntil(this._onDestroy),
      catchError(error => {
        console.log(error);
       // this.formGroup.setErrors({ serverError: error.error?.message || 'Server error' });
        this.#snackbar.error(this.#translate.instant('messages.phoneChangeVerificationFailed'));
        // Return EMPTY to stop the pipeline
        return EMPTY;
      }),
      switchMap(() => {
          const dialogRef = this.#dialog.open(VerifyPhoneNumberComponent, {
              data: {
                requestPhoneChangeVerificationCommand: command
              }
            }
          );
          return dialogRef.afterClosed().pipe(
            filter(result => !!result),
            concatMap(() => this.changePhoneNumber())
          )
        }
      )).subscribe();
  }


  changePhoneNumber() {
    const cmd = new ChangePhoneNumberCommand();
    cmd.newPhoneNumber = this.formGroup.get('phoneNumber').value.number;
    cmd.countryCode = this.formGroup.get('phoneNumber').value.dialCode;

    return this.#user.users_ChangePhoneNumber(cmd).pipe(
      tap(() => {
        this.dialogRef.close(true);
        this.#snackbar.success(this.#translate.instant('messages.phoneNumberChangeSucceeded'));
      }),
      catchError(res => {
        const message = res.message || this.#translate.instant('messages.phoneNumberChangeFailed');
        this.#snackbar.error(message);
        return EMPTY;
      })
    );
  }

  onNoClick(): void {
    this.dialogRef.close();
  }

}
