import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Wishlist } from '../../core/models/models';
import { EmptyStateComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-wishlist',
  standalone: true,
  imports: [CommonModule, RouterModule, EmptyStateComponent],
  template: `
    <div class="container py-4">
      <h1 class="ss-section-title mb-4">My Wishlist</h1>
      @if (wishlist && wishlist.items.length > 0) {
        <div class="row g-3">
          @for (item of wishlist.items; track item.id) {
            <div class="col-6 col-md-4 col-lg-3">
              <div class="ss-card overflow-hidden h-100 d-flex flex-column">
                <a [routerLink]="['/products', item.productSlug]">
                  <img [src]="item.imageUrl || 'https://placehold.co/400x400'" class="w-100" style="aspect-ratio:1/1;object-fit:cover;" />
                </a>
                <div class="p-3 d-flex flex-column gap-2 flex-grow-1">
                  <a [routerLink]="['/products', item.productSlug]" class="fw-bold small">{{ item.productName }}</a>
                  <div class="fw-bold">₹{{ item.price | number:'1.0-0' }}</div>
                  <div class="d-flex gap-2 mt-auto">
                    <button class="ss-btn ss-btn-primary ss-btn-sm flex-grow-1" [disabled]="!item.inStock" (click)="moveToCart(item.id, item.productId, item.productVariantId)">Move to Cart</button>
                    <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="remove(item.id)">✕</button>
                  </div>
                </div>
              </div>
            </div>
          }
        </div>
      } @else {
        <app-empty-state icon="♡" title="Your wishlist is empty" message="Save items you love for later." actionLabel="Explore Products" actionRoute="/catalog" />
      }
    </div>
  `
})
export class WishlistComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  wishlist?: Wishlist;

  ngOnInit(): void { this.api.getWishlist().subscribe(res => this.wishlist = res.data); }
  remove(id: string): void { this.api.removeFromWishlist(id).subscribe(res => this.wishlist = res.data); }
  moveToCart(wishlistItemId: string, productId: string, variantId?: string): void {
    this.api.addToCart(productId, variantId).subscribe(() => {
      this.api.removeFromWishlist(wishlistItemId).subscribe(res => {
        this.wishlist = res.data;
        this.notify.success('Moved to cart!');
      });
    });
  }
}

