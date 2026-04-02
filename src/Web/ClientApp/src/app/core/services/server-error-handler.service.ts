import { Injectable } from '@angular/core';
import {FormGroup} from '@angular/forms';

@Injectable({ providedIn: 'root' })
export class ServerErrorHandlerService {
  public handleServerError(validationErrors: any, form: FormGroup) {
    if(!validationErrors)
      return;

    Object.keys(validationErrors).forEach(prop => {
      const formControl = form.get(prop.charAt(0).toLowerCase() + prop.slice(1));
      if (formControl) {
        formControl.markAsTouched({ onlySelf: true });
        formControl.setErrors({ serverError: validationErrors[prop] });
      } else {
        let controlName = prop.split('.');
        if (controlName.length == 2) {
          let control = form.get(`${controlName[0].charAt(0).toLowerCase() + controlName[0].slice(1)}.${controlName[1].charAt(0).toLowerCase() + controlName[1].slice(1)}`);
          if (control) {
            control.markAsTouched({ onlySelf: true });
            control.setErrors({ serverError: validationErrors[prop] })
          } else {
             // Try to get the control from the top level (e.g. basic.Birthdate -> birthdate)
             let topLevelControl = form.get(controlName[1].charAt(0).toLowerCase() + controlName[1].slice(1));
             if (topLevelControl) {
               topLevelControl.markAsTouched({ onlySelf: true });
               topLevelControl.setErrors({ serverError: validationErrors[prop] });
             }
          }
        }
      }
    })
  }
}
