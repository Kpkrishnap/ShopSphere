import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ProductListItem } from '../../core/models/models';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [CommonModule],
  template: `<span class="badge" [ngClass]="variant">{{ label }}</span>`,
  styles: [`
    .badge { display: inline-flex; align-items: center; padding: 3px 10px; border-radius: 999px; font-size: 0.72rem; font-weight: 700; letter-spacing: 0.02em; }
    .success { background: #ecfdf5; color: #047857; }
    .warning { background: #fffbeb; color: #b45309; }
    .danger { background: #fef2f2; color: #b91c1c; }
    .info { background: #eef2ff; color: #4338ca; }
    .neutral { background: #f1f5f9; color: #475569; }
  `]
})
export class StatusBadgeComponent {
  @Input() label = '';
  @Input() variant: 'success' | 'warning' | 'danger' | 'info' | 'neutral' = 'neutral';
}

@Component({
  selector: 'app-rating-stars',
  standalone: true,
  imports: [CommonModule],
  template: `
    <span class="stars" [title]="rating + ' out of 5'">
      @for (s of stars; track s) {
        <span [class.filled]="s <= Math.round(rating)">★</span>
      }
      @if (count !== undefined) {
        <span class="count">({{ count }})</span>
      }
    </span>
  `,
  styles: [`
    .stars { color: #cbd5e1; font-size: 0.875rem; display: inline-flex; align-items: center; gap: 1px; }
    .filled { color: #f59e0b; }
    .count { color: #64748b; font-size: 0.75rem; margin-left: 4px; }
  `]
})
export class RatingStarsComponent {
  @Input() rating = 0;
  @Input() count?: number;
  readonly stars = [1, 2, 3, 4, 5];
  readonly Math = Math;
}

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <div class="empty ss-card">
      <div class="icon">{{ icon }}</div>
      <h3>{{ title }}</h3>
      <p>{{ message }}</p>
      @if (actionLabel && actionRoute) {
        <a [routerLink]="actionRoute" class="ss-btn ss-btn-primary">{{ actionLabel }}</a>
      }
    </div>
  `,
  styles: [`
    .empty { padding: 48px 24px; text-align: center; }
    .icon { font-size: 2.5rem; margin-bottom: 12px; }
    h3 { margin: 0 0 6px; font-size: 1.1rem; }
    p { margin: 0 0 18px; color: #64748b; font-size: 0.9rem; }
  `]
})
export class EmptyStateComponent {
  @Input() icon = '📦';
  @Input() title = 'Nothing here yet';
  @Input() message = '';
  @Input() actionLabel?: string;
  @Input() actionRoute?: string;
}

@Component({
  selector: 'app-product-card',
  standalone: true,
  imports: [CommonModule, RouterModule, RatingStarsComponent],
  template: `
    <article class="card ss-card">
      <a [routerLink]="['/products', product.slug]" class="img-wrap">
        <img [src]="product.primaryImageUrl || 'https://placehold.co/600x600/f1f5f9/334155?text=ShopSphere'" [alt]="product.name" loading="lazy" />
        @if (discountPct > 0) {
          <span class="disc">-{{ discountPct }}%</span>
        }
        @if (product.totalAvailableStock === 0) {
          <span class="oos">Out of stock</span>
        }
      </a>
      <div class="body">
        <div class="meta">{{ product.brandName }} · {{ product.categoryName }}</div>
        <a [routerLink]="['/products', product.slug]" class="title">{{ product.name }}</a>
        <app-rating-stars [rating]="product.averageRating" [count]="product.reviewCount" />
        <div class="price-row">
          <span class="price">₹{{ product.effectivePrice | number:'1.0-0' }}</span>
          @if (product.compareAtPrice && product.compareAtPrice > product.effectivePrice) {
            <span class="compare">₹{{ product.compareAtPrice | number:'1.0-0' }}</span>
          }
        </div>
        <div class="actions">
          <button class="ss-btn ss-btn-primary ss-btn-sm flex-grow-1" [disabled]="product.totalAvailableStock === 0" (click)="addToCart.emit(product)">
            Add to Cart
          </button>
          <button class="ss-btn ss-btn-outline ss-btn-sm" title="Save to wishlist" (click)="addToWishlist.emit(product)">♡</button>
        </div>
      </div>
    </article>
  `,
  styles: [`
    .card { display: flex; flex-direction: column; overflow: hidden; transition: transform 0.18s ease, box-shadow 0.18s ease; height: 100%; }
    .card:hover { transform: translateY(-3px); box-shadow: var(--ss-shadow-md); }
    .img-wrap { position: relative; aspect-ratio: 1 / 1; background: #f1f5f9; overflow: hidden; display: block; }
    img { width: 100%; height: 100%; object-fit: cover; transition: transform 0.25s ease; }
    .card:hover img { transform: scale(1.03); }
    .disc { position: absolute; top: 10px; left: 10px; background: #dc2626; color: #fff; font-size: 0.7rem; font-weight: 700; padding: 3px 8px; border-radius: 999px; }
    .oos { position: absolute; bottom: 10px; left: 10px; right: 10px; background: rgba(15,23,42,.8); color: #fff; text-align: center; padding: 4px; font-size: 0.75rem; font-weight: 600; border-radius: 6px; }
    .body { padding: 14px; display: flex; flex-direction: column; gap: 6px; flex: 1; }
    .meta { font-size: 0.72rem; font-weight: 600; text-transform: uppercase; letter-spacing: 0.04em; color: #64748b; }
    .title { font-size: 0.94rem; font-weight: 700; color: #0f172a; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; min-height: 2.6em; }
    .price-row { display: flex; align-items: baseline; gap: 8px; margin-top: auto; padding-top: 4px; }
    .price { font-size: 1.1rem; font-weight: 800; color: #0f172a; }
    .compare { font-size: 0.82rem; color: #94a3b8; text-decoration: line-through; }
    .actions { display: flex; gap: 8px; margin-top: 8px; }
  `]
})
export class ProductCardComponent {
  @Input({ required: true }) product!: ProductListItem;
  @Output() addToCart = new EventEmitter<ProductListItem>();
  @Output() addToWishlist = new EventEmitter<ProductListItem>();

  get discountPct(): number {
    if (!this.product.compareAtPrice || this.product.compareAtPrice <= this.product.effectivePrice) return 0;
    return Math.round(((this.product.compareAtPrice - this.product.effectivePrice) / this.product.compareAtPrice) * 100);
  }
}

