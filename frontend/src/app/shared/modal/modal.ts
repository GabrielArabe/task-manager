import {
  Component,
  DOCUMENT,
  DestroyRef,
  ElementRef,
  afterNextRender,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';

let nextId = 0;

// A thin wrapper over the native <dialog>: the browser provides the focus trap, the Esc key and
// the backdrop, so no modal library is needed.
@Component({
  selector: 'app-modal',
  templateUrl: './modal.html',
  styleUrl: './modal.scss',
})
export class Modal {
  readonly heading = input.required<string>();
  readonly closeRequested = output<void>();

  protected readonly headingId = `modal-heading-${nextId++}`;

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly elementFocusedBeforeOpening = inject(DOCUMENT).activeElement;

  constructor() {
    // Opened in the `write` phase, which runs before the default one used by `appAutofocus`:
    // a closed dialog is not rendered, so nothing inside it could receive the focus yet.
    afterNextRender({ write: () => this.dialog().nativeElement.showModal() });

    // The browser only returns the focus when the dialog closes itself; here the parent removes it.
    inject(DestroyRef).onDestroy(() => {
      if (this.elementFocusedBeforeOpening instanceof HTMLElement) {
        this.elementFocusedBeforeOpening.focus();
      }
    });
  }

  // Esc asks the dialog to close itself; the parent decides instead, so both stay in sync.
  protected requestClose(event: Event): void {
    event.preventDefault();
    this.closeRequested.emit();
  }
}
