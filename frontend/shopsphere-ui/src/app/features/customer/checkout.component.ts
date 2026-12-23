import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Address, Cart } from '../../core/models/models';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  template: `
    <div class="container py-4">
      <h1 class="ss-section-title mb-4">Checkout</h1>
      @if (cart && cart.items.length > 0) {
        <div class="row g-4">
          <div class="col-lg-8 d-flex flex-column gap-4">
            <div class="ss-card p-4">
              <div class="d-flex justify-content-between align-items-center mb-3">
                <h3 class="fs-6 fw-bold m-0">1. Shipping Address</h3>
                <a routerLink="/profile" class="small fw-semibold" style="color:var(--ss-primary);">Manage Addresses</a>
              </div>
              <div class="d-flex flex-column gap-2">
                @for (addr of addresses; track addr.id) {
                  <label class="addr-option" [class.selected]="selectedAddressId === addr.id">
                    <input type="radio" name="addr" [value]="addr.id" [(ngModel)]="selectedAddressId" />
                    <div>
                      <strong>{{ addr.label }} · {{ addr.fullName }}</strong>
                      <div class="small text-muted">{{ addr.addressLine1 }}, {{ addr.city }}, {{ addr.state }} {{ addr.postalCode }} · {{ addr.phoneNumber }}</div>
                    </div>
                  </label>
                } @empty {
                  <div class="text-muted small">No saved addresses yet. Add one in your <a routerLink="/profile" style="color:var(--ss-primary);">profile</a> to continue.</div>
                }
              </div>
            </div>

            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">2. Apply Coupon</h3>
              <div class="d-flex gap-2">
                <input class="ss-input" [(ngModel)]="couponCode" placeholder="Enter coupon (e.g. WELCOME10, SAVE500)" />
                <button class="ss-btn ss-btn-outline" (click)="applyCoupon()">Apply</button>
              </div>
              @if (couponMessage) {
                <div class="small mt-2" [style.color]="discountAmount > 0 ? '#059669' : '#dc2626'">{{ couponMessage }}</div>
              }
            </div>

            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">3. Payment Method</h3>
              <div class="d-flex flex-column gap-2">
                <label class="addr-option" [class.selected]="paymentProvider === 2">
                  <input type="radio" name="pay" [value]="2" [(ngModel)]="paymentProvider" />
                  <div>
                    <strong>Development Mock Payment (Instant Verified Capture)</strong>
                    <div class="small text-muted">Simulates server-side HMAC signature verification for local testing.</div>
                  </div>
                </label>
                <label class="addr-option" [class.selected]="paymentProvider === 1">
                  <input type="radio" name="pay" [value]="1" [(ngModel)]="paymentProvider" />
                  <div>
                    <strong>Razorpay Gateway (UPI, Cards, NetBanking)</strong>
                    <div class="small text-muted">Requires Razorpay test/live API keys configured on the server.</div>
                  </div>
                </label>
              </div>
            </div>
          </div>

          <div class="col-lg-4">
            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">Order Summary</h3>
              @for (item of cart.items; track item.id) {
                <div class="d-flex justify-content-between small mb-2">
                  <span>{{ item.productName }} × {{ item.quantity }}</span>
                  <span>₹{{ item.lineSubTotal | number:'1.0-0' }}</span>
                </div>
              }
              <hr />
              <div class="d-flex justify-content-between small mb-2"><span>Subtotal</span><span>₹{{ cart.subTotal | number:'1.2-2' }}</span></div>
              @if (discountAmount > 0) {
                <div class="d-flex justify-content-between small mb-2 text-success"><span>Coupon Discount</span><span>-₹{{ discountAmount | number:'1.2-2' }}</span></div>
              }
              <div class="d-flex justify-content-between small mb-2"><span>Tax</span><span>₹{{ cart.estimatedTax | number:'1.2-2' }}</span></div>
              <div class="d-flex justify-content-between small mb-3"><span>Shipping</span><span>{{ shippingFee === 0 ? 'FREE' : '₹' + shippingFee }}</span></div>
              <div class="d-flex justify-content-between fw-bold fs-5 mb-4"><span>Grand Total</span><span>₹{{ grandTotal | number:'1.2-2' }}</span></div>
              <button class="ss-btn ss-btn-primary w-100" [disabled]="!selectedAddressId || placing" (click)="placeOrder()">
                {{ placing ? 'Processing Order...' : 'Place Order & Pay' }}
              </button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .addr-option { display: flex; gap: 12px; align-items: flex-start; padding: 12px; border: 1px solid var(--ss-border); border-radius: 10px; cursor: pointer; }
    .addr-option.selected { border-color: var(--ss-primary); background: var(--ss-primary-soft); }
  `]
})
export class CheckoutComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);

  cart?: Cart;
  addresses: Address[] = [];
  selectedAddressId = '';
  couponCode = '';
  couponMessage = '';
  discountAmount = 0;
  paymentProvider = 2;
  placing = false;

  get shippingFee(): number {
    const net = (this.cart?.subTotal ?? 0) - this.discountAmount;
    return net >= 999 ? 0 : 79;
  }

  get grandTotal(): number {
    return Math.max(0, (this.cart?.subTotal ?? 0) - this.discountAmount + (this.cart?.estimatedTax ?? 0) + this.shippingFee);
  }

  ngOnInit(): void {
    this.api.getCart().subscribe(res => this.cart = res.data);
    this.api.getAddresses().subscribe(res => {
      this.addresses = res.data;
      this.selectedAddressId = res.data.find(a => a.isDefaultShipping)?.id || res.data[0]?.id || '';
    });
  }

  applyCoupon(): void {
    if (!this.couponCode || !this.cart) return;
    this.api.validateCoupon(this.couponCode, this.cart.subTotal).subscribe(res => {
      this.couponMessage = res.data.message;
      this.discountAmount = res.data.isValid ? res.data.discountAmount : 0;
    });
  }

  async placeOrder(): Promise<void> {
    if (!this.selectedAddressId) return;
    this.placing = true;

    this.api.placeOrder({
      shippingAddressId: this.selectedAddressId,
      couponCode: this.discountAmount > 0 ? this.couponCode : undefined,
      paymentProvider: this.paymentProvider
    }).subscribe({
      next: orderRes => {
        const order = orderRes.data;
        this.api.initiatePayment(order.id, this.paymentProvider).subscribe({
          next: async initRes => {
            if (this.paymentProvider === 2) {
              const paymentId = `mock_pay_${Date.now()}`;
              const sig = await this.sha256Hex(`${initRes.data.gatewayOrderId}|${paymentId}|shopsphere-mock`);
              this.api.verifyPayment({
                paymentId: initRes.data.paymentId,
                gatewayOrderId: initRes.data.gatewayOrderId,
                gatewayPaymentId: paymentId,
                signature: sig
              }).subscribe({
                next: () => {
                  this.api.cartCount.set(0);
                  this.notify.success(`Order ${order.orderNumber} confirmed!`);
                  this.router.navigate(['/orders', order.id]);
                },
                error: () => { this.placing = false; }
              });
            } else {
              this.notify.info('Order placed. Complete Razorpay checkout via gateway.');
              this.router.navigate(['/orders', order.id]);
            }
          },
          error: () => { this.placing = false; }
        });
      },
      error: () => { this.placing = false; }
    });
  }

  private async sha256Hex(message: string): Promise<string> {
    const data = new TextEncoder().encode(message);
    const hash = await crypto.subtle.digest('SHA-256', data);
    return Array.from(new Uint8Array(hash)).map(b => b.toString(16).padStart(2, '0')).join('');
  }
}

