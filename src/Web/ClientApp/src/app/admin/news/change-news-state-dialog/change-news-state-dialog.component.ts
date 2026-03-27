import { Component, Inject, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { TranslatePipe } from '@ngx-translate/core';
import { NewsState } from '../../../web-api-client';

@Component({
  selector: 'app-change-news-state-dialog',
  standalone: true,
  imports: [
    MatDialogModule,
    MatFormFieldModule,
    MatSelectModule,
    MatButtonModule,
    ReactiveFormsModule,
    TranslatePipe,
  ],
  templateUrl: './change-news-state-dialog.component.html',
  styles: [
    `
      .dialog-content {
        min-width: 300px;
        padding-top: 80px;

        form {
          padding-top: 10px;
        }
      }
      mat-form-field {
        width: 100%;
      }
    `,
  ],
})
export class ChangeNewsStateDialogComponent implements OnInit {
  form: FormGroup;
  stateOptions = [
    { value: NewsState.Confirmed, label: 'news.states.Confirmed' },
    { value: NewsState.Published, label: 'news.states.Published' },
  ];

  constructor(
    public dialogRef: MatDialogRef<ChangeNewsStateDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { state: NewsState },
  ) {}

  ngOnInit(): void {
    const defaultState =
      this.data.state === NewsState.Published ? NewsState.Confirmed : NewsState.Published;
    this.form = new FormGroup({
      state: new FormControl(defaultState, [Validators.required]),
    });
  }

  onSave(): void {
    if (this.form.valid) {
      this.dialogRef.close(this.form.value.state);
    }
  }
}
