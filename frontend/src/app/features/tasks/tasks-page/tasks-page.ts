import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ErrorAlert } from '../../../shared/error-alert/error-alert';
import { Modal } from '../../../shared/modal/modal';
import { DeleteTaskDialog } from '../delete-task-dialog/delete-task-dialog';
import { STATUS_LABELS, TASK_STATUSES, Task, TaskInput, TaskStatus } from '../task';
import { TaskCard } from '../task-card/task-card';
import { TaskForm } from '../task-form/task-form';
import { TasksStore } from '../tasks-store';

type Filter = 'All' | TaskStatus;

@Component({
  selector: 'app-tasks-page',
  imports: [DeleteTaskDialog, ErrorAlert, Modal, TaskCard, TaskForm],
  providers: [TasksStore],
  templateUrl: './tasks-page.html',
  styleUrl: './tasks-page.scss',
})
export class TasksPage implements OnInit {
  protected readonly store = inject(TasksStore);

  protected readonly filters: { value: Filter; label: string }[] = [
    { value: 'All', label: 'All' },
    ...TASK_STATUSES.map((status) => ({ value: status, label: STATUS_LABELS[status] })),
  ];
  protected readonly activeFilter = signal<Filter>('All');

  protected readonly visibleTasks = computed(() => {
    const activeFilter = this.activeFilter();
    const tasks = this.store.tasks();

    return activeFilter === 'All' ? tasks : tasks.filter((task) => task.status === activeFilter);
  });

  protected readonly taskCountByFilter = computed<Record<Filter, number>>(() => {
    const tasks = this.store.tasks();
    const countOf = (status: TaskStatus) => tasks.filter((task) => task.status === status).length;

    return {
      All: tasks.length,
      Todo: countOf('Todo'),
      InProgress: countOf('InProgress'),
      Done: countOf('Done'),
    };
  });

  protected readonly taskInForm = signal<Task | 'new' | null>(null);
  protected readonly isSaving = signal(false);
  protected readonly saveError = signal<unknown>(null);

  protected readonly taskPendingDeletion = signal<Task | null>(null);
  protected readonly isDeleting = signal(false);
  protected readonly deleteError = signal<unknown>(null);

  protected readonly toggleError = signal<unknown>(null);

  ngOnInit(): void {
    this.store.load();
  }

  protected openForm(task: Task | 'new'): void {
    this.isSaving.set(false);
    this.saveError.set(null);
    this.taskInForm.set(task);
  }

  protected closeForm(): void {
    // The answer to a save still on its way would act on whichever dialog is open by then.
    if (this.isSaving()) return;

    this.taskInForm.set(null);
  }

  protected save(input: TaskInput): void {
    const taskInForm = this.taskInForm();

    if (!taskInForm) return;

    this.isSaving.set(true);
    this.saveError.set(null);

    const request =
      taskInForm === 'new' ? this.store.create(input) : this.store.update(taskInForm.id, input);

    request.subscribe({
      next: (savedTask) => {
        this.isSaving.set(false);
        this.closeForm();

        if (taskInForm === 'new') this.showAllTasksIfFilterHides(savedTask);
      },
      error: (error: unknown) => {
        this.saveError.set(error);
        this.isSaving.set(false);
      },
    });
  }

  protected openDeleteDialog(task: Task): void {
    this.isDeleting.set(false);
    this.deleteError.set(null);
    this.taskPendingDeletion.set(task);
  }

  protected closeDeleteDialog(): void {
    if (this.isDeleting()) return;

    this.taskPendingDeletion.set(null);
  }

  protected confirmDelete(): void {
    const task = this.taskPendingDeletion();

    if (!task) return;

    this.isDeleting.set(true);
    this.deleteError.set(null);

    this.store.delete(task.id).subscribe({
      next: () => {
        this.isDeleting.set(false);
        this.closeDeleteDialog();
      },
      error: (error: unknown) => {
        this.deleteError.set(error);
        this.isDeleting.set(false);
      },
    });
  }

  protected toggleDone(task: Task): void {
    this.toggleError.set(null);

    this.store
      .update(task.id, {
        title: task.title,
        description: task.description,
        dueDate: task.dueDate,
        status: task.status === 'Done' ? 'Todo' : 'Done',
      })
      .subscribe({ error: (error: unknown) => this.toggleError.set(error) });
  }

  private showAllTasksIfFilterHides(task: Task): void {
    const activeFilter = this.activeFilter();

    if (activeFilter !== 'All' && activeFilter !== task.status) this.activeFilter.set('All');
  }
}
