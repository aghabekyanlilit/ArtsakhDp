import {Component, inject, OnInit} from '@angular/core';
import {FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatError, MatFormField, MatLabel} from "@angular/material/form-field";
import {MatOption} from "@angular/material/autocomplete";
import {MatSelect} from "@angular/material/select";
import {NgForOf, NgIf} from "@angular/common";
import {NgxIntlTelInputModule} from "ngx-intl-tel-input";
import {TranslatePipe, TranslateService} from "@ngx-translate/core";
import {AttachFamilyMemberRequest, PersonRelationshipsClient, RelationshipType} from "../../web-api-client";
import {
  MAT_DIALOG_DATA,
  MatDialogActions, MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {EMPTY, Subject, takeUntil} from "rxjs";
import {catchError, tap} from "rxjs/operators";
import {MatButton} from "@angular/material/button";
import {SnackbarService} from "../../core/services/snackbar.service";

@Component({
  selector: 'app-attach-family-member-dialog',
  standalone: true,
  imports: [
    FormsModule,
    MatError,
    MatFormField,
    MatLabel,
    MatOption,
    MatSelect,
    NgForOf,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
    MatDialogTitle,
    MatDialogContent,
    MatDialogActions,
    MatButton,
    MatDialogClose
  ],
  templateUrl: './attach-family-member-dialog.component.html',
  styleUrl: './attach-family-member-dialog.component.css'
})
export class AttachFamilyMemberDialogComponent implements OnInit {
  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  #snackbar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #personRelationships = inject(PersonRelationshipsClient);

  readonly dialogRef = inject(MatDialogRef<AttachFamilyMemberDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  private _onDestroy = new Subject<void>();
  relationshipTypes = Object.keys(RelationshipType).filter(key => !isNaN(Number(key)));

  protected readonly RelationshipType = RelationshipType;

  ngOnInit(): void {
    this.buildForm();
    console.log(this.data)
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      relationshipType: ['', Validators.required],
    })
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }
    const req = new AttachFamilyMemberRequest();
    req.personId = this.data.member.id;
    req.language = this.data.language;
    req.relationshipType = this.formGroup.controls['relationshipType'].value;
    this.#personRelationships.personRelationships_AttachFamilyMember(req).pipe(
      takeUntil(this._onDestroy),
      tap(result => {
        if (result.error) {
          const errorMsg = this.#translate.instant(`messages.${result.error?.code}`);
          this.dialogRef.close({ success: false, error: errorMsg });
          return;
        }

        this.dialogRef.close(true);
        this.#snackbar.success(this.#translate.instant('messages.familyMemberCreateSucceeded'))
      }),
      catchError(err => {
        this.#snackbar.error(this.#translate.instant('messages.familyMemberCreateFailed'))
        return EMPTY;
      })
    ).subscribe()
  }
}
