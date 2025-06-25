import {Component, inject, OnInit} from '@angular/core';
import {MatButton} from "@angular/material/button";
import {MAT_DIALOG_DATA, MatDialogModule, MatDialogRef} from "@angular/material/dialog";
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatInput} from "@angular/material/input";
import {NgIf} from "@angular/common";
import {FormBuilder, FormGroup, ReactiveFormsModule, Validators} from "@angular/forms";
import {TranslatePipe} from "@ngx-translate/core";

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

  readonly dialogRef = inject(MatDialogRef<ChangeEmailDialogComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);

  ngOnInit(): void {
    this.buildForm()
  }

  buildForm(data?: any): any {
    this.formGroup = this.#fb.group({
      email: ['', Validators.required]
    })
  }

  onSubmit() {
    console.log(this.formGroup)
  }

  onNoClick(): void {
    this.dialogRef.close();
  }
}
