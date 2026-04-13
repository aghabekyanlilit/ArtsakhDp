import { Component, inject } from '@angular/core';
import {
  FormBuilder,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgIf } from '@angular/common';
import { NgxIntlTelInputModule } from 'ngx-intl-tel-input';
import { TranslatePipe } from '@ngx-translate/core';
import { EMPTY, finalize, Subject, takeUntil } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { AuthClient, VerifyCodeCommand } from '../../web-api-client';

@Component({
  selector: 'app-verify-code',
  standalone: true,
  imports: [
    FormsModule,
    MatButton,
    MatDialogActions,
    MatDialogContent,
    MatDialogTitle,
    MatFormField,
    MatInput,
    MatLabel,
    NgIf,
    NgxIntlTelInputModule,
    ReactiveFormsModule,
    TranslatePipe,
  ],
  templateUrl: './verify-code.component.html',
  styleUrl: './verify-code.component.css',
})
export class VerifyCodeComponent {
  formGroup: FormGroup;
  readonly dialogRef = inject(MatDialogRef<VerifyCodeComponent>);
  readonly data = inject<any>(MAT_DIALOG_DATA);
  #auth = inject(AuthClient);
  private _onDestroy = new Subject<void>();
  code: string = '';
  isLoading: boolean = false;

  onNoClick(): void {
    this.dialogRef.close();
  }
  constructor(private fb: FormBuilder) {}

  ngOnInit(): void {
    this.buildForm();
    this.code = this.data?.code;
  }

  buildForm(data?: any): any {
    this.formGroup = this.fb.group({
      code: ['', Validators.required],
    });
  }

  onSubmit() {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    this.isLoading = true;
    const command = Object.assign(new VerifyCodeCommand(), this.formGroup.value);
    this.#auth
      .auth_VerifyOneTimeCode(command)
      .pipe(
        takeUntil(this._onDestroy),
        tap((x) => {
          this.dialogRef.close(true);
        }),
        catchError((x) => {
          return EMPTY;
        }),
        finalize(() => {
          this.isLoading = false;
        }),
      )
      .subscribe();
  }

  resend() {
    this.isLoading = true;
    this.#auth
      .auth_SendOneTimeCode()
      .pipe(
        takeUntil(this._onDestroy),
        tap((res: any) => {
          this.isLoading = false;
          this.code = res.code;
        }),
        catchError(() => {
          this.isLoading = false;
          return EMPTY;
        }),
      )
      .subscribe();
  }
}
