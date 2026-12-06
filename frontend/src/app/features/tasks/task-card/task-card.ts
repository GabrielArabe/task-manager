import { Component, computed, input, output } from '@angular/core';
import { STATUS_LABELS, Task } from '../task';
import { formatDueDate, isOverdue } from '../task-rules';

@Component({
  selector: 'app-task-card',
  templateUrl: './task-card.html',
  styleUrl: './task-card.scss',
})
export class TaskCard {
  readonly task = input.required<Task>();

  readonly toggleDone = output<Task>();
  readonly edit = output<Task>();
  readonly delete = output<Task>();

  protected readonly done = computed(() => this.task().status === 'Done');
  protected readonly overdue = computed(() => isOverdue(this.task()));
  protected readonly statusLabel = computed(() => STATUS_LABELS[this.task().status]);
  protected readonly badgeClass = computed(() => `badge-${this.task().status.toLowerCase()}`);

  protected readonly dueLabel = computed(() => {
    const { dueDate } = this.task();

    if (!dueDate) return 'No due date';

    return `Due ${formatDueDate(dueDate)}${this.overdue() ? ' · Overdue' : ''}`;
  });

  protected readonly markDoneLabel = computed(() => `Mark "${this.task().title}" as done`);
  protected readonly editLabel = computed(() => `Edit "${this.task().title}"`);
  protected readonly deleteLabel = computed(() => `Delete "${this.task().title}"`);

  protected requestToggleDone(event: Event): void {
    // The checkbox shows the saved status: it only changes once the API has confirmed the update.
    (event.target as HTMLInputElement).checked = this.done();
    this.toggleDone.emit(this.task());
  }
}
