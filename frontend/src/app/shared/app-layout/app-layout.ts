import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthStore } from '../../features/auth/auth-store';

@Component({
  selector: 'app-layout',
  imports: [RouterOutlet],
  templateUrl: './app-layout.html',
  styleUrl: './app-layout.scss',
})
export class AppLayout {
  protected readonly auth = inject(AuthStore);
}
