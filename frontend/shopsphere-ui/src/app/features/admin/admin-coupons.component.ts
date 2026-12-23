import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { Coupon } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/shared-ui.components';

@Component({
  selector: 'app-admin-coupons',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <h1 class="ss-section-title mb-4">Coupon Management</h1>
    <div class="ss-card p-4 mb-4">
      <div class="row g-2 align-items-end">
        <div class="col-md-2"><label class="ss-label">Code</label><input class="ss-input" [(ngModel)]="form.code" placeholder="FLASH20" /></div>
        <div class="col-md-3"><label class="ss-label">Description</label><input class="ss-input" [(ngModel)]="form.description" placeholder="20% off weekend sale" /></div>
        <div class="col-md-2"><label class="ss-label">Type</label><select class="ss-select" [(ngModel)]="form.discountType"><option [ngValue]="1">Percentage</option><option [ngValue]="2">Fixed (₹)</option></select></div>
        <div class="col-md-1"><label class="ss-label">Value</label><input class="ss-input" type="number" [(ngModel)]="form.discountValue" /></div>
        <div class="col-md-2"><label class="ss-label">Min Order ₹</label><input class="ss-input" type="number" [(ngModel)]="form.minimumOrderAmount" /></div>
        <div class="col-md-2"><button class="ss-btn ss-btn-primary w-100" (click)="create()">Add Coupon</button></div>
      </div>
    </div>
    <div class="ss-table-wrap">
      <table class="ss-table">
        <thead><tr><th>Code</th><th>Description</th><th>Value</th><th>Min Order</th><th>Used</th><th>Valid Until</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (c of coupons; track c.id) {
            <tr>
              <td><strong>{{ c.code }}</strong></td>
              <td>{{ c.description }}</td>
              <td>{{ c.discountType === 1 ? c.discountValue + '%' : '₹' + c.discountValue }}</td>
              <td>₹{{ c.minimumOrderAmount | number:'1.0-0' }}</td>
              <td>{{ c.usedCount }} / {{ c.maxUsageTotal || '∞' }}</td>
              <td>{{ c.validTo | date:'mediumDate' }}</td>
              <td><app-status-badge [label]="c.isActive ? 'Active' : 'Inactive'" [variant]="c.isActive ? 'success' : 'neutral'" /></td>
              <td><button class="ss-btn ss-btn-outline ss-btn-sm" (click)="remove(c.id)">Delete</button></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class AdminCouponsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly notify = inject(NotificationService);
  coupons: Coupon[] = [];
  form = { code: '', description: '', discountType: 1, discountValue: 10, minimumOrderAmount: 999, maxUsagePerUser: 1, validFrom: new Date().toISOString(), validTo: new Date(Date.now() + 30 * 86400000).toISOString(), isActive: true };

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getCoupons().subscribe(res => this.coupons = res.data); }
  create(): void {
    this.api.createCoupon(this.form).subscribe(() => {
      this.notify.success('Coupon created.');
      this.form.code = ''; this.form.description = '';
      this.load();
    });
  }
  remove(id: string): void { this.api.deleteCoupon(id).subscribe(() => this.load()); }
}

