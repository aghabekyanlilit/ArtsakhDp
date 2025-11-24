import {Injectable} from '@angular/core';
import {FormControl} from '@angular/forms';

@Injectable({providedIn: 'root'})
export class WhiteSpaceValidatorService {
  noWhitespaceValidator(control: FormControl) {
    if(!control.value)
      return null;

    return control.value.trim().length == 0 ? {'whitespace': true} : null;
  }
}
