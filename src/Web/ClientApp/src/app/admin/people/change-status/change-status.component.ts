import {Component, inject} from '@angular/core';
import {MatButton} from "@angular/material/button";
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {MatError, MatFormField, MatLabel} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgForOf, NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {LanguageValidatorService} from "../../../core/services/language-validator.service";
import {PeopleService} from "../people.service";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {ResetPasswordCommand} from "../../../auth-api-client";
import {catchError, tap} from "rxjs/operators";
import {ChangeVerificationStatusCommand, VerificationStatus} from "../../../web-api-client";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";

export interface ChangeStatusData {
  currentStatus: VerificationStatus,
  entityId: string,
  fullName: string
}
@Component({
  selector: 'app-change-status',
  standalone: true,
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatError,
    MatFormField,
    MatInput,
    MatLabel,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatOption,
    MatSelect,
    NgForOf
  ],
  templateUrl: './change-status.component.html',
  styleUrl: './change-status.component.css'
})
export class ChangeStatusComponent {
  #people = inject(PeopleService);
  #fb = inject(FormBuilder);
  #dialogRef = inject(MatDialogRef<any>);

  _onDestroy = new Subject();
  readonly data = inject<ChangeStatusData>(MAT_DIALOG_DATA);

  formGroup: FormGroup;
  verificationStatuses = Object.keys(VerificationStatus)
    .filter(key => !isNaN(Number(key)))          // Get numeric keys
    .map(key => Number(key))
    .filter(value => value !== VerificationStatus.None && value !== this.data.currentStatus); // Exclude `None`

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      newStatus: ['', Validators.required],
      comment: [''],
    })
  }

  submit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    let command = Object.assign(new ChangeVerificationStatusCommand(), this.formGroup.value);
    command.entityId = this.data.entityId;

    this.#people.changeVerificationStatus(command).pipe(
      takeUntil(this._onDestroy),
      tap(x=>{
        this.#dialogRef.close(true);
      }),
      catchError(x=> {
        return EMPTY;
      })
    ).subscribe();
  }

  protected readonly VerificationStatus = VerificationStatus;
}
