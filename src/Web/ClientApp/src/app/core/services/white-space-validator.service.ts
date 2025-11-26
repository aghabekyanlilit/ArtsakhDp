import {Injectable} from '@angular/core';
import {FormControl} from '@angular/forms';

@Injectable({providedIn: 'root'})
export class WhiteSpaceValidatorService {
  noWhitespaceValidator(control: FormControl) {
    if(!control.value)
      return null;

    return control.value.trim().length == 0 ? {'whitespace': true} : null;
  }

  noWhitespaceValidatorForEditor(control: FormControl) {
    if(!control.value)
      return null;

    const textWithNoHtmlTags = control.value.replace(/<[^>]+>/g, '');
    if(textWithNoHtmlTags.length == 0) return null;

    return textWithNoHtmlTags.replace(/&nbsp;/g, '').trim().length == 0 ? {'whitespace': true} : null;
  }

  requiredValidatorForEditor(control: FormControl) {
    if(!control.value)
      return null;

    const textWithNoHtmlTags = control.value.replace(/<[^>]+>/g, '');
    return textWithNoHtmlTags.length == 0 ? {'required': true} : null;
  }
}
