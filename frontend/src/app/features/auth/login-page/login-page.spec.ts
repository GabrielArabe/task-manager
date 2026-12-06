import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { apiErrorInterceptor } from '../../../api/api-error-interceptor';
import { AuthStore } from '../auth-store';
import { LoginPage } from './login-page';

const session = {
  accessToken: 'new-token',
  expiresAt: '2026-01-01T11:00:00Z',
  user: { id: '1', name: 'Ada', email: 'ada@example.com' },
};

describe('LoginPage', () => {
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
    const fixture = TestBed.createComponent(LoginPage);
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
      email: field('login-email'),
      password: field('login-password'),
      submitButton: element.querySelector<HTMLButtonElement>('button[type="submit"]')!,
      errorOf: (control: HTMLInputElement) =>
        element.querySelector(`#${control.getAttribute('aria-describedby')}`)?.textContent,
      async submit(credentials?: { email: string; password: string }) {
        if (credentials) {
          type(field('login-email'), credentials.email);
          type(field('login-password'), credentials.password);
        }

        element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
        await fixture.whenStable();
      },
    };
  }

  it('logs in and opens the task list', async () => {
    const page = await render();

    await page.submit({ email: 'ada@example.com', password: 'secret-password' });

    const request = backend.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ email: 'ada@example.com', password: 'secret-password' });
    request.flush(session);
    await page.fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('asks for the missing fields instead of calling the API', async () => {
    const page = await render();
    expect(page.email.hasAttribute('aria-describedby')).toBe(false);

    await page.submit();

    backend.expectNone('/api/auth/login');
    expect(page.email.getAttribute('aria-invalid')).toBe('true');
    expect(page.errorOf(page.email)).toContain('Enter a valid email address.');
    expect(page.errorOf(page.password)).toContain('Enter your password.');
  });

  it('shows why the API rejected the login and lets the user try again', async () => {
    const page = await render();

    await page.submit({ email: 'ada@example.com', password: 'wrong-password' });
    backend
      .expectOne('/api/auth/login')
      .flush({ detail: 'Invalid email or password.' }, { status: 401, statusText: 'Unauthorized' });
    await page.fixture.whenStable();

    expect(page.element.querySelector('[role="alert"]')?.textContent).toContain(
      'Invalid email or password.',
    );
    expect(page.submitButton.disabled).toBe(false);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('explains that the session expired when that is what brought the user here', async () => {
    TestBed.inject(AuthStore).expireSession();

    const page = await render();

    expect(page.element.querySelector('[role="status"]')?.textContent).toContain(
      'Your session has expired.',
    );
  });

  it('shows no session notice on a normal visit', async () => {
    const page = await render();

    expect(page.element.querySelector('[role="status"]')).toBeNull();
  });

  it('does not show its heading as a browser tooltip', async () => {
    const page = await render();

    expect(page.element.querySelector('h1')?.textContent).toBe('Welcome back');
    expect(page.element.querySelector('app-auth-card')?.hasAttribute('title')).toBe(false);
  });
});
