import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { RETURN_STATUS_LABELS, ReturnDto } from '../../core/models/models';
import { EmptyStateComponent, StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-my-returns',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, EmptyStateComponent],
  template: `
    <div class="container py-4">
      <div class="d-flex justify-content-between align-items-center mb-4">
        <h1 class="ss-section-title">My Returns & Refunds</h1>
        <a routerLink="/orders" class="ss-btn ss-btn-outline ss-btn-sm">← My Orders</a>
      </div>

      @if (returns.length > 0) {
        <div class="d-flex flex-column gap-3">
          @for (r of returns; track r.id) {
            <div class="ss-card p-4">
              <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-2">
                <div>
                  <strong>{{ r.returnNumber }}</strong>
                  <span class="text-muted small ms-2">Order: {{ r.orderNumber }}</span>
                </div>
                <app-status-badge [label]="label(r.status)" [variant]="r.status === 8 ? 'success' : r.status === 3 ? 'danger' : 'warning'" />
              </div>
              <div class="small text-secondary mb-2">Reason: {{ r.reason }}</div>
              <div class="d-flex flex-wrap justify-content-between small">
                <span>Requested Refund: <strong>₹{{ r.requestedRefundAmount | number:'1.2-2' }}</strong></span>
                @if (r.refundReference) {
                  <span>Refund Ref: <code>{{ r.refundReference }}</code></span>
                }
                <span class="text-muted">{{ r.createdAt | date:'mediumDate' }}</span>
              </div>
            </div>
          }
        </div>
      } @else {
        <app-empty-state icon="↩️" title="No return requests" message="Returns requested on delivered orders will appear here with live refund status." actionLabel="View My Orders" actionRoute="/orders" />
      }
    </div>
  `
})
export class MyReturnsComponent implements OnInit {
  private readonly api = inject(ApiService);
  returns: ReturnDto[] = [];
  ngOnInit(): void { this.api.getMyReturns().subscribe(res => this.returns = res.data.items); }
  label(s: number): string { return RETURN_STATUS_LABELS[s] || 'Unknown'; }
}

