import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Autofocus } from '../../../shared/autofocus';
import { ErrorAlert } from '../../../shared/error-alert/error-alert';
import { shouldShowError } from '../../../shared/form-validation';
import { AuthCard } from '../auth-card/auth-card';
import { AuthStore } from '../auth-store';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, RouterLink, AuthCard, Autofocus, ErrorAlert],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  protected readonly error = signal<unknown>(null);
  protected readonly isSubmitting = signal(false);
  protected readonly sessionExpired = this.auth.sessionExpired;
  protected readonly shouldShowError = shouldShowError;

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.error.set(null);
    this.isSubmitting.set(true);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl('/'),
      error: (error: unknown) => {
        this.error.set(error);
        this.isSubmitting.set(false);
      },
    });
  }
}
