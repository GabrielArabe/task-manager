import { Component, computed, input } from '@angular/core';
import { ApiError } from '../../api/api-error';

@Component({
  selector: 'app-error-alert',
  templateUrl: './error-alert.html',
  styleUrl: './error-alert.scss',
})
export class ErrorAlert {
  readonly error = input<unknown>(null);

  protected readonly message = computed(() => {
    const error = this.error();

    return error instanceof ApiError ? error.message : 'Something went wrong. Please try again.';
  });

  protected readonly validationErrors = computed(() => {
    const error = this.error();

    return error instanceof ApiError ? error.validationErrors : [];
  });
}
