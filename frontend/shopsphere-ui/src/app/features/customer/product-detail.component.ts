import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../core/services/notification.service';
import { ProductDetail, Review } from '../../core/models/models';
import { RatingStarsComponent, StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-product-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, RatingStarsComponent, StatusBadgeComponent],
  template: `
    @if (product) {
      <div class="container py-4">
        <a routerLink="/catalog" class="small text-muted d-inline-block mb-3">← Back to Catalog</a>
        <div class="row g-4">
          <div class="col-lg-6">
            <div class="ss-card p-3">
              <img [src]="selectedImage || (product.images.length ? product.images[0].imageUrl : 'https://placehold.co/600x600/f1f5f9/334155?text=ShopSphere')" [alt]="product.name" class="main-img" />
              <div class="d-flex gap-2 mt-3 overflow-auto">
                @for (img of product.images; track img.id) {
                  <img [src]="img.imageUrl" class="thumb" [class.active]="selectedImage === img.imageUrl" (click)="selectedImage = img.imageUrl" />
                }
              </div>
            </div>
          </div>

          <div class="col-lg-6">
            <div class="d-flex gap-2 align-items-center mb-2">
              <app-status-badge [label]="product.brandName" variant="info" />
              <app-status-badge [label]="product.totalAvailableStock > 0 ? 'In Stock (' + product.totalAvailableStock + ')' : 'Out of Stock'"
                [variant]="product.totalAvailableStock > 10 ? 'success' : product.totalAvailableStock > 0 ? 'warning' : 'danger'" />
            </div>
            <h1 class="fw-bold mb-2">{{ product.name }}</h1>
            <app-rating-stars [rating]="product.averageRating" [count]="product.reviewCount" />
            <div class="price-box my-3">
              <span class="price">₹{{ currentPrice | number:'1.0-0' }}</span>
              @if (product.compareAtPrice && product.compareAtPrice > currentPrice) {
                <span class="compare">₹{{ product.compareAtPrice | number:'1.0-0' }}</span>
              }
              <div class="small text-muted">Inclusive of all taxes · SKU: {{ product.sku }}</div>
            </div>

            <p class="text-secondary">{{ product.description }}</p>

            @if (product.variants.length > 0) {
              <div class="mb-3">
                <label class="ss-label">Select Variant</label>
                <div class="d-flex flex-wrap gap-2">
                  @for (v of product.variants; track v.id) {
                    <button class="ss-btn ss-btn-sm" [ngClass]="selectedVariantId === v.id ? 'ss-btn-primary' : 'ss-btn-outline'"
                      (click)="selectedVariantId = v.id">
                      {{ v.name }} @if (v.priceAdjustment > 0) { (+₹{{ v.priceAdjustment }}) }
                    </button>
                  }
                </div>
              </div>
            }

            <div class="d-flex align-items-center gap-3 mt-4">
              <input class="ss-input" type="number" min="1" [max]="product.totalAvailableStock || 1" [(ngModel)]="quantity" style="width: 84px;" />
              <button class="ss-btn ss-btn-primary flex-grow-1" [disabled]="product.totalAvailableStock === 0" (click)="addToCart()">Add to Cart</button>
              <button class="ss-btn ss-btn-outline" (click)="addToWishlist()">♡ Save</button>
            </div>
          </div>
        </div>

        <section class="mt-5">
          <h2 class="ss-section-title mb-3">Customer Reviews ({{ reviews.length }})</h2>
          <div class="row g-4">
            <div class="col-lg-7 d-flex flex-column gap-3">
              @for (r of reviews; track r.id) {
                <div class="ss-card p-3">
                  <div class="d-flex justify-content-between align-items-center mb-1">
                    <strong>{{ r.title }}</strong>
                    <app-rating-stars [rating]="r.rating" />
                  </div>
                  <p class="mb-2 small text-secondary">{{ r.comment }}</p>
                  <div class="small text-muted">
                    {{ r.authorName }} · {{ r.createdAt | date:'mediumDate' }}
                    @if (r.isVerifiedPurchase) { <app-status-badge label="Verified Purchase" variant="success" class="ms-2" /> }
                  </div>
                </div>
              } @empty {
                <div class="ss-card p-4 text-muted">No reviews yet. Be the first to review this product!</div>
              }
            </div>
            <div class="col-lg-5">
              @if (auth.isAuthenticated()) {
                <div class="ss-card p-3">
                  <h3 class="fs-6 fw-bold mb-3">Write a Review</h3>
                  <div class="mb-2">
                    <label class="ss-label">Rating</label>
                    <select class="ss-select" [(ngModel)]="newReview.rating">
                      <option [ngValue]="5">5 - Excellent</option>
                      <option [ngValue]="4">4 - Good</option>
                      <option [ngValue]="3">3 - Average</option>
                      <option [ngValue]="2">2 - Below Average</option>
                      <option [ngValue]="1">1 - Poor</option>
                    </select>
                  </div>
                  <div class="mb-2">
                    <label class="ss-label">Title</label>
                    <input class="ss-input" [(ngModel)]="newReview.title" />
                  </div>
                  <div class="mb-3">
                    <label class="ss-label">Review</label>
                    <textarea class="ss-textarea" rows="3" [(ngModel)]="newReview.comment"></textarea>
                  </div>
                  <button class="ss-btn ss-btn-primary w-100" (click)="submitReview()">Submit Review</button>
                </div>
              }
            </div>
          </div>
        </section>
      </div>
    }
  `,
  styles: [`
    .main-img { width: 100%; aspect-ratio: 1/1; object-fit: cover; border-radius: 8px; background: #f1f5f9; }
    .thumb { width: 72px; height: 72px; object-fit: cover; border-radius: 8px; border: 2px solid transparent; cursor: pointer; }
    .thumb.active { border-color: var(--ss-primary); }
    .price-box .price { font-size: 2rem; font-weight: 800; }
    .price-box .compare { font-size: 1.1rem; color: #94a3b8; text-decoration: line-through; margin-left: 10px; }
  `]
})
export class ProductDetailComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);

  product?: ProductDetail;
  reviews: Review[] = [];
  selectedImage = '';
  selectedVariantId?: string;
  quantity = 1;
  newReview = { rating: 5, title: '', comment: '' };

  get currentPrice(): number {
    if (!this.product) return 0;
    const adj = this.product.variants.find(v => v.id === this.selectedVariantId)?.priceAdjustment ?? 0;
    return this.product.effectivePrice + adj;
  }

  ngOnInit(): void {
    const slug = this.route.snapshot.paramMap.get('slug')!;
    this.api.getProductBySlug(slug).subscribe(res => {
      this.product = res.data;
      this.selectedImage = res.data.images[0]?.imageUrl || '';
      this.selectedVariantId = res.data.variants[0]?.id;
      this.loadReviews(res.data.id);
    });
  }

  loadReviews(productId: string): void {
    this.api.getProductReviews(productId).subscribe(res => this.reviews = res.data.items);
  }

  addToCart(): void {
    if (!this.auth.isAuthenticated()) { this.router.navigate(['/auth/login']); return; }
    if (!this.product) return;
    this.api.addToCart(this.product.id, this.selectedVariantId, this.quantity)
      .subscribe(() => this.notify.success('Added to cart!'));
  }

  addToWishlist(): void {
    if (!this.auth.isAuthenticated()) { this.router.navigate(['/auth/login']); return; }
    if (!this.product) return;
    this.api.addToWishlist(this.product.id, this.selectedVariantId)
      .subscribe(() => this.notify.success('Saved to wishlist!'));
  }

  submitReview(): void {
    if (!this.product || !this.newReview.title || !this.newReview.comment) return;
    this.api.createReview({ productId: this.product.id, ...this.newReview }).subscribe(() => {
      this.notify.success('Review submitted!');
      this.newReview = { rating: 5, title: '', comment: '' };
      this.loadReviews(this.product!.id);
    });
  }
}
