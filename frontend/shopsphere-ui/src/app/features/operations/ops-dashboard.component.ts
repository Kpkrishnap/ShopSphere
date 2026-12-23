import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { OpsDashboard } from '../../core/models/models';

@Component({
  selector: 'app-ops-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <h1 class="ss-section-title mb-4">Manager Dashboard</h1>
    @if (data) {
      @if (data.lowStockCount > 0) {
        <div class="alert-banner mb-4 d-flex flex-wrap justify-content-between align-items-center gap-2">
          <div>⚠️ <strong>{{ data.lowStockCount }} SKUs are at or below reorder threshold.</strong> Replenish warehouse inventory to prevent stockouts.</div>
          <a routerLink="/manager/inventory" class="ss-btn ss-btn-danger ss-btn-sm">Restock Now →</a>
        </div>
      }
      <div class="row g-3 mb-4">
        <div class="col-6 col-xl-4"><div class="ss-card p-4"><div class="ss-kpi-label">Active Warehouses</div><div class="ss-kpi-value">{{ data.activeWarehouses }}</div></div></div>
        <div class="col-6 col-xl-4"><div class="ss-card p-4"><div class="ss-kpi-label">Tracked SKUs</div><div class="ss-kpi-value">{{ data.totalSkus }}</div></div></div>
        <div class="col-6 col-xl-4"><div class="ss-card p-4"><div class="ss-kpi-label">Low Stock Alerts</div><div class="ss-kpi-value text-danger">{{ data.lowStockCount }}</div></div></div>
        <div class="col-6 col-xl-4"><div class="ss-card p-4"><div class="ss-kpi-label">Orders Ready to Pack</div><div class="ss-kpi-value">{{ data.ordersToPack }}</div></div></div>
        <div class="col-6 col-xl-4"><div class="ss-card p-4"><div class="ss-kpi-label">Active Shipments</div><div class="ss-kpi-value">{{ data.activeShipments }}</div></div></div>
        <div class="col-6 col-xl-4"><div class="ss-card p-4"><div class="ss-kpi-label">Pending Returns</div><div class="ss-kpi-value">{{ data.pendingReturns }}</div></div></div>
      </div>

      <div class="d-flex flex-wrap gap-3">
        <a routerLink="/manager/inventory" class="ss-btn ss-btn-primary">Manage Stock & Low-Stock Alerts</a>
        <a routerLink="/manager/shipments" class="ss-btn ss-btn-outline">Dispatch Shipments</a>
        <a routerLink="/manager/returns" class="ss-btn ss-btn-outline">Process Returns</a>
      </div>
    }
  `,
  styles: [`.alert-banner { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; padding: 14px 18px; border-radius: 12px; font-size: 0.9rem; }`]
})
export class OpsDashboardComponent implements OnInit {
  private readonly api = inject(ApiService);
  data?: OpsDashboard;
  ngOnInit(): void { this.api.getOpsDashboard().subscribe(res => this.data = res.data); }
}

