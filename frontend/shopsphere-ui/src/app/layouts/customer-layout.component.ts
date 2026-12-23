import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { ApiService } from '../core/services/api.service';

@Component({
  selector: 'app-customer-layout',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  template: `
    <div class="shell">
      <header class="topbar">
        <div class="container d-flex align-items-center gap-3 py-2">
          <a routerLink="/" class="brand">
            <span class="logo-dot">S</span>
            <span>ShopSphere</span>
          </a>

          <form class="search-form flex-grow-1" (ngSubmit)="onSearch()">
            <input class="ss-input" [(ngModel)]="searchQuery" name="q" placeholder="Search smartphones, laptops, fashion, books..." />
            <button class="ss-btn ss-btn-primary ss-btn-sm" type="submit">Search</button>
          </form>

          <nav class="nav-actions d-flex align-items-center gap-2">
            <a routerLink="/catalog" class="nav-link d-none d-md-inline-flex">Catalog</a>
            @if (auth.isAdmin()) {
              <a routerLink="/admin" class="nav-link portal-pill">Admin</a>
            }
            @if (auth.isOperations()) {
              <a routerLink="/manager" class="nav-link portal-pill ops">Manager</a>
            }
            @if (auth.isAuthenticated()) {
              <a routerLink="/wishlist" class="icon-btn" title="Wishlist">
                ♡ @if (api.wishlistCount() > 0) { <span class="count">{{ api.wishlistCount() }}</span> }
              </a>
              <a routerLink="/cart" class="icon-btn" title="Cart">
                🛒 @if (api.cartCount() > 0) { <span class="count">{{ api.cartCount() }}</span> }
              </a>
              <a routerLink="/orders" class="nav-link d-none d-lg-inline-flex">Orders</a>
              <a routerLink="/profile" class="nav-link d-none d-lg-inline-flex">{{ auth.currentUser()?.firstName }}</a>
              <button class="ss-btn ss-btn-outline ss-btn-sm" (click)="auth.logout()">Logout</button>
            } @else {
              <a routerLink="/auth/login" class="ss-btn ss-btn-outline ss-btn-sm">Sign in</a>
              <a routerLink="/auth/register" class="ss-btn ss-btn-primary ss-btn-sm d-none d-sm-inline-flex">Join Free</a>
            }
          </nav>
        </div>
      </header>

      <main class="main-content">
        <router-outlet />
      </main>

      <footer class="footer">
        <div class="container py-4 d-flex flex-wrap justify-content-between align-items-center gap-3">
          <div>
            <strong>ShopSphere</strong> · Enterprise E-Commerce Platform
            <div class="small">Built with ASP.NET Core 8 Clean Architecture, SQL Server & Angular 19</div>
          </div>
          <div class="d-flex gap-3 small">
            <a routerLink="/catalog">Shop All</a>
            <a routerLink="/orders">Track Orders</a>
            <a routerLink="/profile">My Account</a>
          </div>
        </div>
      </footer>
    </div>
  `,
  styles: [`
    .shell { min-height: 100vh; display: flex; flex-direction: column; }
    .topbar { position: sticky; top: 0; z-index: 50; background: rgba(255,255,255,.94); backdrop-filter: blur(10px); border-bottom: 1px solid var(--ss-border); }
    .brand { display: inline-flex; align-items: center; gap: 8px; font-size: 1.15rem; font-weight: 800; letter-spacing: -0.02em; color: var(--ss-ink); white-space: nowrap; }
    .logo-dot { width: 30px; height: 30px; border-radius: 8px; background: var(--ss-primary); color: #fff; display: inline-flex; align-items: center; justify-content: center; font-weight: 800; }
    .search-form { display: flex; gap: 6px; max-width: 520px; }
    .search-form .ss-input { padding: 8px 12px; }
    .nav-link { font-size: 0.875rem; font-weight: 600; color: var(--ss-ink-secondary); padding: 6px 10px; border-radius: 8px; }
    .nav-link:hover { background: var(--ss-bg); color: var(--ss-ink); }
    .portal-pill { background: var(--ss-primary-soft); color: var(--ss-primary); }
    .portal-pill.ops { background: #ecfdf5; color: #047857; }
    .icon-btn { position: relative; display: inline-flex; align-items: center; justify-content: center; width: 36px; height: 36px; border-radius: 8px; border: 1px solid var(--ss-border); background: #fff; font-size: 1rem; }
    .icon-btn:hover { background: var(--ss-bg); }
    .count { position: absolute; top: -5px; right: -5px; min-width: 18px; height: 18px; padding: 0 5px; border-radius: 999px; background: var(--ss-primary); color: #fff; font-size: 0.65rem; font-weight: 700; display: inline-flex; align-items: center; justify-content: center; }
    .main-content { flex: 1; }
    .footer { background: #0f172a; color: #cbd5e1; margin-top: 48px; }
    .footer .small { font-size: 0.8rem; color: #94a3b8; }
    .footer a:hover { color: #fff; }
  `]
})
export class CustomerLayoutComponent implements OnInit {
  readonly auth = inject(AuthService);
  readonly api = inject(ApiService);
  private readonly router = inject(Router);
  searchQuery = '';

  ngOnInit(): void {
    if (!this.auth.isAuthenticated()) return;

    const loadHeaderCounts = () => {
      this.api.getCart().subscribe({ error: () => {} });
      this.api.getWishlist().subscribe({ error: () => {} });
    };

    // Proactively refresh before firing parallel cart & wishlist requests
    if (this.auth.isAccessTokenExpired() && this.auth.refreshToken) {
      this.auth.refreshAccessTokenSingleFlight().subscribe({
        next: () => loadHeaderCounts(),
        error: () => {
          this.auth.clearSession();
          this.router.navigate(['/auth/login']);
        }
      });
    } else {
      loadHeaderCounts();
    }
  }

  onSearch(): void {
    this.router.navigate(['/catalog'], { queryParams: { search: this.searchQuery || null } });
  }
}
