import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { tokenStorage } from '../../api/token-storage';
import { AuthStore, User } from './auth-store';

const ada: User = { id: '1', name: 'Ada', email: 'ada@example.com' };
const session = { accessToken: 'new-token', expiresAt: '2026-01-01T11:00:00Z', user: ada };

describe('AuthStore', () => {
  let auth: AuthStore;
  let backend: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });

    auth = TestBed.inject(AuthStore);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('starts without a user', () => {
    expect(auth.user()).toBeNull();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('keeps the token and the user after a login', () => {
    auth.login({ email: 'ada@example.com', password: 'secret-password' }).subscribe();

    const request = backend.expectOne('/api/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'ada@example.com', password: 'secret-password' });
    request.flush(session);

    expect(tokenStorage.get()).toBe('new-token');
    expect(auth.user()).toEqual(ada);
    expect(auth.isAuthenticated()).toBe(true);
  });

  it('stays logged out when the login is rejected', () => {
    auth
      .login({ email: 'ada@example.com', password: 'wrong' })
      .subscribe({ error: () => undefined });

    backend.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(tokenStorage.get()).toBeNull();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('logs the new user in right after registering', () => {
    const registration = { name: 'Ada', email: 'ada@example.com', password: 'secret-password' };

    auth.registerAndLogIn(registration).subscribe();

    const register = backend.expectOne('/api/auth/register');
    expect(register.request.body).toEqual(registration);
    register.flush(ada);

    const login = backend.expectOne('/api/auth/login');
    expect(login.request.body).toEqual({ email: 'ada@example.com', password: 'secret-password' });
    login.flush(session);

    expect(auth.user()).toEqual(ada);
  });

  it('restores the session of a stored token', () => {
    tokenStorage.set('stored-token');

    auth.restoreSession().subscribe();
    backend.expectOne('/api/auth/me').flush(ada);

    expect(auth.user()).toEqual(ada);
  });

  it('asks the API nothing when there is no stored token', () => {
    auth.restoreSession().subscribe();

    backend.expectNone('/api/auth/me');
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('drops a stored token the API no longer accepts', () => {
    tokenStorage.set('expired-token');
    let completedWithoutError = false;

    auth.restoreSession().subscribe({ complete: () => (completedWithoutError = true) });
    backend.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(completedWithoutError).toBe(true);
    expect(tokenStorage.get()).toBeNull();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('remembers that the session expired until the next login', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    tokenStorage.set('expired-token');

    auth.expireSession();

    expect(auth.sessionExpired()).toBe(true);
    expect(tokenStorage.get()).toBeNull();
    expect(navigate).toHaveBeenCalledWith('/login');

    auth.login({ email: 'ada@example.com', password: 'secret-password' }).subscribe();
    backend.expectOne('/api/auth/login').flush(session);

    expect(auth.sessionExpired()).toBe(false);
  });

  it('does not treat a logout as an expired session', () => {
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    auth.logout();

    expect(auth.sessionExpired()).toBe(false);
  });

  it('forgets the session and goes to the login page on logout', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    auth.login({ email: 'ada@example.com', password: 'secret-password' }).subscribe();
    backend.expectOne('/api/auth/login').flush(session);

    auth.logout();

    expect(tokenStorage.get()).toBeNull();
    expect(auth.user()).toBeNull();
    expect(navigate).toHaveBeenCalledWith('/login');
  });
});
