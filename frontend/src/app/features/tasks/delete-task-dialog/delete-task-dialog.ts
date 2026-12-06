import { Component, input, output } from '@angular/core';
import { Autofocus } from '../../../shared/autofocus';
import { ErrorAlert } from '../../../shared/error-alert/error-alert';
import { Modal } from '../../../shared/modal/modal';
import { Task } from '../task';

@Component({
  selector: 'app-delete-task-dialog',
  imports: [Autofocus, ErrorAlert, Modal],
  templateUrl: './delete-task-dialog.html',
})
export class DeleteTaskDialog {
  readonly task = input.required<Task>();
  readonly isDeleting = input(false);
  readonly error = input<unknown>(null);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
}
