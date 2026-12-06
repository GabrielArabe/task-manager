export const TASK_STATUSES = ['Todo', 'InProgress', 'Done'] as const;

export type TaskStatus = (typeof TASK_STATUSES)[number];

export const STATUS_LABELS: Record<TaskStatus, string> = {
  Todo: 'To do',
  InProgress: 'In progress',
  Done: 'Done',
};

export interface Task {
  id: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  /** Calendar date as YYYY-MM-DD (no time, no timezone). */
  dueDate: string | null;
  createdAt: string;
  updatedAt: string;
}

export type TaskInput = Pick<Task, 'title' | 'description' | 'status' | 'dueDate'>;
