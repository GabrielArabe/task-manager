import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiError } from './api-error';
import { apiErrorInterceptor } from './api-error-interceptor';

describe('apiErrorInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiErrorInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  function requestFailingWith(status: number, body: object | string | null): unknown {
    let caught: unknown;

    http.get('/api/tasks').subscribe({ error: (error: unknown) => (caught = error) });
    backend.expectOne('/api/tasks').flush(body, { status, statusText: 'Error' });

    return caught;
  }

  it('lets successful responses through untouched', () => {
    let received: unknown;

    http.get('/api/tasks').subscribe((body) => (received = body));
    backend.expectOne('/api/tasks').flush([{ id: '1' }]);

    expect(received).toEqual([{ id: '1' }]);
  });

  it('turns validation problem details into one message per error', () => {
    const error = requestFailingWith(400, {
      title: 'Validation failed',
      errors: { title: ['Title is required.'], status: ['Status is not valid.'] },
    });

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({
      status: 400,
      message: 'Please fix the following:',
      validationErrors: ['Title is required.', 'Status is not valid.'],
    });
  });

  it('uses the problem detail as the message', () => {
    const error = requestFailingWith(401, {
      title: 'Unauthorized',
      detail: 'Invalid email or password.',
    });

    expect(error).toMatchObject({
      status: 401,
      message: 'Invalid email or password.',
      validationErrors: [],
    });
  });

  it('falls back to a plain message when the API sends no explanation', () => {
    expect(requestFailingWith(404, null)).toMatchObject({ message: 'That item no longer exists.' });
    expect(requestFailingWith(401, null)).toMatchObject({
      message: 'Your session has expired. Please log in again.',
    });
    expect(requestFailingWith(500, 'Internal Server Error')).toMatchObject({
      message: 'Something went wrong. Please try again.',
    });
  });

  it('explains network failures in plain language', () => {
    let caught: unknown;

    http.get('/api/tasks').subscribe({ error: (error: unknown) => (caught = error) });
    backend.expectOne('/api/tasks').error(new ProgressEvent('error'));

    expect(caught).toBeInstanceOf(ApiError);
    expect(caught).toMatchObject({
      status: 0,
      message: 'Could not reach the server. Check your connection and try again.',
    });
  });
});
