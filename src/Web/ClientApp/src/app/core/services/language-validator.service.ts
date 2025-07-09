import { Injectable } from '@angular/core';
import { ValidatorFn, Validators } from '@angular/forms';
import {Language} from "../../web-api-client";

@Injectable({ providedIn: 'root' })
export class LanguageValidatorService {
  getPattern(language: Language): ValidatorFn {
    switch (language) {
      case Language.Hy: // Armenian
        return Validators.pattern(/^[Ա-Ֆա-ֆև \-]*$/);
      case Language.Ru: // Russian
        return Validators.pattern(/^[А-Яа-яЁё \-]*$/);
      case Language.En: // English
        return Validators.pattern(/^[A-Za-z \-]*$/);
      default:
        return Validators.nullValidator; // no pattern
    }
  }
}
