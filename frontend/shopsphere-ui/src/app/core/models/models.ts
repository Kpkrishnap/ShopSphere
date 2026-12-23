export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors?: Record<string, string[]>;
  traceId?: string;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface AuthUser {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
  roles: string[];
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  user: AuthUser;
}

export interface Category {
  id: string;
  name: string;
  slug: string;
  description?: string;
  imageUrl?: string;
  parentCategoryId?: string;
  displayOrder: number;
  isActive: boolean;
  productCount: number;
}

export interface Brand {
  id: string;
  name: string;
  slug: string;
  description?: string;
  logoUrl?: string;
  websiteUrl?: string;
  isActive: boolean;
  productCount: number;
}

export interface ProductListItem {
  id: string;
  name: string;
  slug: string;
  sku: string;
  shortDescription?: string;
  basePrice: number;
  effectivePrice: number;
  compareAtPrice?: number;
  isFeatured: boolean;
  isActive: boolean;
  averageRating: number;
  reviewCount: number;
  categoryName: string;
  brandName: string;
  primaryImageUrl?: string;
  totalAvailableStock: number;
}

export interface ProductImage {
  id: string;
  imageUrl: string;
  altText?: string;
  displayOrder: number;
  isPrimary: boolean;
}

export interface ProductVariant {
  id: string;
  sku: string;
  name: string;
  color?: string;
  size?: string;
  priceAdjustment: number;
  imageUrl?: string;
  isActive: boolean;
  availableStock: number;
}

export interface ProductDetail {
  id: string;
  name: string;
  slug: string;
  sku: string;
  shortDescription?: string;
  description: string;
  basePrice: number;
  effectivePrice: number;
  compareAtPrice?: number;
  taxRatePercent: number;
  weightKg?: number;
  isFeatured: boolean;
  isActive: boolean;
  averageRating: number;
  reviewCount: number;
  specificationsJson?: string;
  categoryId: string;
  categoryName: string;
  brandId: string;
  brandName: string;
  totalAvailableStock: number;
  images: ProductImage[];
  variants: ProductVariant[];
}

export interface Review {
  id: string;
  productId: string;
  productName: string;
  userId: string;
  authorName: string;
  rating: number;
  title: string;
  comment: string;
  isVerifiedPurchase: boolean;
  status: number;
  helpfulCount: number;
  createdAt: string;
}

export interface CartItem {
  id: string;
  productId: string;
  productName: string;
  productSlug: string;
  sku: string;
  productVariantId?: string;
  variantName?: string;
  imageUrl?: string;
  quantity: number;
  unitPrice: number;
  lineSubTotal: number;
  taxRatePercent: number;
  availableStock: number;
}

export interface Cart {
  id: string;
  items: CartItem[];
  totalQuantity: number;
  subTotal: number;
  estimatedTax: number;
  estimatedShipping: number;
  estimatedTotal: number;
}

export interface WishlistItem {
  id: string;
  productId: string;
  productName: string;
  productSlug: string;
  productVariantId?: string;
  variantName?: string;
  imageUrl?: string;
  price: number;
  compareAtPrice?: number;
  inStock: boolean;
  addedAt: string;
}

export interface Wishlist {
  id: string;
  items: WishlistItem[];
}

export interface Address {
  id: string;
  label: string;
  fullName: string;
  phoneNumber: string;
  addressLine1: string;
  addressLine2?: string;
  landmark?: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  addressType: number;
  isDefaultShipping: boolean;
  isDefaultBilling: boolean;
}

export interface CustomerProfile {
  userId: string;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
  dateOfBirth?: string;
  gender: number;
  preferredLanguage?: string;
  preferredCurrency?: string;
  marketingOptIn: boolean;
  loyaltyPoints: number;
}

export interface OrderSummary {
  id: string;
  orderNumber: string;
  userId: string;
  customerName: string;
  customerEmail: string;
  status: number;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  shippingFee: number;
  totalAmount: number;
  itemCount: number;
  createdAt: string;
}

export interface OrderDetail {
  id: string;
  orderNumber: string;
  userId: string;
  customerName: string;
  customerEmail: string;
  status: number;
  currency: string;
  subTotal: number;
  discountAmount: number;
  taxAmount: number;
  shippingFee: number;
  totalAmount: number;
  couponCode?: string;
  shippingAddressJson: string;
  notes?: string;
  cancellationReason?: string;
  createdAt: string;
  deliveredAt?: string;
  items: {
    id: string;
    productId: string;
    productName: string;
    sku: string;
    variantName?: string;
    imageUrl?: string;
    quantity: number;
    unitPrice: number;
    taxRatePercent: number;
    taxAmount: number;
    lineTotal: number;
  }[];
  statusHistory: {
    fromStatus?: number;
    toStatus: number;
    notes?: string;
    changedAt: string;
    changedBy?: string;
  }[];
  latestPaymentStatus?: string;
  trackingNumber?: string;
}

