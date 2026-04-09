import {Component, inject, OnInit} from '@angular/core';
import {MatButton} from "@angular/material/button";
import {MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef} from "@angular/material/dialog";
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgIf} from "@angular/common";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {SnackbarService} from "../../core/services/snackbar.service";
import {
    ChangeEmailCommand,
  RequestEmailChangeVerificationCommand,
  UsersClient,
  VerificationCodesClient
} from "../../web-api-client";
import {concatMap, EMPTY, filter, Subject, switchMap, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {VerifyEmailComponent} from "./verify-email/verify-email.component";
import {OidcSecurityService} from "angular-auth-oidc-client";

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
    TranslatePipe
  ],
  templateUrl: './change-email-dialog.component.html',
  styleUrl: './change-email-dialog.component.css'
})
export class ChangeEmailDialogComponent implements OnInit {

  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  #dialog = inject(MatDialog);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #user = inject(UsersClient)
  #verificationCodesClient = inject(VerificationCodesClient)
  readonly dialogRef = inject(MatDialogRef<ChangeEmailDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #oidcSecurityService = inject(OidcSecurityService);
  private _onDestroy = new Subject<void>();

  ngOnInit(): void {
    this.buildForm();
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      email: ['', Validators.required]
    })
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const command = new RequestEmailChangeVerificationCommand();
    command.newEmail = this.formGroup.get('email').value;
    command.subscriberId = this.data.subscriberId;

    this.#verificationCodesClient.verificationCodes_RequestEmailChangeVerification(command).pipe(
      takeUntil(this._onDestroy),
      catchError((res) => {
        const errorData = res.error || res;
        const message = errorData.message || this.#translate.instant('messages.emailChangeVerificationFailed');
        this.#snackbar.error(message);
        this.formGroup.get('email')?.setErrors({ serverError: message });
        return EMPTY;
      }),
      tap(() => {
          this.dialogRef.close();
          this.#dialog.open(VerifyEmailComponent, {
              data: {
                requestEmailChangeVerificationCommand: command,
                newEmail: command.newEmail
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
