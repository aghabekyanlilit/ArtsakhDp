import { Injectable } from '@angular/core';
import { MatSnackBar, MatSnackBarConfig } from '@angular/material/snack-bar';

export type SnackbarMessageType = 'success' | 'error';

@Injectable({
  providedIn: 'root'
})
export class SnackbarService {

  private _defaultAction = 'ok';

  constructor(
    private _snackbar: MatSnackBar
  ) {
  }

  success = (key: string, action?: string) => {
    action = action || this._defaultAction;
    this._openSnackbar(
      `${key}`,
      `${action}`,
      'success');
  }

  error = (key: string, action?: string) => {
    action = action || this._defaultAction;
    this._openSnackbar(
      `${key}`,
      `${action}`,
      'error');
  }

  private _openSnackbar = (key: string, action: string, type: SnackbarMessageType) => {
    action = action || this._defaultAction;
    this._snackbar.open(
      key,
      action,
      this._getConfigs(type));
  }

  private _getConfigs(type: SnackbarMessageType): MatSnackBarConfig {
    return {
      panelClass: type === 'success' ? 'snackbar-success' : 'snackbar-error',
      horizontalPosition: 'right',
      duration: 5000
    };
  }
}
