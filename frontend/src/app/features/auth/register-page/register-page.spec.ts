import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { apiErrorInterceptor } from '../../../api/api-error-interceptor';
import { RegisterPage } from './register-page';

const ada = { id: '1', name: 'Ada', email: 'ada@example.com' };
const session = { accessToken: 'new-token', expiresAt: '2026-01-01T11:00:00Z', user: ada };
const registration = { name: 'Ada', email: 'ada@example.com', password: 'secret-password' };

describe('RegisterPage', () => {
  let backend: HttpTestingController;
  let navigate: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiErrorInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    backend = TestBed.inject(HttpTestingController);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => backend.verify());

  async function render() {
    const fixture = TestBed.createComponent(RegisterPage);
    const element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();

    const field = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!;
    const type = (control: HTMLInputElement, text: string) => {
      control.value = text;
      control.dispatchEvent(new Event('input'));
    };

    return {
      fixture,
      element,
      name: field('register-name'),
      email: field('register-email'),
      password: field('register-password'),
      submitButton: element.querySelector<HTMLButtonElement>('button[type="submit"]')!,
      errorOf: (control: HTMLInputElement) =>
        element.querySelector(`#${control.getAttribute('aria-describedby')}`),
      async submit(values?: typeof registration) {
        if (values) {
          type(field('register-name'), values.name);
          type(field('register-email'), values.email);
          type(field('register-password'), values.password);
        }

        element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
        await fixture.whenStable();
      },
    };
  }

  it('creates the account, logs in and opens the task list', async () => {
    const page = await render();

    await page.submit(registration);

    const register = backend.expectOne('/api/auth/register');
    expect(register.request.body).toEqual(registration);
    register.flush(ada);
    backend.expectOne('/api/auth/login').flush(session);
    await page.fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('asks for valid data instead of calling the API', async () => {
    const page = await render();
    expect(page.name.hasAttribute('aria-describedby')).toBe(false);

    await page.submit({ name: '   ', email: 'not-an-email', password: 'short' });

    backend.expectNone('/api/auth/register');
    expect(page.errorOf(page.name)?.textContent).toContain('Enter your name.');
    expect(page.errorOf(page.email)?.textContent).toContain('Enter a valid email address.');
    expect(page.errorOf(page.password)?.classList).toContain('field-error');
  });

  it('shows what the API rejected and lets the user try again', async () => {
    const page = await render();

    await page.submit(registration);
    backend
      .expectOne('/api/auth/register')
      .flush(
        { detail: 'An account with this email already exists.' },
        { status: 409, statusText: 'Conflict' },
      );
    await page.fixture.whenStable();

    expect(page.element.querySelector('[role="alert"]')?.textContent).toContain(
      'An account with this email already exists.',
    );
    expect(page.submitButton.disabled).toBe(false);
    expect(navigate).not.toHaveBeenCalled();
  });
});
