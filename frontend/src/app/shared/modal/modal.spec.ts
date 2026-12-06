import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Autofocus } from '../autofocus';
import { Modal } from './modal';

/** Like the real forms: a component of its own inside the modal, with a field that asks for focus. */
@Component({
  selector: 'app-modal-content',
  imports: [Autofocus],
  template: `
    <p>Content</p>
    <input appAutofocus aria-label="Title" />
  `,
})
class Content {}

@Component({
  imports: [Modal, Content],
  template: `
    <button type="button" class="opener" (click)="open.set(true)">Open</button>
    @if (open()) {
      <app-modal heading="Edit task" (closeRequested)="open.set(false)">
        <app-modal-content />
      </app-modal>
    }
  `,
})
class Host {
  readonly open = signal(true);
}

describe('Modal', () => {
  afterEach(() => vi.restoreAllMocks());

  async function render({ open = true } = {}) {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.open.set(open);
    await fixture.whenStable();

    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  const closeButton = (element: HTMLElement) =>
    element.querySelector<HTMLButtonElement>('button[aria-label="Close"]')!;

  it('opens the native dialog as a modal, labelled by its heading', async () => {
    const showModal = vi.spyOn(HTMLDialogElement.prototype, 'showModal');
    const { element } = await render();
    const dialog = element.querySelector('dialog')!;

    expect(showModal).toHaveBeenCalledOnce();
    expect(dialog.open).toBe(true);
    expect(element.querySelector(`#${dialog.getAttribute('aria-labelledby')}`)?.textContent).toBe(
      'Edit task',
    );
    expect(dialog.textContent).toContain('Content');
  });

  it('does not show its heading as a browser tooltip', async () => {
    const { element } = await render();

    expect(element.querySelector('app-modal')?.hasAttribute('title')).toBe(false);
  });

  it('is already open when the element marked with appAutofocus receives the focus', async () => {
    // A closed dialog is not rendered, so the browser ignores focus() on anything inside it.
    let openWhenFocused: boolean | undefined;
    vi.spyOn(HTMLElement.prototype, 'focus').mockImplementation(function (this: HTMLElement) {
      openWhenFocused = this.closest('dialog')?.open;
    });

    await render();

    expect(openWhenFocused).toBe(true);
  });

  it('gives the focus back to whatever had it before the modal opened', async () => {
    const { fixture, element } = await render({ open: false });
    const opener = element.querySelector<HTMLButtonElement>('.opener')!;

    opener.focus();
    opener.click();
    await fixture.whenStable();
    expect(element.querySelector('dialog')?.contains(document.activeElement)).toBe(true);

    closeButton(element).click();
    await fixture.whenStable();

    expect(document.activeElement).toBe(opener);
  });

  it('asks the parent to close it from the close button', async () => {
    const { fixture, element } = await render();

    closeButton(element).click();
    await fixture.whenStable();

    expect(element.querySelector('dialog')).toBeNull();
  });

  it('asks the parent to close it when Esc cancels the dialog', async () => {
    const { fixture, element } = await render();
    const cancel = new Event('cancel', { cancelable: true });

    element.querySelector('dialog')!.dispatchEvent(cancel);
    await fixture.whenStable();

    expect(cancel.defaultPrevented).toBe(true);
    expect(element.querySelector('dialog')).toBeNull();
  });
});
