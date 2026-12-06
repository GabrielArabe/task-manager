import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './features/auth/auth-guards';
import { LoginPage } from './features/auth/login-page/login-page';
import { RegisterPage } from './features/auth/register-page/register-page';
import { TasksPage } from './features/tasks/tasks-page/tasks-page';
import { AppLayout } from './shared/app-layout/app-layout';

export const routes: Routes = [
  { path: 'login', component: LoginPage, canActivate: [guestGuard] },
  { path: 'register', component: RegisterPage, canActivate: [guestGuard] },
  {
    path: '',
    component: AppLayout,
    canActivate: [authGuard],
    children: [{ path: '', component: TasksPage }],
  },
  { path: '**', redirectTo: '' },
];
