import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { Task, TaskInput } from './task';
import { sortTasks } from './task-rules';

// Provided by the tasks page rather than in the root injector, so the list is
// discarded on logout and never shown to the next person who logs in.
@Injectable()
export class TasksStore {
  private readonly http = inject(HttpClient);
  private readonly _tasks = signal<Task[]>([]);
  private readonly _isLoading = signal(true);
  private readonly _loadError = signal<unknown>(null);

  readonly tasks = this._tasks.asReadonly();
  readonly isLoading = this._isLoading.asReadonly();
  readonly loadError = this._loadError.asReadonly();

  load(): void {
    this._isLoading.set(true);
    this._loadError.set(null);

    this.http.get<Task[]>('/api/tasks').subscribe({
      next: (tasks) => {
        this._tasks.set(tasks);
        this._isLoading.set(false);
      },
      error: (error: unknown) => {
        this._loadError.set(error);
        this._isLoading.set(false);
      },
    });
  }

  create(input: TaskInput): Observable<Task> {
    return this.http
      .post<Task>('/api/tasks', input)
      .pipe(tap((created) => this._tasks.update((tasks) => sortTasks([...tasks, created]))));
  }

  update(id: string, input: TaskInput): Observable<Task> {
    return this.http
      .put<Task>(`/api/tasks/${id}`, input)
      .pipe(
        tap((updated) =>
          this._tasks.update((tasks) =>
            sortTasks(tasks.map((task) => (task.id === id ? updated : task))),
          ),
        ),
      );
  }

  delete(id: string): Observable<void> {
    return this.http
      .delete<void>(`/api/tasks/${id}`)
      .pipe(tap(() => this._tasks.update((tasks) => tasks.filter((task) => task.id !== id))));
  }
}
