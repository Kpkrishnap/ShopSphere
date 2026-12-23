import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Brand, Category, ProductListItem } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-products',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
      <div>
        <h1 class="ss-section-title">Product Management</h1>
        <div class="small text-muted">{{ products.length }} products · <strong>{{ featuredCount }} Featured Picks</strong></div>
      </div>
      <div class="d-flex flex-wrap gap-2 align-items-center">
        <label class="small fw-semibold d-flex align-items-center gap-2 me-2">
          <input type="checkbox" [(ngModel)]="featuredOnly" /> ★ Featured only
        </label>
        <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="exportCsv()">↓ Export CSV</button>
        <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="toggleCreate()">{{ showForm ? 'Close Form' : '+ Add Product' }}</button>
      </div>
    </div>

    @if (showForm) {
      <div class="ss-card p-4 mb-4">
        <h3 class="fs-6 fw-bold mb-3">{{ editingId ? 'Edit Product' : 'Create Product' }}</h3>
        <div class="row g-3">
          <div class="col-md-4"><label class="ss-label">Name</label><input class="ss-input" [(ngModel)]="form.name" /></div>
          <div class="col-md-3"><label class="ss-label">SKU</label><input class="ss-input" [(ngModel)]="form.sku" /></div>
          <div class="col-md-2"><label class="ss-label">Price (₹)</label><input class="ss-input" type="number" [(ngModel)]="form.basePrice" /></div>
          <div class="col-md-3"><label class="ss-label">Tax %</label><input class="ss-input" type="number" [(ngModel)]="form.taxRatePercent" /></div>
          <div class="col-md-4">
            <label class="ss-label">Category</label>
            <select class="ss-select" [(ngModel)]="form.categoryId">
              @for (c of categories; track c.id) { <option [value]="c.id">{{ c.name }}</option> }
            </select>
          </div>
          <div class="col-md-4">
            <label class="ss-label">Brand</label>
            <select class="ss-select" [(ngModel)]="form.brandId">
              @for (b of brands; track b.id) { <option [value]="b.id">{{ b.name }}</option> }
            </select>
          </div>
          <div class="col-md-4"><label class="ss-label">Image URL</label><input class="ss-input" [(ngModel)]="imageUrl" placeholder="/images/products/smartphone.jpg" /></div>
          <div class="col-12"><label class="ss-label">Description</label><textarea class="ss-textarea" rows="2" [(ngModel)]="form.description"></textarea></div>
          <div class="col-12 d-flex gap-4">
            <label class="small fw-semibold d-flex align-items-center gap-2"><input type="checkbox" [(ngModel)]="form.isFeatured" /> ★ Show in Featured Picks</label>
            <label class="small d-flex align-items-center gap-2"><input type="checkbox" [(ngModel)]="form.isActive" /> Active on Storefront</label>
          </div>
        </div>
        <div class="d-flex gap-2 mt-3">
          <button class="ss-btn ss-btn-primary" (click)="save()">{{ editingId ? 'Update Product' : 'Save Product' }}</button>
          <button class="ss-btn ss-btn-outline" (click)="showForm = false; editingId = null">Cancel</button>
        </div>
      </div>
    }

    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>SKU</th><th>Product</th><th>Category</th><th>Price</th><th>Stock</th><th>Featured Pick</th><th>Status</th><th>Actions</th></tr></thead>
        <tbody>
          @for (p of visibleProducts; track p.id) {
            <tr>
              <td><code>{{ p.sku }}</code></td>
              <td class="fw-semibold">{{ p.name }}</td>
              <td>{{ p.categoryName }}</td>
              <td>₹{{ p.basePrice | number:'1.0-0' }}</td>
              <td>{{ p.totalAvailableStock }}</td>
              <td>
                <button class="star-btn" [class.active]="p.isFeatured" (click)="toggleFeatured(p)">
                  {{ p.isFeatured ? '★ Featured' : '☆ Feature' }}
                </button>
              </td>
              <td><app-status-badge [label]="p.isActive ? 'Active' : 'Inactive'" [variant]="p.isActive ? 'success' : 'neutral'" /></td>
              <td class="d-flex gap-2">
                <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="startEdit(p)">Edit</button>
                <button class="ss-btn ss-btn-danger ss-btn-sm" (click)="remove(p.id)">Delete</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .star-btn { border: 1px solid var(--ss-border); background: #fff; color: #64748b; padding: 4px 10px; border-radius: 999px; font-size: 0.76rem; font-weight: 700; cursor: pointer; white-space: nowrap; }
    .star-btn:hover { border-color: #f59e0b; color: #b45309; }
    .star-btn.active { background: #fffbeb; border-color: #f59e0b; color: #b45309; }
  `]
})
export class AdminProductsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);

  products: ProductListItem[] = [];
  categories: Category[] = [];
  brands: Brand[] = [];
  showForm = false;
  featuredOnly = false;
  editingId: string | null = null;
  imageUrl = '';
  form = { name: '', sku: '', description: '', basePrice: 999, taxRatePercent: 18, categoryId: '', brandId: '', isFeatured: false, isActive: true };

  get featuredCount(): number { return this.products.filter(p => p.isFeatured).length; }
  get visibleProducts(): ProductListItem[] {
    return this.featuredOnly ? this.products.filter(p => p.isFeatured) : this.products;
  }

  ngOnInit(): void {
    this.load();
    this.api.getCategories().subscribe(res => { this.categories = res.data; this.form.categoryId = res.data[0]?.id || ''; });
    this.api.getBrands().subscribe(res => { this.brands = res.data; this.form.brandId = res.data[0]?.id || ''; });
  }

  load(): void { this.api.getProducts({ pageSize: 100, includeInactive: true }).subscribe(res => this.products = res.data.items); }

  toggleCreate(): void {
    this.editingId = null;
    this.imageUrl = '';
    this.form = { name: '', sku: '', description: '', basePrice: 999, taxRatePercent: 18, categoryId: this.categories[0]?.id || '', brandId: this.brands[0]?.id || '', isFeatured: false, isActive: true };
    this.showForm = !this.showForm;
  }

  startEdit(item: ProductListItem): void {
    this.api.getProductById(item.id).subscribe(res => {
      const p = res.data;
      this.editingId = p.id;
      this.imageUrl = p.images[0]?.imageUrl || '';
      this.form = {
        name: p.name, sku: p.sku, description: p.description, basePrice: p.basePrice,
        taxRatePercent: p.taxRatePercent, categoryId: p.categoryId, brandId: p.brandId,
        isFeatured: p.isFeatured, isActive: p.isActive
      };
      this.showForm = true;
    });
  }

  toggleFeatured(item: ProductListItem): void {
    this.api.getProductById(item.id).subscribe(res => {
      const p = res.data;
      this.api.updateProduct(p.id, {
        name: p.name, sku: p.sku, shortDescription: p.shortDescription, description: p.description,
        basePrice: p.basePrice, compareAtPrice: p.compareAtPrice, taxRatePercent: p.taxRatePercent,
        weightKg: p.weightKg, isFeatured: !p.isFeatured, isActive: p.isActive,
        categoryId: p.categoryId, brandId: p.brandId, specificationsJson: p.specificationsJson
      }).subscribe(() => {
        item.isFeatured = !item.isFeatured;
        this.notify.success(item.isFeatured ? `${item.name} added to Featured Picks.` : `${item.name} removed from Featured Picks.`);
      });
    });
  }

  save(): void {
    const payload = {
      ...this.form,
      images: this.imageUrl ? [{ imageUrl: this.imageUrl, altText: this.form.name, displayOrder: 1, isPrimary: true }] : []
    };
    const req$ = this.editingId ? this.api.updateProduct(this.editingId, payload) : this.api.createProduct(payload);
    req$.subscribe(() => {
      this.notify.success(this.editingId ? 'Product updated!' : 'Product created!');
      this.showForm = false;
      this.editingId = null;
      this.load();
    });
  }

  remove(id: string): void {
    this.api.deleteProduct(id).subscribe(() => { this.notify.info('Product soft-deleted.'); this.load(); });
  }

  exportCsv(): void {
    this.api.exportProductsCsv().subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'shopsphere-products.csv';
      a.click();
      URL.revokeObjectURL(url);
    });
  }
}
