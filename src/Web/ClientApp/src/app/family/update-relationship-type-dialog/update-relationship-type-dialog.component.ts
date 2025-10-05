import {Component, inject} from '@angular/core';
import {PersonRelationshipsClient, RelationshipType, UpdateRelationshipTypeCommand} from "../../web-api-client";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {SnackbarService} from "../../core/services/snackbar.service";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {
  MAT_DIALOG_DATA,
  MatDialogActions, MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {MatButton} from "@angular/material/button";
import {MatError, MatFormField, MatLabel} from "@angular/material/form-field";
import {NgForOf, NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";

@Component({
  selector: 'app-update-relationship-type-dialog',
  standalone: true,
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatLabel,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatDialogClose,
    MatError,
    MatOption,
    MatSelect,
    NgForOf
  ],
  templateUrl: './update-relationship-type-dialog.component.html',
  styleUrl: './update-relationship-type-dialog.component.css'
})
export class UpdateRelationshipTypeDialogComponent {
  #translate = inject(TranslateService);
  #snackbar = inject(SnackbarService);
  #fb = inject(FormBuilder);
  #personRelationships = inject(PersonRelationshipsClient);
  #dialogRef = inject(MatDialogRef<UpdateRelationshipTypeDialogComponent>);
  data = inject<any>(MAT_DIALOG_DATA);
  formGroup: FormGroup;
  relationshipTypes = Object.keys(RelationshipType).filter(key => !isNaN(Number(key)));

  private _onDestroy = new Subject<void>();

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
      relationshipType: [this.data.relationshipType, Validators.required],
    })
  }
  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    let command = Object.assign(new UpdateRelationshipTypeCommand(), this.formGroup.value);
    command.fromPersonId = this.data.fromPersonId;
    command.toPersonId = this.data.toPersonId;

    this.#personRelationships.personRelationships_UpdateRelationshipType(command).pipe(
      takeUntil(this._onDestroy),
      tap(x => {
        this.#snackbar.success(this.#translate.instant('messages.familyMemberRelationshipTypeUpdateSucceeded'))
        this.#dialogRef.close(true);
      }),
      catchError(x => {
        if (!x.errors)
          this.#snackbar.error(x.message || this.#translate.instant('messages.familyMemberRelationshipTypeUpdateFailed'));
        return EMPTY
      })
    ).subscribe();
  }

  protected readonly RelationshipType = RelationshipType;
}
