import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { ORDER_STATUS_LABELS, OrderSummary } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-orders',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-4">
      <h1 class="ss-section-title">Order Management</h1>
      <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="exportCsv()">↓ Export Orders CSV</button>
    </div>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Order #</th><th>Customer</th><th>Date</th><th>Items</th><th>Total</th><th>Status</th><th>Update</th></tr></thead>
        <tbody>
          @for (o of orders; track o.id) {
            <tr>
              <td class="fw-bold">{{ o.orderNumber }}</td>
              <td><div>{{ o.customerName }}</div><div class="small text-muted">{{ o.customerEmail }}</div></td>
              <td>{{ o.createdAt | date:'mediumDate' }}</td>
              <td>{{ o.itemCount }}</td>
              <td class="fw-semibold">₹{{ o.totalAmount | number:'1.2-2' }}</td>
              <td><app-status-badge [label]="label(o.status)" [variant]="o.status === 7 ? 'success' : o.status === 8 ? 'danger' : 'info'" /></td>
              <td>
                <select class="ss-select" style="width:160px;padding:6px 8px;" [ngModel]="o.status" (ngModelChange)="changeStatus(o.id, +$event)">
                  @for (s of statuses; track s.value) { <option [ngValue]="s.value">{{ s.label }}</option> }
                </select>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AdminOrdersComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  orders: OrderSummary[] = [];
  statuses = Object.entries(ORDER_STATUS_LABELS).map(([k, v]) => ({ value: Number(k), label: v }));

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getAllOrders().subscribe(res => this.orders = res.data.items); }
  label(s: number): string { return ORDER_STATUS_LABELS[s] || 'Unknown'; }
  changeStatus(id: string, status: number): void {
    this.api.updateOrderStatus(id, status, 'Updated from Admin Portal').subscribe(() => {
      this.notify.success('Order status updated & customer notified.');
      this.load();
    });
  }
  exportCsv(): void {
    this.api.exportOrdersCsv().subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'shopsphere-orders.csv';
      a.click();
      URL.revokeObjectURL(url);
    });
  }
}

