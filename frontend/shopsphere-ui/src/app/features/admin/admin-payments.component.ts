import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../core/services/api.service';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-payments',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent],
  template: `
    <h1 class="ss-section-title mb-4">Payment Monitoring</h1>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Order #</th><th>Provider</th><th>Gateway Payment ID</th><th>Amount</th><th>Refunded</th><th>Verified</th><th>Status</th><th>Date</th></tr></thead>
        <tbody>
          @for (p of payments; track p.id) {
            <tr>
              <td class="fw-bold">{{ p.orderNumber }}</td>
              <td>{{ p.provider === 1 ? 'Razorpay' : 'Mock' }}</td>
              <td><code>{{ p.gatewayPaymentId || p.gatewayOrderId || '—' }}</code></td>
              <td class="fw-semibold">{{ p.currency }} {{ p.amount | number:'1.2-2' }}</td>
              <td>{{ p.refundedAmount | number:'1.2-2' }}</td>
              <td><app-status-badge [label]="p.signatureVerified ? 'Verified' : 'Pending'" [variant]="p.signatureVerified ? 'success' : 'warning'" /></td>
              <td><app-status-badge [label]="statusLabel(p.status)" [variant]="p.status === 3 ? 'success' : p.status === 4 ? 'danger' : 'info'" /></td>
              <td class="small text-muted">{{ p.createdAt | date:'short' }}</td>
            </tr>
          } @empty {
            <tr><td colspan="8" class="text-center text-muted py-4">No payments recorded yet.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AdminPaymentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  payments: any[] = [];
  ngOnInit(): void { this.api.getPayments().subscribe(res => this.payments = res.data.items); }
  statusLabel(s: number): string {
    return ({ 1: 'Pending', 2: 'Authorized', 3: 'Captured', 4: 'Failed', 5: 'Partially Refunded', 6: 'Refunded', 7: 'Cancelled' } as Record<number, string>)[s] || 'Unknown';
  }
}

