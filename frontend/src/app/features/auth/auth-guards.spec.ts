import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { authGuard, guestGuard } from './auth-guards';
import { AuthStore } from './auth-store';

describe('route guards', () => {
  function resultOf(guard: CanActivateFn, isAuthenticated: boolean): unknown {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthStore, useValue: { isAuthenticated: () => isAuthenticated } },
      ],
    });

    const result = TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );

    return result instanceof UrlTree ? TestBed.inject(Router).serializeUrl(result) : result;
  }

  it('lets a logged-in user into the application', () => {
    expect(resultOf(authGuard, true)).toBe(true);
  });

  it('sends an anonymous visitor to the login page', () => {
    expect(resultOf(authGuard, false)).toBe('/login');
  });

  it('lets an anonymous visitor see the login and sign-up pages', () => {
    expect(resultOf(guestGuard, false)).toBe(true);
  });

  it('sends a logged-in user away from the login and sign-up pages', () => {
    expect(resultOf(guestGuard, true)).toBe('/');
  });
});
