import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Warehouse } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-ops-warehouses',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-4">
      <h1 class="ss-section-title">Warehouse Management</h1>
      <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="openCreate()">{{ showForm ? 'Close' : '+ Add Warehouse' }}</button>
    </div>

    @if (showForm) {
      <div class="ss-card p-4 mb-4">
        <h3 class="fs-6 fw-bold mb-3">{{ editingId ? 'Edit Warehouse' : 'Create Warehouse' }}</h3>
        <div class="row g-2">
          <div class="col-md-2"><label class="ss-label">Code</label><input class="ss-input" [(ngModel)]="form.code" placeholder="WH-PNQ-01" /></div>
          <div class="col-md-4"><label class="ss-label">Name</label><input class="ss-input" [(ngModel)]="form.name" placeholder="Pune West Hub" /></div>
          <div class="col-md-6"><label class="ss-label">Address</label><input class="ss-input" [(ngModel)]="form.addressLine1" placeholder="Street & Industrial Area" /></div>
          <div class="col-md-3"><label class="ss-label">City</label><input class="ss-input" [(ngModel)]="form.city" /></div>
          <div class="col-md-3"><label class="ss-label">State</label><input class="ss-input" [(ngModel)]="form.state" /></div>
          <div class="col-md-2"><label class="ss-label">Postal Code</label><input class="ss-input" [(ngModel)]="form.postalCode" /></div>
          <div class="col-md-4"><label class="ss-label">Contact Email</label><input class="ss-input" [(ngModel)]="form.contactEmail" /></div>
          <div class="col-md-12 d-flex align-items-center gap-3 mt-2">
            <label class="small d-flex align-items-center gap-2"><input type="checkbox" [(ngModel)]="form.isActive" /> Active</label>
            <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="save()">{{ editingId ? 'Update Warehouse' : 'Save Warehouse' }}</button>
            <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="showForm = false; editingId = null">Cancel</button>
          </div>
        </div>
      </div>
    }

    <div class="row g-3">
      @for (w of warehouses; track w.id) {
        <div class="col-md-6 col-xl-4">
          <div class="ss-card p-4 h-100 d-flex flex-column">
            <div class="d-flex justify-content-between align-items-start mb-2">
              <div><code>{{ w.code }}</code><h3 class="fs-6 fw-bold mt-1 mb-0">{{ w.name }}</h3></div>
              <app-status-badge [label]="w.isActive ? 'Active' : 'Inactive'" [variant]="w.isActive ? 'success' : 'neutral'" />
            </div>
            <div class="small text-muted mb-3">{{ w.addressLine1 }}, {{ w.city }}, {{ w.state }} {{ w.postalCode }}</div>
            <div class="d-flex justify-content-between align-items-center small fw-semibold mt-auto pt-2 border-top">
              <span>SKUs: {{ w.totalSkus }} · <span [class.text-danger]="w.lowStockCount > 0">Low: {{ w.lowStockCount }}</span></span>
              <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="openEdit(w)">Edit</button>
            </div>
          </div>
        </div>
      }
    </div>
  `
})
export class OpsWarehousesComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  warehouses: Warehouse[] = [];
  showForm = false;
  editingId: string | null = null;
  form = { code: '', name: '', addressLine1: '', city: '', state: '', postalCode: '', country: 'India', contactEmail: '', contactPhone: '', isActive: true };

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getWarehouses().subscribe(res => this.warehouses = res.data); }

  openCreate(): void {
    this.editingId = null;
    this.form = { code: '', name: '', addressLine1: '', city: '', state: '', postalCode: '', country: 'India', contactEmail: '', contactPhone: '', isActive: true };
    this.showForm = !this.showForm;
  }

  openEdit(w: Warehouse): void {
    this.editingId = w.id;
    this.form = {
      code: w.code, name: w.name, addressLine1: w.addressLine1, city: w.city,
      state: w.state, postalCode: w.postalCode, country: w.country,
      contactEmail: w.contactEmail || '', contactPhone: w.contactPhone || '', isActive: w.isActive
    };
    this.showForm = true;
  }

  save(): void {
    const req$ = this.editingId ? this.api.updateWarehouse(this.editingId, this.form) : this.api.createWarehouse(this.form);
    req$.subscribe(() => {
      this.notify.success(this.editingId ? 'Warehouse updated.' : 'Warehouse created.');
      this.showForm = false;
      this.editingId = null;
      this.load();
    });
  }
}
