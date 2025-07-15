import {Component, inject} from '@angular/core';
import {MatButton} from "@angular/material/button";
import {
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle
} from "@angular/material/dialog";
import {TranslatePipe} from "@ngx-translate/core";
import {MatInput} from "@angular/material/input";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {MatFormFieldModule} from "@angular/material/form-field";
import {NgIf} from "@angular/common";

@Component({
  selector: 'app-disable-user-dialog',
  standalone: true,
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogTitle,
    TranslatePipe,
    MatDialogContent,
    MatInput,
    MatFormFieldModule,
    ReactiveFormsModule,
    NgIf
  ],
  templateUrl: './disable-user-dialog.component.html',
  styleUrl: './disable-user-dialog.component.css'
})
export class DisableUserDialogComponent {
  message: string | undefined;
  formGroup: FormGroup;
  #fb = inject(FormBuilder);
  readonly dialogRef = inject(MatDialogRef<DisableUserDialogComponent>);

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(): any {
    this.formGroup = this.#fb.group({
      reason: ['', Validators.required]
    })
  }

  onSubmit(): void {
    if (this.formGroup.valid) {
      this.dialogRef.close(this.formGroup.value);
    }
  }
}
