import { Routes } from '@angular/router';
import { CustomerLayoutComponent } from './layouts/customer-layout.component';
import { PortalLayoutComponent } from './layouts/portal-layout.component';
import { authGuard, roleGuard } from './core/guards/auth.guards';

export const routes: Routes = [
  {
    path: 'auth',
    children: [
      { path: 'login', loadComponent: () => import('./features/auth/auth-pages.component').then(m => m.LoginComponent) },
      { path: 'register', loadComponent: () => import('./features/auth/auth-pages.component').then(m => m.RegisterComponent) },
      { path: 'forgot-password', loadComponent: () => import('./features/auth/auth-pages.component').then(m => m.ForgotPasswordComponent) }
    ]
  },
  {
    path: '',
    component: CustomerLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: '', loadComponent: () => import('./features/customer/home.component').then(m => m.HomeComponent) },
      { path: 'catalog', loadComponent: () => import('./features/customer/catalog.component').then(m => m.CatalogComponent) },
      { path: 'products/:slug', loadComponent: () => import('./features/customer/product-detail.component').then(m => m.ProductDetailComponent) },
      { path: 'cart', canActivate: [authGuard], loadComponent: () => import('./features/customer/cart.component').then(m => m.CartComponent) },
      { path: 'wishlist', canActivate: [authGuard], loadComponent: () => import('./features/customer/wishlist.component').then(m => m.WishlistComponent) },
      { path: 'checkout', canActivate: [authGuard], loadComponent: () => import('./features/customer/checkout.component').then(m => m.CheckoutComponent) },
      { path: 'orders', canActivate: [authGuard], loadComponent: () => import('./features/customer/orders.component').then(m => m.OrdersComponent) },
      { path: 'orders/:id', canActivate: [authGuard], loadComponent: () => import('./features/customer/order-detail.component').then(m => m.OrderDetailComponent) },
      { path: 'returns', canActivate: [authGuard], loadComponent: () => import('./features/customer/my-returns.component').then(m => m.MyReturnsComponent) },
      { path: 'profile', canActivate: [authGuard], loadComponent: () => import('./features/customer/profile.component').then(m => m.ProfileComponent) }
    ]
  },
  {
    path: 'admin',
    component: PortalLayoutComponent,
    data: { portal: 'admin' },
    canActivate: [roleGuard(['SuperAdmin', 'Admin'])],
    children: [
      { path: '', loadComponent: () => import('./features/admin/admin-dashboard.component').then(m => m.AdminDashboardComponent) },
      { path: 'products', loadComponent: () => import('./features/admin/admin-products.component').then(m => m.AdminProductsComponent) },
      { path: 'catalog-meta', loadComponent: () => import('./features/admin/admin-catalog-meta.component').then(m => m.AdminCatalogMetaComponent) },
      { path: 'orders', loadComponent: () => import('./features/admin/admin-orders.component').then(m => m.AdminOrdersComponent) },
      { path: 'payments', loadComponent: () => import('./features/admin/admin-payments.component').then(m => m.AdminPaymentsComponent) },
      { path: 'coupons', loadComponent: () => import('./features/admin/admin-coupons.component').then(m => m.AdminCouponsComponent) },
      { path: 'discounts', loadComponent: () => import('./features/admin/admin-discounts.component').then(m => m.AdminDiscountsComponent) },
      { path: 'reviews', loadComponent: () => import('./features/admin/admin-reviews.component').then(m => m.AdminReviewsComponent) },
      { path: 'users', loadComponent: () => import('./features/admin/admin-users.component').then(m => m.AdminUsersComponent) },
      { path: 'audit-logs', loadComponent: () => import('./features/admin/admin-audit-logs.component').then(m => m.AdminAuditLogsComponent) }
    ]
  },
  {
    path: 'manager',
    component: PortalLayoutComponent,
    data: { portal: 'manager' },
    canActivate: [roleGuard(['SuperAdmin', 'Admin', 'InventoryManager', 'OrderManager', 'DeliveryManager'])],
    children: [
      { path: '', loadComponent: () => import('./features/operations/ops-dashboard.component').then(m => m.OpsDashboardComponent) },
      { path: 'orders', loadComponent: () => import('./features/admin/admin-orders.component').then(m => m.AdminOrdersComponent) },
      { path: 'warehouses', loadComponent: () => import('./features/operations/ops-warehouses.component').then(m => m.OpsWarehousesComponent) },
      { path: 'inventory', loadComponent: () => import('./features/operations/ops-inventory.component').then(m => m.OpsInventoryComponent) },
      { path: 'shipments', loadComponent: () => import('./features/operations/ops-shipments.component').then(m => m.OpsShipmentsComponent) },
      { path: 'returns', loadComponent: () => import('./features/operations/ops-returns.component').then(m => m.OpsReturnsComponent) }
    ]
  },
  { path: 'fulfillment', redirectTo: 'manager', pathMatch: 'prefix' },
  { path: 'operations', redirectTo: 'manager', pathMatch: 'prefix' },
  { path: '**', redirectTo: '' }
];

