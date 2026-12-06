import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { apiErrorInterceptor } from './api/api-error-interceptor';
import { routes } from './app.routes';
import { authInterceptor } from './features/auth/auth-interceptor';
import { AuthStore } from './features/auth/auth-store';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // Responses travel back through the list in reverse: the auth interceptor sees the raw 401
    // first, then the error interceptor turns whatever failed into an ApiError.
    provideHttpClient(withInterceptors([apiErrorInterceptor, authInterceptor])),
    // Runs before the first navigation, so the route guards already know if there is a session.
    provideAppInitializer(() => inject(AuthStore).restoreSession()),
  ],
};
