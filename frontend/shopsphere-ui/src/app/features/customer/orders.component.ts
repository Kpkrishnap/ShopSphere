import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { ORDER_STATUS_LABELS, OrderSummary } from '../../core/models/models';
import { EmptyStateComponent, StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, EmptyStateComponent],
  template: `
    <div class="container py-4">
      <div class="d-flex justify-content-between align-items-center mb-4">
        <h1 class="ss-section-title">My Orders</h1>
        <a routerLink="/returns" class="ss-btn ss-btn-outline ss-btn-sm">My Returns & Refunds →</a>
      </div>
      @if (orders.length > 0) {
        <div class="d-flex flex-column gap-3">
          @for (o of orders; track o.id) {
            <a [routerLink]="['/orders', o.id]" class="ss-card p-3 d-flex flex-wrap justify-content-between align-items-center gap-3">
              <div>
                <div class="fw-bold">{{ o.orderNumber }}</div>
                <div class="small text-muted">{{ o.createdAt | date:'medium' }} · {{ o.itemCount }} item(s)</div>
              </div>
              <div class="d-flex align-items-center gap-3">
                <app-status-badge [label]="statusLabel(o.status)" [variant]="statusVariant(o.status)" />
                <div class="fw-bold fs-6">₹{{ o.totalAmount | number:'1.2-2' }}</div>
                <span class="small fw-semibold" style="color:var(--ss-primary);">View →</span>
              </div>
            </a>
          }
        </div>
      } @else {
        <app-empty-state icon="📦" title="No orders yet" message="Once you place an order, you can track it and download invoices here." actionLabel="Start Shopping" actionRoute="/catalog" />
      }
    </div>
  `
})
export class OrdersComponent implements OnInit {
  private readonly api = inject(ApiService);
  orders: OrderSummary[] = [];

  ngOnInit(): void { this.api.getMyOrders().subscribe(res => this.orders = res.data.items); }
  statusLabel(s: number): string { return ORDER_STATUS_LABELS[s] || 'Unknown'; }
  statusVariant(s: number): 'success' | 'warning' | 'danger' | 'info' | 'neutral' {
    if (s === 7) return 'success';
    if (s === 8 || s === 11) return 'danger';
    if (s === 1 || s === 9) return 'warning';
    return 'info';
  }
}

