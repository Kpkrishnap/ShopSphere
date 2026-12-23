import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { ApiService } from '../core/services/api.service';
import { SignalRService } from '../core/services/signalr.service';

@Component({
  selector: 'app-portal-layout',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <div class="portal-shell">
      <aside class="sidebar">
        <a routerLink="/" class="brand">
          <span class="logo-dot">S</span>
          <span>ShopSphere</span>
        </a>
        <div class="portal-tag">{{ isAdminPortal ? 'ADMIN PORTAL' : 'MANAGER PORTAL' }}</div>

        <nav class="menu">
          @for (item of navItems; track item.route) {
            <a [routerLink]="item.route" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: item.exact }" class="menu-item">
              <span>{{ item.icon }}</span>
              <span>{{ item.label }}</span>
              @if (item.badge && item.badge > 0) {
                <span class="nav-badge">{{ item.badge }}</span>
              }
            </a>
          }
        </nav>

        <div class="sidebar-footer">
          <a routerLink="/" class="menu-item">← Back to Store</a>
          <button class="menu-item w-100 text-start border-0 bg-transparent" (click)="auth.logout()">↪ Sign out</button>
        </div>
      </aside>

      <div class="content-area">
        <header class="portal-topbar">
          <div class="fw-bold">{{ isAdminPortal ? 'Enterprise Administration' : 'Store & Warehouse Manager' }}</div>
          <div class="d-flex align-items-center gap-3">
            <div class="bell-wrap">
              <button class="bell-btn" title="Low Stock Alerts" (click)="alertsOpen = !alertsOpen">
                🔔
                @if (lowStockAlerts.length > 0) {
                  <span class="bell-count">{{ lowStockAlerts.length }}</span>
                }
              </button>
              @if (alertsOpen) {
                <div class="alert-dropdown ss-card">
                  <div class="d-flex justify-content-between align-items-center p-3 border-bottom">
                    <strong class="small">Low Stock Alerts ({{ lowStockAlerts.length }})</strong>
                    <a routerLink="/manager/inventory" class="small fw-semibold" style="color:var(--ss-primary);" (click)="alertsOpen = false">Restock All →</a>
                  </div>
                  <div class="alert-list">
                    @for (a of lowStockAlerts.slice(0, 8); track a.inventoryId) {
                      <div class="alert-item">
                        <div class="d-flex justify-content-between align-items-center">
                          <strong class="small">{{ a.sku }}</strong>
                          <span class="sev" [class.crit]="a.severity === 'Critical'" [class.high]="a.severity === 'High'">{{ a.severity }}</span>
                        </div>
                        <div class="small text-muted">{{ a.productName }}</div>
                        <div class="tiny">{{ a.warehouseName }} · <strong>{{ a.quantityAvailable }}</strong> left (reorder ≤ {{ a.reorderLevel }})</div>
                      </div>
                    } @empty {
                      <div class="p-3 small text-muted text-center">All stock levels are healthy.</div>
                    }
                  </div>
                </div>
              }
            </div>

            <div class="user-chip">
              <span>{{ auth.currentUser()?.firstName }} {{ auth.currentUser()?.lastName }}</span>
              <span class="role">{{ auth.currentUser()?.roles?.[0] }}</span>
            </div>
          </div>
        </header>
        <div class="p-4">
          <router-outlet />
        </div>
      </div>
    </div>
  `,
  styles: [`
    .portal-shell { display: grid; grid-template-columns: 248px 1fr; min-height: 100vh; }
    .sidebar { background: #0f172a; color: #e2e8f0; display: flex; flex-direction: column; padding: 20px 14px; position: sticky; top: 0; height: 100vh; }
    .brand { display: flex; align-items: center; gap: 10px; font-size: 1.15rem; font-weight: 800; color: #fff; padding: 0 8px; }
    .logo-dot { width: 30px; height: 30px; border-radius: 8px; background: var(--ss-primary); display: inline-flex; align-items: center; justify-content: center; }
    .portal-tag { font-size: 0.68rem; font-weight: 700; letter-spacing: 0.08em; color: #94a3b8; margin: 14px 8px 10px; }
    .menu { display: flex; flex-direction: column; gap: 4px; flex: 1; }
    .menu-item { display: flex; align-items: center; gap: 10px; padding: 9px 12px; border-radius: 8px; font-size: 0.875rem; font-weight: 500; color: #cbd5e1; cursor: pointer; }
    .menu-item:hover { background: rgba(255,255,255,.07); color: #fff; }
    .menu-item.active { background: var(--ss-primary); color: #fff; font-weight: 600; }
    .nav-badge { margin-left: auto; background: #dc2626; color: #fff; font-size: 0.68rem; font-weight: 700; padding: 1px 7px; border-radius: 999px; }
    .sidebar-footer { border-top: 1px solid rgba(255,255,255,.1); padding-top: 12px; display: flex; flex-direction: column; gap: 4px; }
    .content-area { background: var(--ss-bg); min-width: 0; }
    .portal-topbar { background: #fff; border-bottom: 1px solid var(--ss-border); padding: 12px 24px; display: flex; justify-content: space-between; align-items: center; position: sticky; top: 0; z-index: 40; }
    .user-chip { display: flex; align-items: center; gap: 8px; font-size: 0.875rem; font-weight: 600; }
    .role { background: var(--ss-primary-soft); color: var(--ss-primary); padding: 2px 8px; border-radius: 999px; font-size: 0.72rem; }
    .bell-wrap { position: relative; }
    .bell-btn { position: relative; border: 1px solid var(--ss-border); background: #fff; width: 38px; height: 38px; border-radius: 10px; cursor: pointer; font-size: 1.05rem; display: inline-flex; align-items: center; justify-content: center; }
    .bell-btn:hover { background: var(--ss-bg); }
    .bell-count { position: absolute; top: -5px; right: -5px; min-width: 19px; height: 19px; padding: 0 5px; border-radius: 999px; background: #dc2626; color: #fff; font-size: 0.66rem; font-weight: 700; display: inline-flex; align-items: center; justify-content: center; }
    .alert-dropdown { position: absolute; right: 0; top: 46px; width: 340px; max-width: 90vw; z-index: 100; box-shadow: var(--ss-shadow-md); overflow: hidden; }
    .alert-list { max-height: 320px; overflow-y: auto; }
    .alert-item { padding: 10px 14px; border-bottom: 1px solid var(--ss-border); }
    .alert-item:last-child { border-bottom: none; }
    .tiny { font-size: 0.72rem; color: #64748b; margin-top: 2px; }
    .sev { font-size: 0.65rem; font-weight: 700; padding: 1px 6px; border-radius: 999px; background: #fffbeb; color: #b45309; }
    .sev.high { background: #ffedd5; color: #c2410c; }
    .sev.crit { background: #fef2f2; color: #b91c1c; }
    @media (max-width: 860px) { .portal-shell { grid-template-columns: 1fr; } .sidebar { position: relative; height: auto; } }
  `]
})
export class PortalLayoutComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  private readonly signalR = inject(SignalRService);
  private readonly route = inject(ActivatedRoute);

  lowStockAlerts: any[] = [];
  alertsOpen = false;

  ngOnInit(): void {
    if (this.auth.hasAnyRole(['SuperAdmin', 'Admin', 'InventoryManager'])) {
      this.loadAlerts();
      this.signalR.connectInventoryAlerts(() => this.loadAlerts());
    }
  }

  ngOnDestroy(): void {
    this.signalR.disconnect();
  }

  loadAlerts(): void {
    this.api.getLowStockAlerts().subscribe({
      next: res => this.lowStockAlerts = res.data,
      error: () => {}
    });
  }

  get isAdminPortal(): boolean {
    return this.route.snapshot.data['portal'] === 'admin';
  }

  get navItems(): { icon: string; label: string; route: string; exact: boolean; badge?: number }[] {
    if (this.isAdminPortal) {
      return [
        { icon: '📊', label: 'Dashboard', route: '/admin', exact: true },
        { icon: '🛍️', label: 'Products', route: '/admin/products', exact: false },
        { icon: '🏷️', label: 'Categories & Brands', route: '/admin/catalog-meta', exact: false },
        { icon: '📦', label: 'Orders', route: '/admin/orders', exact: false },
        { icon: '💳', label: 'Payments', route: '/admin/payments', exact: false },
        { icon: '🎟️', label: 'Coupons', route: '/admin/coupons', exact: false },
        { icon: '💸', label: 'Discounts', route: '/admin/discounts', exact: false },
        { icon: '⭐', label: 'Reviews', route: '/admin/reviews', exact: false },
        { icon: '👥', label: 'Users & Roles', route: '/admin/users', exact: false },
        { icon: '🛡️', label: 'Audit Logs', route: '/admin/audit-logs', exact: false }
      ];
    }
    return [
      { icon: '🏭', label: 'Dashboard', route: '/manager', exact: true },
      { icon: '📋', label: 'Order Processing', route: '/manager/orders', exact: false },
      { icon: '📍', label: 'Warehouses', route: '/manager/warehouses', exact: false },
      { icon: '📊', label: 'Stock & Inventory', route: '/manager/inventory', exact: false, badge: this.lowStockAlerts.length },
      { icon: '🚚', label: 'Shipments', route: '/manager/shipments', exact: false },
      { icon: '↩️', label: 'Returns', route: '/manager/returns', exact: false }
    ];
  }
}
