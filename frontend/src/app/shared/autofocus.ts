import { Directive, ElementRef, afterNextRender, inject } from '@angular/core';

// The native `autofocus` attribute is not enough in a single-page app: the browser only honours
// it once per page load, and screens and dialogs here appear without one.
@Directive({
  selector: '[appAutofocus]',
})
export class Autofocus {
  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef);

    afterNextRender(() => element.nativeElement.focus());
  }
}
