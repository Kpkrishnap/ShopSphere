import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet } from '@angular/router';
import { LoadingService, NotificationService } from './core/services/notification.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet],
  template: `
    @if (loading.isLoading()) {
      <div class="progress-bar"></div>
    }
    <router-outlet />
    <div class="toast-stack">
      @for (t of notify.toasts(); track t.id) {
        <div class="toast" [ngClass]="t.type" (click)="notify.dismiss(t.id)">
          <span>{{ t.text }}</span>
          <button class="close">×</button>
        </div>
      }
    </div>
  `,
  styles: [`
    .progress-bar { position: fixed; top: 0; left: 0; right: 0; height: 3px; z-index: 9999; background: linear-gradient(90deg, #4f46e5, #0ea5e9, #4f46e5); background-size: 200% 100%; animation: slide 1.1s linear infinite; }
    @keyframes slide { from { background-position: 200% 0; } to { background-position: 0 0; } }
    .toast-stack { position: fixed; bottom: 20px; right: 20px; z-index: 9998; display: flex; flex-direction: column; gap: 10px; max-width: 380px; }
    .toast { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 12px 16px; border-radius: 10px; color: #fff; font-size: 0.875rem; font-weight: 500; box-shadow: 0 12px 28px rgba(15,23,42,.22); cursor: pointer; }
    .toast.success { background: #059669; }
    .toast.error { background: #dc2626; }
    .toast.warning { background: #d97706; }
    .toast.info { background: #0f172a; }
    .close { background: none; border: none; color: #fff; font-size: 1.2rem; cursor: pointer; padding: 0; line-height: 1; }
  `]
})
export class AppComponent {
  readonly notify = inject(NotificationService);
  readonly loading = inject(LoadingService);
}

