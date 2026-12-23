import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Cart } from '../../core/models/models';
import { EmptyStateComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CommonModule, RouterModule, EmptyStateComponent],
  template: `
    <div class="container py-4">
      <h1 class="ss-section-title mb-4">Shopping Cart</h1>
      @if (cart && cart.items.length > 0) {
        <div class="row g-4">
          <div class="col-lg-8 d-flex flex-column gap-3">
            @for (item of cart.items; track item.id) {
              <div class="ss-card p-3 d-flex gap-3 align-items-center">
                <img [src]="item.imageUrl || 'https://placehold.co/120x120'" class="item-img" />
                <div class="flex-grow-1">
                  <a [routerLink]="['/products', item.productSlug]" class="fw-bold">{{ item.productName }}</a>
                  <div class="small text-muted">{{ item.variantName || item.sku }}</div>
                  <div class="fw-semibold mt-1">₹{{ item.unitPrice | number:'1.2-2' }}</div>
                </div>
                <div class="d-flex align-items-center gap-2">
                  <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="updateQty(item.id, item.quantity - 1)">-</button>
                  <span class="fw-bold px-2">{{ item.quantity }}</span>
                  <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="updateQty(item.id, item.quantity + 1)">+</button>
                </div>
                <div class="text-end" style="min-width: 100px;">
                  <div class="fw-bold">₹{{ item.lineSubTotal | number:'1.2-2' }}</div>
                  <button class="btn-rem" (click)="remove(item.id)">Remove</button>
                </div>
              </div>
            }
          </div>
          <div class="col-lg-4">
            <div class="ss-card p-4">
              <h3 class="fs-6 fw-bold mb-3">Order Summary</h3>
              <div class="d-flex justify-content-between mb-2 small"><span>Subtotal ({{ cart.totalQuantity }} items)</span><span>₹{{ cart.subTotal | number:'1.2-2' }}</span></div>
              <div class="d-flex justify-content-between mb-2 small"><span>Estimated Tax</span><span>₹{{ cart.estimatedTax | number:'1.2-2' }}</span></div>
              <div class="d-flex justify-content-between mb-3 small"><span>Shipping</span><span>{{ cart.estimatedShipping === 0 ? 'FREE' : '₹' + cart.estimatedShipping }}</span></div>
              <hr />
              <div class="d-flex justify-content-between fw-bold fs-5 mb-4"><span>Total</span><span>₹{{ cart.estimatedTotal | number:'1.2-2' }}</span></div>
              <a routerLink="/checkout" class="ss-btn ss-btn-primary w-100">Proceed to Checkout →</a>
            </div>
          </div>
        </div>
      } @else {
        <app-empty-state icon="🛒" title="Your cart is empty" message="Explore our catalogue and add your favorite products." actionLabel="Browse Products" actionRoute="/catalog" />
      }
    </div>
  `,
  styles: [`
    .item-img { width: 84px; height: 84px; border-radius: 8px; object-fit: cover; background: #f1f5f9; }
    .btn-rem { background: none; border: none; color: #dc2626; font-size: 0.78rem; cursor: pointer; padding: 0; }
  `]
})
export class CartComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  cart?: Cart;

  ngOnInit(): void { this.api.getCart().subscribe(res => this.cart = res.data); }
  updateQty(id: string, qty: number): void { this.api.updateCartItem(id, qty).subscribe(res => this.cart = res.data); }
  remove(id: string): void { this.api.removeCartItem(id).subscribe(res => { this.cart = res.data; this.notify.info('Item removed.'); }); }
}

