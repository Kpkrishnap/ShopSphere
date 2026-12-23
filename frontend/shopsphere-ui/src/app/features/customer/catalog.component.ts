import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/auth/auth.service';
import { NotificationService } from '../../core/services/notification.service';
import { Brand, Category, PagedResult, ProductListItem } from '../../core/models/models';
import { EmptyStateComponent, ProductCardComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-catalog',
  standalone: true,
  imports: [CommonModule, FormsModule, ProductCardComponent, EmptyStateComponent],
  template: `
    <div class="container py-4">
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-4">
        <div>
          <h1 class="ss-section-title">{{ featuredOnly ? 'Featured Picks' : 'Product Catalogue' }}</h1>
          <div class="text-muted small">{{ results?.totalCount ?? 0 }} {{ featuredOnly ? 'curated featured ' : '' }}products found</div>
        </div>
        <div class="d-flex gap-2 align-items-center">
          <select class="ss-select" style="width: 190px;" [(ngModel)]="sortOption" (change)="pageNumber = 1; load()">
            <option value="featured">Sort: Featured</option>
            <option value="price_asc">Price: Low to High</option>
            <option value="price_desc">Price: High to Low</option>
            <option value="rating_desc">Top Rated</option>
            <option value="newest">Newest Arrivals</option>
          </select>
        </div>
      </div>

      <div class="row g-4">
        <aside class="col-lg-3">
          <div class="ss-card p-3 d-flex flex-column gap-3">
            <div class="d-flex justify-content-between align-items-center">
              <h3 class="m-0 fs-6 fw-bold">Filters</h3>
              <button class="btn-link" (click)="clearFilters()">Reset</button>
            </div>
            <div>
              <label class="ss-label">Search</label>
              <input class="ss-input" [(ngModel)]="search" (keyup.enter)="pageNumber = 1; load()" placeholder="Keyword or SKU..." />
            </div>
            <div>
              <label class="ss-label">Category</label>
              <select class="ss-select" [(ngModel)]="categorySlug" (change)="pageNumber = 1; load()">
                <option value="">All Categories</option>
                @for (c of categories; track c.id) { <option [value]="c.slug">{{ c.name }}</option> }
              </select>
            </div>
            <div>
              <label class="ss-label">Brand</label>
              <select class="ss-select" [(ngModel)]="brandSlug" (change)="pageNumber = 1; load()">
                <option value="">All Brands</option>
                @for (b of brands; track b.id) { <option [value]="b.slug">{{ b.name }}</option> }
              </select>
            </div>
            <div class="row g-2">
              <div class="col-6">
                <label class="ss-label">Min ₹</label>
                <input class="ss-input" type="number" [(ngModel)]="minPrice" placeholder="0" />
              </div>
              <div class="col-6">
                <label class="ss-label">Max ₹</label>
                <input class="ss-input" type="number" [(ngModel)]="maxPrice" placeholder="150000" />
              </div>
            </div>
            <label class="d-flex align-items-center gap-2 small">
              <input type="checkbox" [(ngModel)]="featuredOnly" (change)="pageNumber = 1; load()" /> Featured picks only
            </label>
            <label class="d-flex align-items-center gap-2 small">
              <input type="checkbox" [(ngModel)]="inStockOnly" (change)="pageNumber = 1; load()" /> In stock only
            </label>
            <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="pageNumber = 1; load()">Apply Filters</button>
          </div>
        </aside>

        <section class="col-lg-9">
          @if (results && results.items.length > 0) {
            <div class="row g-3">
              @for (product of results.items; track product.id) {
                <div class="col-6 col-md-4">
                  <app-product-card [product]="product" (addToCart)="addToCart($event)" (addToWishlist)="addToWishlist($event)" />
                </div>
              }
            </div>

            <div class="d-flex justify-content-center align-items-center gap-3 mt-4">
              <button class="ss-btn ss-btn-outline ss-btn-sm" [disabled]="!results.hasPreviousPage" (click)="pageNumber = pageNumber - 1; load()">← Previous</button>
              <span class="small fw-semibold">Page {{ results.pageNumber }} of {{ results.totalPages }}</span>
              <button class="ss-btn ss-btn-outline ss-btn-sm" [disabled]="!results.hasNextPage" (click)="pageNumber = pageNumber + 1; load()">Next →</button>
            </div>
          } @else {
            <app-empty-state icon="🔍" title="No matching products" message="Try adjusting your search or filter criteria." />
          }
        </section>
      </div>
    </div>
  `,
  styles: [`.btn-link { background: none; border: none; color: var(--ss-primary); font-size: 0.8rem; font-weight: 600; cursor: pointer; padding: 0; }`]
})
export class CatalogComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly notify = inject(NotificationService);

  categories: Category[] = [];
  brands: Brand[] = [];
  results?: PagedResult<ProductListItem>;

  search = '';
  categorySlug = '';
  brandSlug = '';
  minPrice?: number;
  maxPrice?: number;
  inStockOnly = false;
  featuredOnly = false;
  sortOption = 'featured';
  pageNumber = 1;

  ngOnInit(): void {
    this.api.getCategories().subscribe(res => this.categories = res.data);
    this.api.getBrands().subscribe(res => this.brands = res.data);
    this.route.queryParamMap.subscribe(params => {
      this.search = params.get('search') || '';
      this.categorySlug = params.get('categorySlug') || '';
      this.brandSlug = params.get('brandSlug') || '';
      this.featuredOnly = params.get('featured') === 'true';
      this.pageNumber = 1;
      this.load();
    });
  }

  load(): void {
    const [sortBy, dir] = this.sortOption.split('_');
    this.api.getProducts({
      search: this.search || undefined,
      categorySlug: this.categorySlug || undefined,
      brandSlug: this.brandSlug || undefined,
      minPrice: this.minPrice,
      maxPrice: this.maxPrice,
      isFeatured: this.featuredOnly ? true : undefined,
      inStockOnly: this.inStockOnly || undefined,
      sortBy: sortBy === 'featured' ? undefined : sortBy,
      sortDescending: dir === 'desc',
      pageNumber: this.pageNumber,
      pageSize: 12
    }).subscribe(res => this.results = res.data);
  }

  clearFilters(): void {
    this.search = ''; this.categorySlug = ''; this.brandSlug = '';
    this.minPrice = undefined; this.maxPrice = undefined;
    this.inStockOnly = false; this.featuredOnly = false; this.sortOption = 'featured'; this.pageNumber = 1;
    this.load();
  }

  addToCart(p: ProductListItem): void {
    if (!this.auth.isAuthenticated()) { this.router.navigate(['/auth/login']); return; }
    this.api.addToCart(p.id).subscribe(() => this.notify.success(`${p.name} added to cart.`));
  }

  addToWishlist(p: ProductListItem): void {
    if (!this.auth.isAuthenticated()) { this.router.navigate(['/auth/login']); return; }
    this.api.addToWishlist(p.id).subscribe(() => this.notify.success(`${p.name} saved to wishlist.`));
  }
}

