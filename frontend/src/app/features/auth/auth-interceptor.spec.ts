import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { tokenStorage } from '../../api/token-storage';
import { authInterceptor } from './auth-interceptor';
import { AuthStore } from './auth-store';

describe('authInterceptor', () => {
  const otherServer = 'https://example.com/data';

  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthStore;

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthStore);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => backend.verify());

  function requestAnsweredWith(status: number, url = '/api/tasks'): void {
    http.get(url).subscribe({ error: () => undefined });
    backend.expectOne(url).flush(null, { status, statusText: 'Error' });
  }

  it('sends the stored token to the API', () => {
    tokenStorage.set('my-token');

    http.get('/api/tasks').subscribe();

    const { request } = backend.expectOne('/api/tasks');
    expect(request.headers.get('Authorization')).toBe('Bearer my-token');
  });

  it('sends no Authorization header without a token', () => {
    http.get('/api/tasks').subscribe();

    const { request } = backend.expectOne('/api/tasks');
    expect(request.headers.has('Authorization')).toBe(false);
  });

  it('keeps the token away from other servers', () => {
    tokenStorage.set('my-token');

    http.get(otherServer).subscribe();

    const { request } = backend.expectOne(otherServer);
    expect(request.headers.has('Authorization')).toBe(false);
  });

  it('ends the session as expired when the API rejects the stored token', () => {
    tokenStorage.set('expired-token');

    requestAnsweredWith(401);

    expect(tokenStorage.get()).toBeNull();
    expect(auth.sessionExpired()).toBe(true);
  });

  it('does not end the session for a failed login, which carries no token', () => {
    requestAnsweredWith(401);

    expect(auth.sessionExpired()).toBe(false);
  });

  it('does not end the session for other errors', () => {
    tokenStorage.set('my-token');

    requestAnsweredWith(500);

    expect(tokenStorage.get()).toBe('my-token');
    expect(auth.sessionExpired()).toBe(false);
  });

  it('does not end the session because another server answered 401', () => {
    tokenStorage.set('my-token');

    requestAnsweredWith(401, otherServer);

    expect(tokenStorage.get()).toBe('my-token');
    expect(auth.sessionExpired()).toBe(false);
  });
});
