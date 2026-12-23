import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../core/services/notification.service';
import { Category, ProductListItem } from '../../core/models/models';
import { ProductCardComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, RouterModule, ProductCardComponent],
  template: `
    <section class="hero">
      <div class="container py-5">
        <div class="row align-items-center g-4">
          <div class="col-lg-7">
            <span class="eyebrow">ENTERPRISE STOREFRONT · UP TO 40% OFF</span>
            <h1>Everything you love, delivered with speed & precision.</h1>
            <p class="lead">Discover curated electronics, modern fashion, smart home gear, and more — backed by verified reviews, instant invoicing, and real-time order tracking.</p>
            <div class="d-flex flex-wrap gap-3 mt-4">
              <a routerLink="/catalog" class="ss-btn ss-btn-primary">Shop All Products →</a>
              <a routerLink="/catalog" [queryParams]="{ featured: true }" class="ss-btn ss-btn-outline hero-outline">Featured Picks</a>
            </div>
          </div>
          <div class="col-lg-5">
            <div class="trust-grid">
              <div class="trust-card"><div class="num">50+</div><div class="lbl">Curated Products</div></div>
              <div class="trust-card"><div class="num">24h</div><div class="lbl">Fast Dispatch</div></div>
              <div class="trust-card"><div class="num">10-Day</div><div class="lbl">Easy Returns</div></div>
              <div class="trust-card"><div class="num">100%</div><div class="lbl">Secure Checkout</div></div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <div class="container mt-5">
      <div class="d-flex justify-content-between align-items-center mb-3">
        <h2 class="ss-section-title">Shop by Category</h2>
        <a routerLink="/catalog" class="view-all">View all →</a>
      </div>
      <div class="row g-3">
        @for (cat of categories.slice(0, 8); track cat.id) {
          <div class="col-6 col-md-3">
            <a routerLink="/catalog" [queryParams]="{ categorySlug: cat.slug }" class="cat-card ss-card">
              <div class="fw-bold">{{ cat.name }}</div>
              <div class="small text-muted">{{ cat.productCount }} products</div>
            </a>
          </div>
        }
      </div>

      <div class="d-flex justify-content-between align-items-center mt-5 mb-3">
        <h2 class="ss-section-title">Featured Products</h2>
        <a routerLink="/catalog" class="view-all">Explore catalog →</a>
      </div>
      <div class="row g-3">
        @for (product of featured; track product.id) {
          <div class="col-6 col-md-4 col-lg-3">
            <app-product-card [product]="product" (addToCart)="onAddToCart($event)" (addToWishlist)="onAddToWishlist($event)" />
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .hero { background: linear-gradient(120deg, #0f172a 0%, #1e1b4b 60%, #312e81 100%); color: #fff; }
    .eyebrow { display: inline-block; font-size: 0.72rem; font-weight: 700; letter-spacing: 0.08em; padding: 5px 12px; border-radius: 999px; background: rgba(255,255,255,.12); color: #c7d2fe; margin-bottom: 16px; }
    h1 { font-size: clamp(2rem, 4vw, 3rem); font-weight: 800; letter-spacing: -0.03em; line-height: 1.1; margin: 0 0 14px; }
    .lead { color: #cbd5e1; font-size: 1.05rem; max-width: 560px; margin: 0; }
    .hero-outline { background: rgba(255,255,255,.08); border-color: rgba(255,255,255,.25); color: #fff; }
    .trust-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
    .trust-card { background: rgba(255,255,255,.07); border: 1px solid rgba(255,255,255,.12); border-radius: 14px; padding: 20px; }
    .num { font-size: 1.65rem; font-weight: 800; }
    .lbl { font-size: 0.85rem; color: #cbd5e1; }
    .cat-card { display: block; padding: 18px; transition: all 0.15s ease; }
    .cat-card:hover { border-color: var(--ss-primary); transform: translateY(-2px); }
    .view-all { color: var(--ss-primary); font-weight: 600; font-size: 0.9rem; }
  `]
})
export class HomeComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);

  categories: Category[] = [];
  featured: ProductListItem[] = [];

  ngOnInit(): void {
    this.api.getCategories().subscribe(res => this.categories = res.data.filter(c => !c.parentCategoryId));
    this.api.getProducts({ isFeatured: true, pageSize: 8 }).subscribe(res => this.featured = res.data.items);
  }

  onAddToCart(p: ProductListItem): void {
    if (!this.auth.isAuthenticated()) { this.router.navigate(['/auth/login']); return; }
    this.api.addToCart(p.id).subscribe(() => this.notify.success(`${p.name} added to cart.`));
  }

  onAddToWishlist(p: ProductListItem): void {
    if (!this.auth.isAuthenticated()) { this.router.navigate(['/auth/login']); return; }
    this.api.addToWishlist(p.id).subscribe(() => this.notify.success(`${p.name} saved to wishlist.`));
  }
}

