import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Brand, Category } from '../../core/models/models';

@Component({
  selector: 'app-admin-catalog-meta',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h1 class="ss-section-title mb-4">Categories & Brands</h1>
    <div class="row g-4">
      <div class="col-lg-6">
        <div class="ss-card p-4">
          <h3 class="fs-6 fw-bold mb-3">Categories</h3>
          <div class="d-flex gap-2 mb-3">
            <input class="ss-input" [(ngModel)]="newCategoryName" placeholder="New category name" />
            <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="addCategory()">Add</button>
          </div>
          <div class="ss-table-wrap">
            <table class="ss-table">
              <thead><tr><th>Name</th><th>Products</th><th></th></tr></thead>
              <tbody>
                @for (c of categories; track c.id) {
                  <tr><td>{{ c.name }}</td><td>{{ c.productCount }}</td><td><button class="ss-btn ss-btn-outline ss-btn-sm" (click)="deleteCategory(c.id)">Delete</button></td></tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </div>
      <div class="col-lg-6">
        <div class="ss-card p-4">
          <h3 class="fs-6 fw-bold mb-3">Brands</h3>
          <div class="d-flex gap-2 mb-3">
            <input class="ss-input" [(ngModel)]="newBrandName" placeholder="New brand name" />
            <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="addBrand()">Add</button>
          </div>
          <div class="ss-table-wrap">
            <table class="ss-table">
              <thead><tr><th>Name</th><th>Products</th><th></th></tr></thead>
              <tbody>
                @for (b of brands; track b.id) {
                  <tr><td>{{ b.name }}</td><td>{{ b.productCount }}</td><td><button class="ss-btn ss-btn-outline ss-btn-sm" (click)="deleteBrand(b.id)">Delete</button></td></tr>
                }
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>
  `
})
export class AdminCatalogMetaComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  categories: Category[] = [];
  brands: Brand[] = [];
  newCategoryName = '';
  newBrandName = '';

  ngOnInit(): void { this.load(); }
  load(): void {
    this.api.getCategories().subscribe(res => this.categories = res.data);
    this.api.getBrands().subscribe(res => this.brands = res.data);
  }
  addCategory(): void {
    if (!this.newCategoryName) return;
    this.api.createCategory({ name: this.newCategoryName, displayOrder: 1, isActive: true }).subscribe(() => {
      this.newCategoryName = ''; this.notify.success('Category added.'); this.load();
    });
  }
  deleteCategory(id: string): void { this.api.deleteCategory(id).subscribe(() => this.load()); }
  addBrand(): void {
    if (!this.newBrandName) return;
    this.api.createBrand({ name: this.newBrandName, isActive: true }).subscribe(() => {
      this.newBrandName = ''; this.notify.success('Brand added.'); this.load();
    });
  }
  deleteBrand(id: string): void { this.api.deleteBrand(id).subscribe(() => this.load()); }
}

