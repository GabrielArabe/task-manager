import { Task } from './task';

export function toLocalIsoDate(date: Date): string {
  const pad = (value: number) => String(value).padStart(2, '0');

  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

// Decided here rather than on the server because it depends on what day it is for whoever is
// looking at the screen.
export function isOverdue(
  task: Pick<Task, 'dueDate' | 'status'>,
  today = toLocalIsoDate(new Date()),
): boolean {
  return task.dueDate !== null && task.status !== 'Done' && task.dueDate < today;
}

// Same order the API returns, so a task created or edited here lands in its place without
// reloading the list.
export function sortTasks(tasks: Task[]): Task[] {
  return [...tasks].sort((a, b) => {
    const aDone = a.status === 'Done';
    const bDone = b.status === 'Done';

    if (aDone !== bDone) return aDone ? 1 : -1;

    if (a.dueDate !== b.dueDate) {
      if (a.dueDate === null) return 1;
      if (b.dueDate === null) return -1;
      return a.dueDate < b.dueDate ? -1 : 1;
    }

    return a.createdAt.localeCompare(b.createdAt);
  });
}

export function formatDueDate(isoDate: string): string {
  const [year, month, day] = isoDate.split('-').map(Number);

  // Built from parts so the date is not shifted by the browser's timezone.
  // The locale is fixed because the whole interface is written in English.
  return new Date(year, month - 1, day).toLocaleDateString('en', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  });
}
