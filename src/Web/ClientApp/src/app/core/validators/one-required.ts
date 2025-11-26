import {FormGroup, ValidatorFn} from "@angular/forms";

export function atLeastOneRequired(keys: string[]): ValidatorFn {
  return (group: FormGroup) => {
    const hasOneChecked = keys.some(key => group.get(key)?.value);

    return hasOneChecked ? null : { atLeastOne: true };
  };
}
