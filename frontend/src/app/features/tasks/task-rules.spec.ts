import { Task } from './task';
import { formatDueDate, isOverdue, sortTasks, toLocalIsoDate } from './task-rules';

function task(overrides: Partial<Task>): Task {
  return {
    id: crypto.randomUUID(),
    title: 'Task',
    description: null,
    status: 'Todo',
    dueDate: null,
    createdAt: '2026-01-01T10:00:00Z',
    updatedAt: '2026-01-01T10:00:00Z',
    ...overrides,
  };
}

describe('toLocalIsoDate', () => {
  it('formats the local calendar date with zero padding', () => {
    expect(toLocalIsoDate(new Date(2026, 0, 5, 23, 30))).toBe('2026-01-05');
  });
});

describe('formatDueDate', () => {
  it('shows the same calendar day regardless of the timezone', () => {
    expect(formatDueDate('2026-12-05')).toBe('Dec 5, 2026');
  });
});

describe('isOverdue', () => {
  const today = '2026-01-15';

  it('is true when the due date has passed and the task is not done', () => {
    expect(isOverdue({ dueDate: '2026-01-14', status: 'InProgress' }, today)).toBe(true);
  });

  it('is false on the due date itself', () => {
    expect(isOverdue({ dueDate: today, status: 'Todo' }, today)).toBe(false);
  });

  it('is false for finished tasks', () => {
    expect(isOverdue({ dueDate: '2026-01-14', status: 'Done' }, today)).toBe(false);
  });

  it('is false without a due date', () => {
    expect(isOverdue({ dueDate: null, status: 'Todo' }, today)).toBe(false);
  });
});

describe('sortTasks', () => {
  it('puts the soonest due date first and undated tasks last', () => {
    const sorted = sortTasks([
      task({ title: 'Undated' }),
      task({ title: 'Later', dueDate: '2026-03-01' }),
      task({ title: 'Sooner', dueDate: '2026-02-01' }),
    ]);

    expect(sorted.map((item) => item.title)).toEqual(['Sooner', 'Later', 'Undated']);
  });

  it('puts finished tasks after everything else', () => {
    const sorted = sortTasks([
      task({ title: 'Finished', status: 'Done', dueDate: '2026-01-01' }),
      task({ title: 'Undated' }),
      task({ title: 'Open', dueDate: '2026-02-01' }),
    ]);

    expect(sorted.map((item) => item.title)).toEqual(['Open', 'Undated', 'Finished']);
  });

  it('breaks ties by creation time', () => {
    const sorted = sortTasks([
      task({ title: 'Second', dueDate: '2026-02-01', createdAt: '2026-01-02T10:00:00Z' }),
      task({ title: 'First', dueDate: '2026-02-01', createdAt: '2026-01-01T10:00:00Z' }),
    ]);

    expect(sorted.map((item) => item.title)).toEqual(['First', 'Second']);
  });

  it('does not mutate the original list', () => {
    const original = [
      task({ title: 'B', dueDate: '2026-03-01' }),
      task({ title: 'A', dueDate: '2026-02-01' }),
    ];

    sortTasks(original);

    expect(original.map((item) => item.title)).toEqual(['B', 'A']);
  });
});
