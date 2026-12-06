import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { apiErrorInterceptor } from '../../../api/api-error-interceptor';
import { Task } from '../task';
import { TasksPage } from './tasks-page';

const report: Task = {
  id: '1',
  title: 'Write report',
  description: 'Quarterly numbers',
  status: 'Todo',
  dueDate: '2999-02-01',
  createdAt: '2026-01-01T10:00:00Z',
  updatedAt: '2026-01-01T10:00:00Z',
};

const groceries: Task = {
  ...report,
  id: '2',
  title: 'Buy groceries',
  description: null,
  status: 'Done',
  dueDate: null,
};

describe('TasksPage', () => {
  let fixture: ComponentFixture<TasksPage>;
  let element: HTMLElement;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiErrorInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(TasksPage);
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  });

  afterEach(() => backend.verify());

  async function answerInitialLoadWith(tasks: Task[]): Promise<void> {
    backend.expectOne('/api/tasks').flush(tasks);
    await fixture.whenStable();
  }

  const titles = () => Array.from(element.querySelectorAll('.task-title'), (t) => t.textContent);
  const card = (title: string) =>
    Array.from(element.querySelectorAll('article')).find((a) => a.textContent.includes(title))!;
  const button = (text: string, within: ParentNode = element) =>
    Array.from(within.querySelectorAll('button')).find((b) =>
      b.textContent.trim().startsWith(text),
    )!;

  async function click(target: HTMLElement): Promise<void> {
    target.click();
    await fixture.whenStable();
  }

  function submitNewTask(title: string): void {
    const dialog = element.querySelector('dialog')!;
    const titleField = dialog.querySelector<HTMLInputElement>('#task-title')!;

    titleField.value = title;
    titleField.dispatchEvent(new Event('input'));
    button('Create task', dialog).click();
    fixture.detectChanges();
  }

  async function pressEscape(): Promise<void> {
    element.querySelector('dialog')!.dispatchEvent(new Event('cancel', { cancelable: true }));
    await fixture.whenStable();
  }

  it('shows a loading message, then the tasks returned by the API', async () => {
    expect(element.querySelector('[role="status"]')?.textContent).toContain('Loading your tasks…');

    await answerInitialLoadWith([report, groceries]);

    expect(titles()).toEqual(['Write report', 'Buy groceries']);
    expect(element.querySelector('[role="status"]')).toBeNull();
  });

  it('filters the list by status and counts the tasks in each one', async () => {
    await answerInitialLoadWith([report, groceries]);

    expect(button('Done').textContent).toContain('1');
    await click(button('Done'));

    expect(titles()).toEqual(['Buy groceries']);
    expect(button('Done').getAttribute('aria-pressed')).toBe('true');
  });

  it('marks a task as done through the API and updates the card', async () => {
    await answerInitialLoadWith([report, groceries]);

    await click(card('Write report').querySelector<HTMLInputElement>('input[type="checkbox"]')!);

    const request = backend.expectOne('/api/tasks/1');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({
      title: 'Write report',
      description: 'Quarterly numbers',
      dueDate: '2999-02-01',
      status: 'Done',
    });
    request.flush({ ...report, status: 'Done' });
    await fixture.whenStable();

    expect(card('Write report').querySelector('.badge')?.textContent).toBe('Done');
  });

  it('invites the user to create a task when there are none', async () => {
    await answerInitialLoadWith([]);

    expect(element.querySelector('h2')?.textContent).toBe('No tasks yet');
    expect(button('Create a task')).toBeTruthy();
  });

  it('shows an error with a retry option when loading fails', async () => {
    backend.expectOne('/api/tasks').error(new ProgressEvent('error'));
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Could not reach the server.',
    );

    button('Try again').click();
    fixture.detectChanges();
    await answerInitialLoadWith([report]);

    expect(titles()).toEqual(['Write report']);
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  it('creates a task from the form and adds it to the list in order', async () => {
    await answerInitialLoadWith([groceries]);

    await click(button('New task'));
    submitNewTask('Write report');

    const request = backend.expectOne('/api/tasks');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      title: 'Write report',
      description: null,
      status: 'Todo',
      dueDate: null,
    });
    request.flush({ ...report, dueDate: null });
    await fixture.whenStable();

    expect(element.querySelector('dialog')).toBeNull();
    expect(titles()).toEqual(['Write report', 'Buy groceries']);
  });

  it('switches to all tasks when the new one would be hidden by the current filter', async () => {
    await answerInitialLoadWith([groceries]);
    await click(button('Done'));

    await click(button('New task'));
    submitNewTask('Write report');
    backend.expectOne('/api/tasks').flush({ ...report, dueDate: null });
    await fixture.whenStable();

    expect(button('All').getAttribute('aria-pressed')).toBe('true');
    expect(titles()).toEqual(['Write report', 'Buy groceries']);
  });

  it('keeps the current filter when the new task matches it', async () => {
    await answerInitialLoadWith([groceries]);
    await click(button('To do'));

    await click(button('New task'));
    submitNewTask('Write report');
    backend.expectOne('/api/tasks').flush({ ...report, dueDate: null });
    await fixture.whenStable();

    expect(button('To do').getAttribute('aria-pressed')).toBe('true');
    expect(titles()).toEqual(['Write report']);
  });

  it('keeps the form open until a save in progress is answered', async () => {
    await answerInitialLoadWith([]);
    await click(button('New task'));
    submitNewTask('Write report');

    await pressEscape();
    expect(element.querySelector('dialog')).not.toBeNull();

    backend.expectOne('/api/tasks').flush({ ...report, dueDate: null });
    await fixture.whenStable();
    expect(element.querySelector('dialog')).toBeNull();
  });

  it('keeps the form open and shows what the API rejected', async () => {
    await answerInitialLoadWith([report]);

    await click(button('Edit', card('Write report')));
    button('Save changes', element.querySelector('dialog')!).click();
    fixture.detectChanges();
    backend
      .expectOne('/api/tasks/1')
      .flush(
        { errors: { title: ['Title must be 100 characters or fewer.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    const dialog = element.querySelector('dialog')!;
    expect(dialog.querySelector('[role="alert"]')?.textContent).toContain(
      'Title must be 100 characters or fewer.',
    );
    expect(button('Save changes', dialog).disabled).toBe(false);
  });

  it('deletes a task only after the user confirms', async () => {
    await answerInitialLoadWith([report, groceries]);

    await click(button('Delete', card('Write report')));
    backend.expectNone('/api/tasks/1');
    button('Delete task', element.querySelector('dialog')!).click();
    fixture.detectChanges();

    const request = backend.expectOne('/api/tasks/1');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(titles()).toEqual(['Buy groceries']);
    expect(element.querySelector('dialog')).toBeNull();
  });

  it('keeps the confirmation open until a deletion in progress is answered', async () => {
    await answerInitialLoadWith([report]);
    await click(button('Delete', card('Write report')));
    button('Delete task', element.querySelector('dialog')!).click();
    fixture.detectChanges();

    await pressEscape();
    expect(element.querySelector('dialog')).not.toBeNull();

    backend.expectOne('/api/tasks/1').flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();
    expect(element.querySelector('dialog')).toBeNull();
  });

  it('lets the user close the form again after a failed save', async () => {
    await answerInitialLoadWith([]);
    await click(button('New task'));
    submitNewTask('Write report');
    backend.expectOne('/api/tasks').error(new ProgressEvent('error'));
    await fixture.whenStable();

    await pressEscape();

    expect(element.querySelector('dialog')).toBeNull();
  });
});
