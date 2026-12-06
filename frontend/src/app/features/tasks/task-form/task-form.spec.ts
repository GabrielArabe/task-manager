import { TestBed } from '@angular/core/testing';
import { ApiError } from '../../../api/api-error';
import { Task, TaskInput } from '../task';
import { TaskForm } from './task-form';

const existingTask: Task = {
  id: '1',
  title: 'Write report',
  description: 'Quarterly numbers',
  status: 'InProgress',
  dueDate: '2026-02-01',
  createdAt: '2026-01-01T10:00:00Z',
  updatedAt: '2026-01-01T10:00:00Z',
};

describe('TaskForm', () => {
  async function render(task?: Task) {
    const fixture = TestBed.createComponent(TaskForm);
    const element = fixture.nativeElement as HTMLElement;
    const submitted = vi.fn<(input: TaskInput) => void>();
    const cancelled = vi.fn<() => void>();

    fixture.componentRef.setInput('taskToEdit', task);
    fixture.componentInstance.submitted.subscribe(submitted);
    fixture.componentInstance.cancelled.subscribe(cancelled);
    await fixture.whenStable();

    const field = <T extends HTMLElement>(id: string) => element.querySelector<T>(`#${id}`)!;
    const button = (text: string) =>
      Array.from(element.querySelectorAll('button')).find((b) => b.textContent.trim() === text)!;

    return {
      fixture,
      element,
      submitted,
      cancelled,
      title: field<HTMLInputElement>('task-title'),
      description: field<HTMLTextAreaElement>('task-description'),
      status: field<HTMLSelectElement>('task-status'),
      dueDate: field<HTMLInputElement>('task-due-date'),
      button,
      async type(control: HTMLInputElement | HTMLTextAreaElement, text: string) {
        control.value = text;
        control.dispatchEvent(new Event('input'));
        await fixture.whenStable();
      },
      async click(text: string) {
        button(text).click();
        await fixture.whenStable();
      },
    };
  }

  it('submits a new task with trimmed text and empty optional fields as null', async () => {
    const form = await render();

    await form.type(form.title, '  Buy milk  ');
    await form.click('Create task');

    expect(form.submitted).toHaveBeenCalledWith({
      title: 'Buy milk',
      description: null,
      status: 'Todo',
      dueDate: null,
    });
  });

  it('starts with the values of the task being edited', async () => {
    const form = await render(existingTask);

    expect(form.title.value).toBe('Write report');
    expect(form.description.value).toBe('Quarterly numbers');
    expect(form.status.value).toBe('InProgress');
    expect(form.dueDate.value).toBe('2026-02-01');
    expect(form.button('Save changes')).toBeTruthy();
  });

  it('submits the edited values', async () => {
    const form = await render(existingTask);

    await form.type(form.description, '');
    form.status.value = 'Done';
    form.status.dispatchEvent(new Event('change'));
    await form.click('Save changes');

    expect(form.submitted).toHaveBeenCalledWith({
      title: 'Write report',
      description: null,
      status: 'Done',
      dueDate: '2026-02-01',
    });
  });

  it('asks for a title instead of submitting without one', async () => {
    const form = await render();
    expect(form.title.hasAttribute('aria-describedby')).toBe(false);

    await form.click('Create task');

    expect(form.submitted).not.toHaveBeenCalled();
    expect(form.title.getAttribute('aria-invalid')).toBe('true');
    const error = form.element.querySelector(`#${form.title.getAttribute('aria-describedby')}`);
    expect(error?.textContent).toContain('Enter a title.');
  });

  it('does not accept a title made only of spaces', async () => {
    const form = await render();

    await form.type(form.title, '   ');
    await form.click('Create task');

    expect(form.submitted).not.toHaveBeenCalled();
  });

  it('shows the errors the API reported for the last attempt', async () => {
    const form = await render(existingTask);

    form.fixture.componentRef.setInput(
      'error',
      new ApiError(400, 'Please fix the following:', ['Title is required.']),
    );
    await form.fixture.whenStable();

    expect(form.element.querySelector('[role="alert"]')?.textContent).toContain(
      'Title is required.',
    );
    expect(form.button('Save changes').disabled).toBe(false);
  });

  it('blocks a second submission while the first is being saved', async () => {
    const form = await render(existingTask);

    form.fixture.componentRef.setInput('isSubmitting', true);
    await form.fixture.whenStable();

    expect(form.button('Saving…').disabled).toBe(true);
  });

  it('cancels without submitting', async () => {
    const form = await render();

    await form.click('Cancel');

    expect(form.cancelled).toHaveBeenCalledOnce();
    expect(form.submitted).not.toHaveBeenCalled();
  });
});
