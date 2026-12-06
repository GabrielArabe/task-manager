import { AbstractControl, Validators } from '@angular/forms';

export function shouldShowError(control: AbstractControl): boolean {
  return control.invalid && control.touched;
}

// `Validators.required` accepts text made only of spaces; this does not.
export const notBlank = Validators.pattern(/\S/);
