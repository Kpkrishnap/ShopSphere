import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { Chart, registerables } from 'chart.js';
import { ApiService } from '../../core/services/api.service';
import { AdminDashboard } from '../../core/models/models';

Chart.register(...registerables);

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-4">
      <h1 class="ss-section-title">Admin Dashboard & Revenue Analytics</h1>
      <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="exportOrdersCsv()">↓ Export Orders CSV</button>
    </div>
    @if (data) {
      @if (data.lowStockItems > 0) {
        <div class="alert-banner mb-4 d-flex flex-wrap justify-content-between align-items-center gap-2">
          <div>⚠️ <strong>{{ data.lowStockItems }} inventory SKUs are running low on stock</strong> and need replenishment.</div>
          <a routerLink="/manager/inventory" class="ss-btn ss-btn-danger ss-btn-sm">View & Restock →</a>
        </div>
      }
      <div class="row g-3 mb-4">
        <div class="col-6 col-xl-3"><div class="ss-card p-3"><div class="ss-kpi-label">Total Revenue</div><div class="ss-kpi-value">₹{{ data.totalRevenue | number:'1.0-0' }}</div></div></div>
        <div class="col-6 col-xl-3"><div class="ss-card p-3"><div class="ss-kpi-label">This Month</div><div class="ss-kpi-value">₹{{ data.revenueThisMonth | number:'1.0-0' }}</div></div></div>
        <div class="col-6 col-xl-3"><div class="ss-card p-3"><div class="ss-kpi-label">Total Orders ({{ data.pendingOrders }} pending)</div><div class="ss-kpi-value">{{ data.totalOrders }}</div></div></div>
        <div class="col-6 col-xl-3"><div class="ss-card p-3"><div class="ss-kpi-label">Customers / Products</div><div class="ss-kpi-value">{{ data.totalCustomers }} / {{ data.totalProducts }}</div></div></div>
      </div>

      <div class="row g-4">
        <div class="col-lg-8">
          <div class="ss-card p-4">
            <h3 class="fs-6 fw-bold mb-3">6-Month Revenue Trend</h3>
            <canvas #revChart height="110"></canvas>
          </div>
        </div>
        <div class="col-lg-4">
          <div class="ss-card p-4 h-100">
            <h3 class="fs-6 fw-bold mb-3">Top Selling Products</h3>
            @for (p of data.topProducts; track p.productId) {
              <div class="d-flex justify-content-between align-items-center py-2 border-bottom small">
                <div>
                  <div class="fw-semibold">{{ p.name }}</div>
                  <div class="text-muted">{{ p.unitsSold }} units sold</div>
                </div>
                <strong>₹{{ p.revenue | number:'1.0-0' }}</strong>
              </div>
            } @empty {
              <div class="small text-muted">No completed sales yet.</div>
            }
          </div>
        </div>
      </div>

      <div class="ss-card p-4 mt-4">
        <div class="d-flex flex-wrap justify-content-between align-items-end gap-3 mb-3">
          <h3 class="fs-6 fw-bold m-0">Sales Report (Date Range)</h3>
          <div class="d-flex flex-wrap gap-2 align-items-end">
            <div><label class="ss-label">From</label><input class="ss-input" type="date" [(ngModel)]="fromDate" style="padding:6px 10px;" /></div>
            <div><label class="ss-label">To</label><input class="ss-input" type="date" [(ngModel)]="toDate" style="padding:6px 10px;" /></div>
            <button class="ss-btn ss-btn-primary ss-btn-sm" (click)="loadSalesReport()">Run Report</button>
          </div>
        </div>
        @if (salesReport) {
          <div class="row g-3 text-center">
            <div class="col-6 col-md-3"><div class="p-3 bg-light rounded"><div class="ss-kpi-label">Orders</div><div class="fw-bold fs-5">{{ salesReport.orderCount }}</div></div></div>
            <div class="col-6 col-md-3"><div class="p-3 bg-light rounded"><div class="ss-kpi-label">Gross Revenue</div><div class="fw-bold fs-5">₹{{ salesReport.grossRevenue | number:'1.2-2' }}</div></div></div>
            <div class="col-6 col-md-3"><div class="p-3 bg-light rounded"><div class="ss-kpi-label">Tax Collected</div><div class="fw-bold fs-5">₹{{ salesReport.totalTax | number:'1.2-2' }}</div></div></div>
            <div class="col-6 col-md-3"><div class="p-3 bg-light rounded"><div class="ss-kpi-label">Avg Order Value</div><div class="fw-bold fs-5">₹{{ salesReport.averageOrderValue | number:'1.2-2' }}</div></div></div>
          </div>
        }
      </div>
    }
  `,
  styles: [`.alert-banner { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; padding: 14px 18px; border-radius: 12px; font-size: 0.9rem; }`]
})
export class AdminDashboardComponent implements OnInit {
  private readonly api = inject(ApiService);
  @ViewChild('revChart') revChart?: ElementRef<HTMLCanvasElement>;
  data?: AdminDashboard;
  salesReport?: { orderCount: number; grossRevenue: number; totalDiscounts: number; totalTax: number; averageOrderValue: number };
  fromDate = new Date(Date.now() - 30 * 86400000).toISOString().slice(0, 10);
  toDate = new Date().toISOString().slice(0, 10);
  private chart?: Chart;

  ngOnInit(): void {
    this.api.getAdminDashboard().subscribe(res => {
      this.data = res.data;
      setTimeout(() => this.renderChart(), 0);
    });
    this.loadSalesReport();
  }

  loadSalesReport(): void {
    this.api.getSalesReport(`${this.fromDate}T00:00:00Z`, `${this.toDate}T23:59:59Z`)
      .subscribe(res => this.salesReport = res.data);
  }

  exportOrdersCsv(): void {
    this.api.exportOrdersCsv().subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'shopsphere-orders.csv';
      a.click();
      URL.revokeObjectURL(url);
    });
  }

  private renderChart(): void {
    if (!this.revChart || !this.data) return;
    this.chart?.destroy();
    this.chart = new Chart(this.revChart.nativeElement, {
      type: 'bar',
      data: {
        labels: this.data.revenueSeries.map(x => x.period),
        datasets: [{
          label: 'Revenue (INR)',
          data: this.data.revenueSeries.map(x => x.revenue),
          backgroundColor: 'rgba(79, 70, 229, 0.8)',
          borderRadius: 6
        }]
      },
      options: { responsive: true, plugins: { legend: { display: false } } }
    });
  }
}

