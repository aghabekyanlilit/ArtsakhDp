import {Component, DestroyRef, inject, OnInit} from '@angular/core';
import {MatButton, MatIconButton} from "@angular/material/button";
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
import {FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";
import {EMPTY, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {ChangeVerificationStatusCommand, VerificationStatus} from "../../../web-api-client";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {LostPropertiesService} from "../lost-properties.service";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {ActionType, InformationType} from "../../../auth-api-client";
import {HasPermissionDirective} from "../../../core/directives/permissions/has-permission.directive";
import {getActionType} from "./getActionType";
import {UserService} from "../../user/user.service";

export interface ChangeStatusData {
  entityId: string;
  currentStatus: VerificationStatus;
  informationType: InformationType;
  direction: 'ahead' | 'back' | 'reject';
  title: string;
  titleValue: string | null;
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
    NgForOf,
    HasPermissionDirective,
    MatIconButton
  ],
  templateUrl: './change-status.component.html',
  styleUrl: './change-status.component.css'
})
export class ChangeStatusComponent implements OnInit{
  #lostProperties = inject(LostPropertiesService);
  #dialogRef = inject(MatDialogRef<any>);
  #destroyRef = inject(DestroyRef);
  readonly data = inject<ChangeStatusData>(MAT_DIALOG_DATA);
  private user = inject(UserService).user;

  formGroup: FormGroup;
  verificationStatuses = Object.keys(VerificationStatus)
    .filter(key => !isNaN(Number(key)))
    .map(key => Number(key))
    .filter(value => value !== this.data.currentStatus);

  ngOnInit(): void {
    this.buildForm()

    if(this.data.direction == 'back' && this.user.roles.some(r => r == 'Admin' || r == 'Coordinator'))
      this.formGroup.addControl('newStatus', new FormControl('', Validators.required))
  }

  buildForm(): any {
    this.formGroup = new FormGroup({
      comment: new FormControl()
    })
  }

  submit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    let command = Object.assign(new ChangeVerificationStatusCommand(), this.formGroup.value);
    command.entityId = this.data.entityId;

    if(!!this.formGroup.get('newStatus') && !!this.formGroup.get('newStatus').value)
      command.newStatus = this.formGroup.get('newStatus').value;
    else if(this.data.direction != 'reject')
      command.newStatus = this.data.direction == 'ahead' ? this.data.currentStatus + 1 : this.data.currentStatus - 1;
    else
     command.newStatus = VerificationStatus.Rejected;

    this.#lostProperties.changeStatus(this.data.informationType, command).pipe(
      takeUntilDestroyed(this.#destroyRef),
      tap(x=>{
        this.#dialogRef.close(true);
      }),
      catchError(x=> {
        return EMPTY;
      })
    ).subscribe();


    // if person

    // let command = Object.assign(new ChangeVerificationStatusCommand(), this.formGroup.value);
    // command.entityId = this.data.entityId;
    //
    // this.#people.changeVerificationStatus(command).pipe(
    //   takeUntil(this._onDestroy),
    //   tap(x=>{
    //     this.#dialogRef.close(true);
    //   }),
    //   catchError(x=> {
    //     return EMPTY;
    //   })
    // ).subscribe();
  }

  protected readonly VerificationStatus = VerificationStatus;
  protected readonly ActionType = ActionType;
  protected readonly InformationType = InformationType;
  protected readonly getActionType = getActionType;
}