export interface Coupon {
  id: string;
  code: string;
  description: string;
  discountType: number;
  discountValue: number;
  minimumOrderAmount: number;
  maximumDiscountAmount?: number;
  maxUsageTotal?: number;
  maxUsagePerUser: number;
  usedCount: number;
  validFrom: string;
  validTo: string;
  isActive: boolean;
}

export interface Warehouse {
  id: string;
  code: string;
  name: string;
  addressLine1: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  contactEmail?: string;
  contactPhone?: string;
  isActive: boolean;
  totalSkus: number;
  lowStockCount: number;
}

export interface InventoryItem {
  id: string;
  warehouseId: string;
  warehouseName: string;
  productId: string;
  productName: string;
  sku: string;
  productVariantId?: string;
  variantName?: string;
  quantityOnHand: number;
  quantityReserved: number;
  quantityAvailable: number;
  reorderLevel: number;
  isLowStock: boolean;
  binLocation?: string;
  updatedAt?: string;
}

export interface StockTransaction {
  id: string;
  inventoryId: string;
  warehouseName: string;
  productName: string;
  sku: string;
  transactionType: number;
  quantityChange: number;
  quantityBefore: number;
  quantityAfter: number;
  referenceType?: string;
  referenceId?: string;
  notes?: string;
  createdAt: string;
  createdBy?: string;
}

export interface Shipment {
  id: string;
  orderId: string;
  orderNumber: string;
  warehouseId: string;
  warehouseName: string;
  trackingNumber: string;
  carrierName: string;
  status: number;
  estimatedDeliveryDate?: string;
  shippedAt?: string;
  deliveredAt?: string;
  trackingEvents: {
    status: number;
    location: string;
    description: string;
    eventTime: string;
  }[];
}

export interface ReturnDto {
  id: string;
  returnNumber: string;
  orderId: string;
  orderNumber: string;
  userId: string;
  customerName: string;
  status: number;
  reason: string;
  requestedRefundAmount: number;
  approvedRefundAmount?: number;
  refundReference?: string;
  createdAt: string;
  items: {
    id: string;
    orderItemId: string;
    productName: string;
    quantity: number;
    condition: number;
    refundAmount: number;
    restockApproved: boolean;
  }[];
}

export interface AdminDashboard {
  totalRevenue: number;
  revenueThisMonth: number;
  totalOrders: number;
  pendingOrders: number;
  totalCustomers: number;
  totalProducts: number;
  lowStockItems: number;
  pendingReturns: number;
  revenueSeries: { period: string; revenue: number; orders: number }[];
  topProducts: { productId: string; name: string; unitsSold: number; revenue: number }[];
}

export interface OpsDashboard {
  activeWarehouses: number;
  totalSkus: number;
  lowStockCount: number;
  ordersToPack: number;
  activeShipments: number;
  pendingReturns: number;
}

export interface AdminUser {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
  isActive: boolean;
  roles: string[];
  createdAt: string;
  lastLoginAt?: string;
}

export const ORDER_STATUS_LABELS: Record<number, string> = {
  1: 'Pending Payment',
  2: 'Confirmed',
  3: 'Processing',
  4: 'Packed',
  5: 'Shipped',
  6: 'Out for Delivery',
  7: 'Delivered',
  8: 'Cancelled',
  9: 'Return Requested',
  10: 'Returned',
  11: 'Refunded'
};

export const SHIPMENT_STATUS_LABELS: Record<number, string> = {
  1: 'Pending',
  2: 'Label Created',
  3: 'Picked Up',
  4: 'In Transit',
  5: 'Out for Delivery',
  6: 'Delivered',
  7: 'Failed Delivery',
  8: 'Returned to Origin'
};

export const RETURN_STATUS_LABELS: Record<number, string> = {
  1: 'Requested',
  2: 'Approved',
  3: 'Rejected',
  4: 'Pickup Scheduled',
  5: 'Received',
  6: 'Inspected',
  7: 'Refund Initiated',
  8: 'Refunded',
  9: 'Closed'
};

