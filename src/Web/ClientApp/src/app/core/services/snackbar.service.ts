import {Component, Inject, Injectable} from '@angular/core';
import {MAT_SNACK_BAR_DATA, MatSnackBar, MatSnackBarRef} from '@angular/material/snack-bar';
import {MatIcon} from "@angular/material/icon";
import {MatIconButton} from "@angular/material/button";

export type SnackbarMessageType = 'success' | 'error';

@Injectable({
  providedIn: 'root'
})
export class SnackbarService {

  constructor(
    private _snackbar: MatSnackBar
  ) {
  }

  success = (key: string) => {
    this._openSnackbar(
      `${key}`,
      'success');
  }

  error = (key: string) => {
    this._openSnackbar(
      `${key}`,
      'error');
  }

  private _openSnackbar = (key: string, type: SnackbarMessageType) => {
    const icon = type === 'success' ? 'check_circle' : 'error';
    this._snackbar.openFromComponent(SnackbarContentComponent, {
        data: {
          icon,
          key,
          type,
        },
        panelClass: type === 'success' ? 'snackbar-success' : 'snackbar-error',
        horizontalPosition: 'right',
        duration: 5000
      },
    );
  }
}


@Component({
  selector: 'app-snackbar-content',
  template: `
    <div class="snackbar-content">
      <mat-icon class="snackbar-icon material-icons-outlined" [class]="data.type">{{ data.icon }}</mat-icon>
      <span class="flex-auto">{{ data.key }}</span>
      <button mat-icon-button (click)="onActionClick()">
        <mat-icon>close</mat-icon>
      </button>
    </div>
  `,
  standalone: true,
  styles: [`
    .snackbar-content {
      display: flex;
      align-items: center;
    }

    .snackbar-icon {
      margin-right: 8px;
    }

    mat-icon.error {
      color: #de3730;
    }

    mat-icon.success {
      color: #00c561;
    }

    button {
      color: white;
    }
  `],
  imports: [
    MatIcon,
    MatIconButton
  ]
})
export class SnackbarContentComponent {
  constructor(@Inject(MAT_SNACK_BAR_DATA) public data: { icon: string, key: string, type: SnackbarMessageType },
              private snackBarRef: MatSnackBarRef<SnackbarContentComponent>) {
  }

  onActionClick() {
    this.snackBarRef.dismiss();
  }
}
