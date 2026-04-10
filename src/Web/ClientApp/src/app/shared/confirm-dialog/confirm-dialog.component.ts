import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogModule,
  MatDialogRef,
} from '@angular/material/dialog';
import { TranslateModule } from '@ngx-translate/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { NgIf } from '@angular/common';
import { finalize } from 'rxjs';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [MatDialogModule, MatButtonModule, TranslateModule, MatProgressSpinnerModule, NgIf],
  templateUrl: './confirm-dialog.component.html',
  styleUrl: './confirm-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmDialogComponent implements OnInit {
  message: string | undefined;
  isLoading = signal(false);
  data = inject(MAT_DIALOG_DATA, { optional: true });
  private dialogRef = inject(MatDialogRef<ConfirmDialogComponent>);

  ngOnInit(): void {
    if (this.data?.message) {
      this.message = this.data.message;
    }
  }

  confirm() {
    if (this.data?.onConfirm) {
      this.isLoading.set(true);
      this.data.onConfirm().pipe(
        finalize(() => this.isLoading.set(false))
      ).subscribe({
        next: () => this.dialogRef.close(true),
        error: () => {} // Errors should be handled by the caller or a snackbar
      });
    } else {
      this.dialogRef.close(true);
    }
  }
}
