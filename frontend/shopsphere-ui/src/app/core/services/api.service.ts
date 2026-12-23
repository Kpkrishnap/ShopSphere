import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Address, AdminDashboard, AdminUser, ApiResponse, Brand, Cart, Category, Coupon,
  CustomerProfile, InventoryItem, OpsDashboard, OrderDetail, OrderSummary, PagedResult,
  ProductDetail, ProductListItem, ReturnDto, Review, Shipment, StockTransaction, Warehouse, Wishlist
} from '../models/models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  readonly cartCount = signal(0);
  readonly wishlistCount = signal(0);

  // Catalog
  getProducts(params: Record<string, string | number | boolean | undefined>): Observable<ApiResponse<PagedResult<ProductListItem>>> {
    let httpParams = new HttpParams();
    Object.entries(params).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') httpParams = httpParams.set(k, String(v));
    });
    return this.http.get<ApiResponse<PagedResult<ProductListItem>>>(`${this.base}/products`, { params: httpParams });
  }
  getProductBySlug(slug: string): Observable<ApiResponse<ProductDetail>> {
    return this.http.get<ApiResponse<ProductDetail>>(`${this.base}/products/slug/${slug}`);
  }
  getProductById(id: string): Observable<ApiResponse<ProductDetail>> {
    return this.http.get<ApiResponse<ProductDetail>>(`${this.base}/products/${id}`);
  }
  createProduct(payload: unknown): Observable<ApiResponse<ProductDetail>> {
    return this.http.post<ApiResponse<ProductDetail>>(`${this.base}/products`, payload);
  }
  updateProduct(id: string, payload: unknown): Observable<ApiResponse<ProductDetail>> {
    return this.http.put<ApiResponse<ProductDetail>>(`${this.base}/products/${id}`, payload);
  }
  deleteProduct(id: string): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.base}/products/${id}`);
  }

  getCategories(): Observable<ApiResponse<Category[]>> {
    return this.http.get<ApiResponse<Category[]>>(`${this.base}/categories`);
  }
  createCategory(payload: unknown): Observable<ApiResponse<Category>> {
    return this.http.post<ApiResponse<Category>>(`${this.base}/categories`, payload);
  }
  deleteCategory(id: string): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.base}/categories/${id}`);
  }

  getBrands(): Observable<ApiResponse<Brand[]>> {
    return this.http.get<ApiResponse<Brand[]>>(`${this.base}/brands`);
  }
  createBrand(payload: unknown): Observable<ApiResponse<Brand>> {
    return this.http.post<ApiResponse<Brand>>(`${this.base}/brands`, payload);
  }
  deleteBrand(id: string): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.base}/brands/${id}`);
  }

  // Reviews
  getProductReviews(productId: string): Observable<ApiResponse<PagedResult<Review>>> {
    return this.http.get<ApiResponse<PagedResult<Review>>>(`${this.base}/reviews/product/${productId}?pageSize=50`);
  }
  getModerationReviews(): Observable<ApiResponse<PagedResult<Review>>> {
    return this.http.get<ApiResponse<PagedResult<Review>>>(`${this.base}/reviews/moderation?pageSize=50`);
  }
  createReview(payload: { productId: string; rating: number; title: string; comment: string }): Observable<ApiResponse<Review>> {
    return this.http.post<ApiResponse<Review>>(`${this.base}/reviews`, payload);
  }
  moderateReview(id: string, status: number, moderationNotes?: string): Observable<ApiResponse<Review>> {
    return this.http.put<ApiResponse<Review>>(`${this.base}/reviews/${id}/moderate`, { status, moderationNotes });
  }

  // Cart & Wishlist
  getCart(): Observable<ApiResponse<Cart>> {
    return this.http.get<ApiResponse<Cart>>(`${this.base}/cart`)
      .pipe(tap(res => this.cartCount.set(res.data.totalQuantity)));
  }
  addToCart(productId: string, productVariantId?: string, quantity = 1): Observable<ApiResponse<Cart>> {
    return this.http.post<ApiResponse<Cart>>(`${this.base}/cart/items`, { productId, productVariantId, quantity })
      .pipe(tap(res => this.cartCount.set(res.data.totalQuantity)));
  }
  updateCartItem(itemId: string, quantity: number): Observable<ApiResponse<Cart>> {
    return this.http.put<ApiResponse<Cart>>(`${this.base}/cart/items/${itemId}`, { quantity })
      .pipe(tap(res => this.cartCount.set(res.data.totalQuantity)));
  }
  removeCartItem(itemId: string): Observable<ApiResponse<Cart>> {
    return this.http.delete<ApiResponse<Cart>>(`${this.base}/cart/items/${itemId}`)
      .pipe(tap(res => this.cartCount.set(res.data.totalQuantity)));
  }

  getWishlist(): Observable<ApiResponse<Wishlist>> {
    return this.http.get<ApiResponse<Wishlist>>(`${this.base}/wishlist`)
      .pipe(tap(res => this.wishlistCount.set(res.data.items.length)));
  }
  addToWishlist(productId: string, productVariantId?: string): Observable<ApiResponse<Wishlist>> {
    return this.http.post<ApiResponse<Wishlist>>(`${this.base}/wishlist/items`, { productId, productVariantId })
      .pipe(tap(res => this.wishlistCount.set(res.data.items.length)));
  }
  removeFromWishlist(itemId: string): Observable<ApiResponse<Wishlist>> {
    return this.http.delete<ApiResponse<Wishlist>>(`${this.base}/wishlist/items/${itemId}`)
      .pipe(tap(res => this.wishlistCount.set(res.data.items.length)));
  }

  // Profile & Addresses
  getProfile(): Observable<ApiResponse<CustomerProfile>> {
    return this.http.get<ApiResponse<CustomerProfile>>(`${this.base}/customer/profile`);
  }
  updateProfile(payload: unknown): Observable<ApiResponse<CustomerProfile>> {
    return this.http.put<ApiResponse<CustomerProfile>>(`${this.base}/customer/profile`, payload);
  }
  getAddresses(): Observable<ApiResponse<Address[]>> {
    return this.http.get<ApiResponse<Address[]>>(`${this.base}/customer/addresses`);
  }
  createAddress(payload: unknown): Observable<ApiResponse<Address>> {
    return this.http.post<ApiResponse<Address>>(`${this.base}/customer/addresses`, payload);
  }
  updateAddress(id: string, payload: unknown): Observable<ApiResponse<Address>> {
    return this.http.put<ApiResponse<Address>>(`${this.base}/customer/addresses/${id}`, payload);
  }
  deleteAddress(id: string): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.base}/customer/addresses/${id}`);
  }
  changePassword(payload: { currentPassword: string; newPassword: string }): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.base}/auth/change-password`, payload);
  }
  getDiscounts(): Observable<ApiResponse<{ id: string; name: string; description?: string; discountType: number; discountValue: number; startDate: string; endDate: string; isActive: boolean }[]>> {
    return this.http.get<ApiResponse<{ id: string; name: string; description?: string; discountType: number; discountValue: number; startDate: string; endDate: string; isActive: boolean }[]>>(`${this.base}/discounts`);
  }
  createDiscount(payload: unknown): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.base}/discounts`, payload);
  }
  updateDiscount(id: string, payload: unknown): Observable<ApiResponse<unknown>> {
    return this.http.put<ApiResponse<unknown>>(`${this.base}/discounts/${id}`, payload);
  }

  // Coupons, Orders, Payments
  validateCoupon(code: string, subTotal: number): Observable<ApiResponse<{ isValid: boolean; code: string; discountAmount: number; message: string }>> {
    return this.http.post<ApiResponse<{ isValid: boolean; code: string; discountAmount: number; message: string }>>(
      `${this.base}/coupons/validate?code=${encodeURIComponent(code)}&subTotal=${subTotal}`, {});
  }
  getCoupons(): Observable<ApiResponse<Coupon[]>> {
    return this.http.get<ApiResponse<Coupon[]>>(`${this.base}/coupons`);
  }
  createCoupon(payload: unknown): Observable<ApiResponse<Coupon>> {
    return this.http.post<ApiResponse<Coupon>>(`${this.base}/coupons`, payload);
  }
  deleteCoupon(id: string): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.base}/coupons/${id}`);
  }

  placeOrder(payload: unknown): Observable<ApiResponse<OrderDetail>> {
    return this.http.post<ApiResponse<OrderDetail>>(`${this.base}/orders`, payload);
  }
  getMyOrders(): Observable<ApiResponse<PagedResult<OrderSummary>>> {
    return this.http.get<ApiResponse<PagedResult<OrderSummary>>>(`${this.base}/orders/my-orders?pageSize=50`);
  }
  getAllOrders(status?: number): Observable<ApiResponse<PagedResult<OrderSummary>>> {
    const qs = status ? `&status=${status}` : '';
    return this.http.get<ApiResponse<PagedResult<OrderSummary>>>(`${this.base}/orders?pageSize=50${qs}`);
  }
  getOrderById(id: string): Observable<ApiResponse<OrderDetail>> {
    return this.http.get<ApiResponse<OrderDetail>>(`${this.base}/orders/${id}`);
  }
  cancelOrder(id: string, reason: string): Observable<ApiResponse<OrderDetail>> {
    return this.http.put<ApiResponse<OrderDetail>>(`${this.base}/orders/${id}/cancel`, { reason });
  }
  updateOrderStatus(id: string, status: number, notes?: string): Observable<ApiResponse<OrderDetail>> {
    return this.http.put<ApiResponse<OrderDetail>>(`${this.base}/orders/${id}/status`, { status, notes });
  }
  downloadInvoice(id: string): Observable<Blob> {
    return this.http.get(`${this.base}/orders/${id}/invoice`, { responseType: 'blob' });
  }

  initiatePayment(orderId: string, provider = 2): Observable<ApiResponse<{ paymentId: string; orderId: string; orderNumber: string; gatewayOrderId: string; publicKey: string; amount: number; currency: string }>> {
    return this.http.post<ApiResponse<{ paymentId: string; orderId: string; orderNumber: string; gatewayOrderId: string; publicKey: string; amount: number; currency: string }>>(
      `${this.base}/payments/initiate/${orderId}?provider=${provider}`, {});
  }
  verifyPayment(payload: { paymentId: string; gatewayOrderId: string; gatewayPaymentId: string; signature: string }): Observable<ApiResponse<unknown>> {
    return this.http.post<ApiResponse<unknown>>(`${this.base}/payments/verify`, payload);
  }

  // Operations & Admin
  getAdminDashboard(): Observable<ApiResponse<AdminDashboard>> {
    return this.http.get<ApiResponse<AdminDashboard>>(`${this.base}/admin/dashboard`);
  }
  getOpsDashboard(): Observable<ApiResponse<OpsDashboard>> {
    return this.http.get<ApiResponse<OpsDashboard>>(`${this.base}/operations/dashboard`);
  }
  getUsers(role?: string, search?: string): Observable<ApiResponse<PagedResult<AdminUser>>> {
    let params = new HttpParams().set('pageSize', '50');
    if (role) params = params.set('role', role);
    if (search) params = params.set('search', search);
    return this.http.get<ApiResponse<PagedResult<AdminUser>>>(`${this.base}/admin/users`, { params });
  }
  createUser(payload: { email: string; password: string; firstName: string; lastName: string; phoneNumber?: string; roles: string[]; isActive: boolean }): Observable<ApiResponse<AdminUser>> {
    return this.http.post<ApiResponse<AdminUser>>(`${this.base}/admin/users`, payload);
  }
  updateUserRoles(userId: string, payload: { roles: string[]; isActive: boolean; firstName?: string; lastName?: string; phoneNumber?: string }): Observable<ApiResponse<AdminUser>> {
    return this.http.put<ApiResponse<AdminUser>>(`${this.base}/admin/users/${userId}/roles`, payload);
  }
  deleteUser(userId: string): Observable<ApiResponse<unknown>> {
    return this.http.delete<ApiResponse<unknown>>(`${this.base}/admin/users/${userId}`);
  }
  getWarehouses(): Observable<ApiResponse<Warehouse[]>> {
    return this.http.get<ApiResponse<Warehouse[]>>(`${this.base}/warehouses`);
  }
  createWarehouse(payload: unknown): Observable<ApiResponse<Warehouse>> {
    return this.http.post<ApiResponse<Warehouse>>(`${this.base}/warehouses`, payload);
  }
  updateWarehouse(id: string, payload: unknown): Observable<ApiResponse<Warehouse>> {
    return this.http.put<ApiResponse<Warehouse>>(`${this.base}/warehouses/${id}`, payload);
  }
  allocateInventory(payload: { warehouseId: string; productId: string; productVariantId?: string; quantity: number; reorderLevel?: number; binLocation?: string }): Observable<ApiResponse<InventoryItem>> {
    return this.http.post<ApiResponse<InventoryItem>>(`${this.base}/inventory/allocate`, payload);
  }
  getInventory(lowStockOnly = false): Observable<ApiResponse<PagedResult<InventoryItem>>> {
    return this.http.get<ApiResponse<PagedResult<InventoryItem>>>(`${this.base}/inventory?lowStockOnly=${lowStockOnly}&pageSize=100`);
  }
  getLowStockAlerts(): Observable<ApiResponse<{ inventoryId: string; warehouseId: string; warehouseName: string; productId: string; productName: string; sku: string; quantityAvailable: number; reorderLevel: number; severity: string; suggestedReorderQty: number }[]>> {
    return this.http.get<ApiResponse<{ inventoryId: string; warehouseId: string; warehouseName: string; productId: string; productName: string; sku: string; quantityAvailable: number; reorderLevel: number; severity: string; suggestedReorderQty: number }[]>>(`${this.base}/inventory/low-stock-alerts`);
  }
  adjustInventory(payload: { inventoryId: string; transactionType: number; quantityChange: number; notes?: string }): Observable<ApiResponse<InventoryItem>> {
    return this.http.post<ApiResponse<InventoryItem>>(`${this.base}/inventory/adjust`, payload);
  }
  getStockTransactions(): Observable<ApiResponse<PagedResult<StockTransaction>>> {
    return this.http.get<ApiResponse<PagedResult<StockTransaction>>>(`${this.base}/inventory/transactions?pageSize=50`);
  }
  getShipments(): Observable<ApiResponse<PagedResult<Shipment>>> {
    return this.http.get<ApiResponse<PagedResult<Shipment>>>(`${this.base}/shipments?pageSize=50`);
  }
  createShipment(payload: { orderId: string; warehouseId: string; carrierName: string; notes?: string }): Observable<ApiResponse<Shipment>> {
    return this.http.post<ApiResponse<Shipment>>(`${this.base}/shipments`, payload);
  }
  updateShipmentStatus(id: string, payload: { status: number; location: string; description: string }): Observable<ApiResponse<Shipment>> {
    return this.http.put<ApiResponse<Shipment>>(`${this.base}/shipments/${id}/status`, payload);
  }
  trackByOrder(orderId: string): Observable<ApiResponse<Shipment | null>> {
    return this.http.get<ApiResponse<Shipment | null>>(`${this.base}/shipments/track/${orderId}`);
  }
  getMyReturns(): Observable<ApiResponse<PagedResult<ReturnDto>>> {
    return this.http.get<ApiResponse<PagedResult<ReturnDto>>>(`${this.base}/returns/my-returns?pageSize=50`);
  }
  getAllReturns(): Observable<ApiResponse<PagedResult<ReturnDto>>> {
    return this.http.get<ApiResponse<PagedResult<ReturnDto>>>(`${this.base}/returns?pageSize=50`);
  }
  createReturn(payload: unknown): Observable<ApiResponse<ReturnDto>> {
    return this.http.post<ApiResponse<ReturnDto>>(`${this.base}/returns`, payload);
  }
  processReturn(id: string, payload: { status: number; restockItems: boolean; adminNotes?: string }): Observable<ApiResponse<ReturnDto>> {
    return this.http.put<ApiResponse<ReturnDto>>(`${this.base}/returns/${id}/process`, payload);
  }

  // Enterprise: Audit Logs, Payments, Sales Reports, CSV Exports
  getAuditLogs(entityName?: string, search?: string): Observable<ApiResponse<PagedResult<{ id: string; userEmail?: string; action: string; entityName: string; entityId?: string; ipAddress?: string; metadataJson?: string; timestamp: string }>>> {
    let params = new HttpParams().set('pageSize', '50');
    if (entityName) params = params.set('entityName', entityName);
    if (search) params = params.set('search', search);
    return this.http.get<ApiResponse<PagedResult<{ id: string; userEmail?: string; action: string; entityName: string; entityId?: string; ipAddress?: string; metadataJson?: string; timestamp: string }>>>(`${this.base}/admin/audit-logs`, { params });
  }
  getPayments(): Observable<ApiResponse<PagedResult<{ id: string; orderId: string; orderNumber: string; provider: number; status: number; gatewayOrderId?: string; gatewayPaymentId?: string; amount: number; refundedAmount: number; currency: string; signatureVerified: boolean; paidAt?: string; createdAt: string }>>> {
    return this.http.get<ApiResponse<PagedResult<{ id: string; orderId: string; orderNumber: string; provider: number; status: number; gatewayOrderId?: string; gatewayPaymentId?: string; amount: number; refundedAmount: number; currency: string; signatureVerified: boolean; paidAt?: string; createdAt: string }>>>(`${this.base}/payments?pageSize=50`);
  }
  exportOrdersCsv(): Observable<Blob> {
    return this.http.get(`${this.base}/admin/export/orders`, { responseType: 'blob' });
  }
  exportProductsCsv(): Observable<Blob> {
    return this.http.get(`${this.base}/admin/export/products`, { responseType: 'blob' });
  }
  getSalesReport(from?: string, to?: string): Observable<ApiResponse<{ orderCount: number; grossRevenue: number; totalDiscounts: number; totalTax: number; averageOrderValue: number }>> {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<ApiResponse<{ orderCount: number; grossRevenue: number; totalDiscounts: number; totalTax: number; averageOrderValue: number }>>(`${this.base}/admin/reports/sales`, { params });
  }
}

