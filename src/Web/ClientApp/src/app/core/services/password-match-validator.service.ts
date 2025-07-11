import { Injectable } from '@angular/core';
import {AbstractControl, ValidationErrors, ValidatorFn, Validators} from '@angular/forms';

@Injectable({ providedIn: 'root' })
export class PasswordMatchValidatorService {
  passwordMatchValidator(passwordKey: string, confirmKey: string): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
      const password = group.get(passwordKey)?.value;
      const confirmPassword = group.get(confirmKey)?.value;

      if (password !== confirmPassword) {
        group.get(confirmKey)?.setErrors({ passwordMismatch: true });
        return { passwordMismatch: true };
      } else {
        // ✅ clear error if it was previously set
        if (group.get(confirmKey)?.hasError('passwordMismatch')) {
          group.get(confirmKey)?.setErrors(null);
        }
        return null;
      }
    };
  }
}
