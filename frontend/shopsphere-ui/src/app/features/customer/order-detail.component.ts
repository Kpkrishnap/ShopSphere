import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { SignalRService } from '../../core/services/signalr.service';
import { ORDER_STATUS_LABELS, OrderDetail, SHIPMENT_STATUS_LABELS, Shipment } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-order-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, StatusBadgeComponent],
  template: `
    @if (order) {
      <div class="container py-4">
        <a routerLink="/orders" class="small text-muted d-inline-block mb-3">← Back to My Orders</a>
        <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-4">
          <div>
            <h1 class="ss-section-title">{{ order.orderNumber }}</h1>
            <div class="small text-muted">Placed {{ order.createdAt | date:'medium' }} · Live tracking enabled</div>
          </div>
          <div class="d-flex gap-2 align-items-center">
            <app-status-badge [label]="statusLabel(order.status)" [variant]="order.status === 7 ? 'success' : order.status === 8 ? 'danger' : 'info'" />
            <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="downloadInvoice()">↓ Invoice PDF</button>
            @if (order.status < 5) {
              <button class="ss-btn ss-btn-danger ss-btn-sm" (click)="cancelOrder()">Cancel Order</button>
            }
          </div>
        </div>

        <div class="row g-4">
          <div class="col-lg-8 d-flex flex-column gap-4">
            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">Items</h3>
              @for (item of order.items; track item.id) {
                <div class="d-flex gap-3 align-items-center py-2 border-bottom">
                  <img [src]="item.imageUrl || 'https://placehold.co/80x80'" style="width:64px;height:64px;border-radius:8px;object-fit:cover;" />
                  <div class="flex-grow-1">
                    <div class="fw-semibold">{{ item.productName }}</div>
                    <div class="small text-muted">{{ item.sku }} · Qty {{ item.quantity }} × ₹{{ item.unitPrice | number:'1.2-2' }}</div>
                  </div>
                  <div class="fw-bold">₹{{ item.lineTotal | number:'1.2-2' }}</div>
                </div>
              }
            </div>

            @if (shipment) {
              <div class="ss-card p-4">
                <h3 class="fs-6 fw-bold mb-2">Shipment Tracking</h3>
                <div class="small text-muted mb-3">{{ shipment.carrierName }} · Tracking: <strong>{{ shipment.trackingNumber }}</strong></div>
                <div class="timeline">
                  @for (ev of shipment.trackingEvents; track ev.eventTime) {
                    <div class="tl-item">
                      <div class="dot"></div>
                      <div>
                        <strong>{{ shipLabel(ev.status) }}</strong> — {{ ev.location }}
                        <div class="small text-muted">{{ ev.description }} · {{ ev.eventTime | date:'medium' }}</div>
                      </div>
                    </div>
                  }
                </div>
              </div>
            }

            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">Order Status Timeline</h3>
              <div class="timeline">
                @for (h of order.statusHistory; track h.changedAt) {
                  <div class="tl-item">
                    <div class="dot"></div>
                    <div>
                      <strong>{{ statusLabel(h.toStatus) }}</strong>
                      <div class="small text-muted">{{ h.notes || 'Status updated' }} · {{ h.changedAt | date:'medium' }}</div>
                    </div>
                  </div>
                }
              </div>
            </div>
          </div>

          <div class="col-lg-4 d-flex flex-column gap-4">
            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">Payment Summary</h3>
              <div class="d-flex justify-content-between small mb-2"><span>Subtotal</span><span>₹{{ order.subTotal | number:'1.2-2' }}</span></div>
              @if (order.discountAmount > 0) {
                <div class="d-flex justify-content-between small mb-2 text-success"><span>Discount</span><span>-₹{{ order.discountAmount | number:'1.2-2' }}</span></div>
              }
              <div class="d-flex justify-content-between small mb-2"><span>Tax</span><span>₹{{ order.taxAmount | number:'1.2-2' }}</span></div>
              <div class="d-flex justify-content-between small mb-3"><span>Shipping</span><span>₹{{ order.shippingFee | number:'1.2-2' }}</span></div>
              <hr />
              <div class="d-flex justify-content-between fw-bold fs-5"><span>Total</span><span>₹{{ order.totalAmount | number:'1.2-2' }}</span></div>
            </div>

            @if (order.status === 7) {
              <div class="ss-card p-4">
                <h3 class="fs-6 fw-bold mb-2">Request a Return</h3>
                <input class="ss-input mb-2" [(ngModel)]="returnReason" placeholder="Reason for return..." />
                <button class="ss-btn ss-btn-outline ss-btn-sm w-100" (click)="requestReturn()">Submit Return Request</button>
              </div>
            }
          </div>
        </div>
      </div>
    }
  `,
  styles: [`
    .timeline { display: flex; flex-direction: column; gap: 14px; border-left: 2px solid var(--ss-border); padding-left: 18px; margin-left: 6px; }
    .tl-item { position: relative; }
    .dot { position: absolute; left: -25px; top: 5px; width: 12px; height: 12px; border-radius: 50%; background: var(--ss-primary); border: 2px solid #fff; box-shadow: 0 0 0 2px var(--ss-primary-soft); }
  `]
})
export class OrderDetailComponent implements OnInit, OnDestroy {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly notify = inject(NotificationService);
  private readonly signalR = inject(SignalRService);

  order?: OrderDetail;
  shipment?: Shipment | null;
  returnReason = '';

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.load(id);
    this.signalR.connectOrderUpdates(payload => {
      if (payload.orderId === id) this.load(id);
    });
  }

  ngOnDestroy(): void { this.signalR.disconnect(); }

  load(id: string): void {
    this.api.getOrderById(id).subscribe(res => this.order = res.data);
    this.api.trackByOrder(id).subscribe(res => this.shipment = res.data);
  }

  downloadInvoice(): void {
    if (!this.order) return;
    this.api.downloadInvoice(this.order.id).subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Invoice-${this.order!.orderNumber}.pdf`;
      a.click();
      URL.revokeObjectURL(url);
    });
  }

  cancelOrder(): void {
    if (!this.order) return;
    this.api.cancelOrder(this.order.id, 'Cancelled by customer').subscribe(res => {
      this.order = res.data;
      this.notify.success('Order cancelled and stock released.');
    });
  }

  requestReturn(): void {
    if (!this.order || !this.returnReason) return;
    this.api.createReturn({
      orderId: this.order.id,
      reason: this.returnReason,
      items: this.order.items.map(i => ({ orderItemId: i.id, quantity: i.quantity, condition: 1 }))
    }).subscribe(() => {
      this.notify.success('Return request submitted.');
      this.returnReason = '';
      this.load(this.order!.id);
    });
  }

  statusLabel(s: number): string { return ORDER_STATUS_LABELS[s] || 'Unknown'; }
  shipLabel(s: number): string { return SHIPMENT_STATUS_LABELS[s] || 'Update'; }
}

