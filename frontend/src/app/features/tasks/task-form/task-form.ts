import { Component, OnInit, inject, input, output } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Autofocus } from '../../../shared/autofocus';
import { ErrorAlert } from '../../../shared/error-alert/error-alert';
import { notBlank, shouldShowError } from '../../../shared/form-validation';
import { STATUS_LABELS, TASK_STATUSES, Task, TaskInput, TaskStatus } from '../task';

// Same limits as the API, so the browser stops over-long input before a round trip.
const TITLE_MAX_LENGTH = 100;
const DESCRIPTION_MAX_LENGTH = 1000;

@Component({
  selector: 'app-task-form',
  imports: [ReactiveFormsModule, Autofocus, ErrorAlert],
  templateUrl: './task-form.html',
  styleUrl: './task-form.scss',
})
export class TaskForm implements OnInit {
  readonly taskToEdit = input<Task>();
  readonly isSubmitting = input(false);
  readonly error = input<unknown>(null);

  readonly submitted = output<TaskInput>();
  readonly cancelled = output<void>();

  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly form = this.formBuilder.group({
    title: ['', [Validators.required, notBlank, Validators.maxLength(TITLE_MAX_LENGTH)]],
    description: ['', Validators.maxLength(DESCRIPTION_MAX_LENGTH)],
    status: this.formBuilder.control<TaskStatus>('Todo'),
    dueDate: [''],
  });
  protected readonly statuses = TASK_STATUSES;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly titleMaxLength = TITLE_MAX_LENGTH;
  protected readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;
  protected readonly shouldShowError = shouldShowError;

  ngOnInit(): void {
    const taskToEdit = this.taskToEdit();

    if (taskToEdit) {
      this.form.setValue({
        title: taskToEdit.title,
        description: taskToEdit.description ?? '',
        status: taskToEdit.status,
        dueDate: taskToEdit.dueDate ?? '',
      });
    }
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { title, description, status, dueDate } = this.form.getRawValue();

    this.submitted.emit({
      title: title.trim(),
      description: description.trim() || null,
      status,
      dueDate: dueDate || null,
    });
  }
}
