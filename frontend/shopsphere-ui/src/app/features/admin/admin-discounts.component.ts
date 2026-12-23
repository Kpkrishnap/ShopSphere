import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-discounts',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <h1 class="ss-section-title mb-4">Discount Campaigns</h1>
    <div class="ss-card p-4 mb-4">
      <div class="row g-2 align-items-end">
        <div class="col-md-3"><label class="ss-label">Campaign Name</label><input class="ss-input" [(ngModel)]="form.name" placeholder="Weekend Tech Sale" /></div>
        <div class="col-md-3"><label class="ss-label">Description</label><input class="ss-input" [(ngModel)]="form.description" placeholder="15% off electronics" /></div>
        <div class="col-md-2"><label class="ss-label">Type</label><select class="ss-select" [(ngModel)]="form.discountType"><option [ngValue]="1">Percentage</option><option [ngValue]="2">Fixed (₹)</option></select></div>
        <div class="col-md-2"><label class="ss-label">Value</label><input class="ss-input" type="number" [(ngModel)]="form.discountValue" /></div>
        <div class="col-md-2"><button class="ss-btn ss-btn-primary w-100" (click)="create()">Add Discount</button></div>
      </div>
    </div>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Name</th><th>Description</th><th>Value</th><th>Valid Window</th><th>Status</th><th>Action</th></tr></thead>
        <tbody>
          @for (d of discounts; track d.id) {
            <tr>
              <td class="fw-semibold">{{ d.name }}</td>
              <td class="small text-muted">{{ d.description || '—' }}</td>
              <td>{{ d.discountType === 1 ? d.discountValue + '%' : '₹' + d.discountValue }}</td>
              <td class="small">{{ d.startDate | date:'mediumDate' }} → {{ d.endDate | date:'mediumDate' }}</td>
              <td><app-status-badge [label]="d.isActive ? 'Active' : 'Paused'" [variant]="d.isActive ? 'success' : 'neutral'" /></td>
              <td><button class="ss-btn ss-btn-outline ss-btn-sm" (click)="toggle(d)">{{ d.isActive ? 'Pause' : 'Activate' }}</button></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AdminDiscountsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  discounts: any[] = [];
  form = { name: '', description: '', discountType: 1, discountValue: 10, startDate: new Date().toISOString(), endDate: new Date(Date.now() + 30 * 86400000).toISOString(), isActive: true };

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getDiscounts().subscribe(res => this.discounts = res.data); }
  create(): void {
    if (!this.form.name) return;
    this.api.createDiscount(this.form).subscribe(() => {
      this.notify.success('Discount campaign created.');
      this.form.name = ''; this.form.description = '';
      this.load();
    });
  }
  toggle(d: any): void {
    this.api.updateDiscount(d.id, { ...d, isActive: !d.isActive }).subscribe(() => {
      this.notify.info(d.isActive ? 'Discount paused.' : 'Discount activated.');
      this.load();
    });
  }
}

