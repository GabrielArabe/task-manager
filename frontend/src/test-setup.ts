// jsdom, where the unit tests run, does not implement the modal API of <dialog> yet.
// The tests only need the element to report itself as open, so this stand-in is enough;
// focus handling, Esc and the backdrop are the browser's job and are checked there.
HTMLDialogElement.prototype.showModal ??= function (this: HTMLDialogElement) {
  this.setAttribute('open', '');
};
