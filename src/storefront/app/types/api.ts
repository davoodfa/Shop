export interface ApiResponse<T> {
  isSuccess: boolean
  data?: T
  error?: {
    code: string
    message: string
  }
}

export interface PagedList<T> {
  items: T[]
  pageNumber: number
  totalPages: number
  totalCount: number
  hasPreviousPage: boolean
  hasNextPage: boolean
}

// Catalog types
export interface ProductSummaryDto {
  id: string
  name: string
  slug: string
  mainImageUrl?: string
  price: number
  compareAtPrice?: number
  discountPercentage?: number
  isAvailable: boolean
  averageRating: number
  reviewsCount: number
  primaryCategoryName?: string
  brandName?: string
}

export interface ProductImageDto {
  id: string
  imageUrl: string
  altText?: string
  displayOrder: number
  isMain: boolean
}

export interface ProductVariantDto {
  id: string
  sku: string
  price: number
  compareAtPrice?: number
  costPrice?: number
  weightKg?: number
  isAvailable: boolean
  stockQuantity?: number
  attributes: Record<string, string>
}

export interface ProductSpecificationDto {
  groupName: string
  key: string
  value: string
  displayOrder: number
}

export interface ProductDetailDto {
  id: string
  name: string
  slug: string
  shortDescription?: string
  fullDescription?: string
  metaTitle?: string
  metaKeywords?: string
  metaDescription?: string
  isAvailable: boolean
  sku: string
  price: number
  compareAtPrice?: number
  costPrice?: number
  weightKg?: number
  brand?: {
    id: string
    name: string
    slug: string
    logoUrl?: string
  }
  categories: Array<{
    id: string
    name: string
    slug: string
    isPrimary: boolean
  }>
  variants: ProductVariantDto[]
  images: ProductImageDto[]
  specifications: ProductSpecificationDto[]
}

export interface CategoryTreeDto {
  id: string
  name: string
  slug: string
  description?: string
  iconUrl?: string
  parentCategoryId?: string
  displayOrder: number
  children: CategoryTreeDto[]
}

export interface BrandDto {
  id: string
  name: string
  slug: string
  logoUrl?: string
  description?: string
  websiteUrl?: string
}

// Cart types
export interface CartItemDto {
  id: string
  variantId: string
  productName: string
  productSlug: string
  productImageUrl?: string
  sku: string
  unitPrice: number
  quantity: number
  totalPrice: number
  weightKg: number
}

export interface CartDto {
  id: string
  customerId?: string
  guestId?: string
  couponCode?: string
  subtotal: number
  discountAmount: number
  finalTotal: number
  totalWeightKg: number
  itemsCount: number
  items: CartItemDto[]
}

// Checkout & Orders
export interface ShippingMethodDto {
  id: string
  name: string
  description?: string
  cost: number
  estimatedDays?: number
  freeThreshold?: number
  isActive: boolean
}

export interface OrderAddressDto {
  firstName: string
  lastName: string
  phoneNumber: string
  postalCode: string
  country: string
  province: string
  city: string
  streetAddress: string
  unit?: string
}

export interface CheckoutEstimateRequestDto {
  shippingMethodId?: string
  country?: string
  province?: string
  city?: string
  postalCode?: string
}

export interface CheckoutEstimateDto {
  subtotal: number
  discountAmount: number
  shippingFee: number
  taxAmount: number
  totalAmount: number
  currency: string
  isFreeShipping: boolean
  shippingMethodName?: string
}

export interface CreateOrderRequestDto {
  shippingMethodId: string
  shippingAddress: OrderAddressDto
  customerNotes?: string
  idempotencyKey: string
}

export interface OrderConfirmationDto {
  orderId: string
  orderNumber: string
  status: string
  totalAmount: number
  currency: string
  createdAtUtc: string
}

export interface OrderSummaryDto {
  id: string
  orderNumber: string
  status: string
  totalAmount: number
  currency: string
  itemsCount: number
  createdAtUtc: string
}

export interface OrderItemDto {
  id: string
  variantId: string
  productName: string
  productSlug: string
  sku: string
  unitPrice: number
  quantity: number
  totalPrice: number
}

export interface OrderDetailDto {
  id: string
  orderNumber: string
  status: string
  paymentStatus: string
  subtotal: number
  shippingFee: number
  taxAmount: number
  discountAmount: number
  totalAmount: number
  currency: string
  shippingCarrier?: string
  trackingNumber?: string
  trackingUrl?: string
  shippingAddress: OrderAddressDto
  items: OrderItemDto[]
  createdAtUtc: string
}

// Auth types
export interface CurrentUserDto {
  id: string
  email: string
  firstName: string
  lastName: string
  phoneNumber?: string
  emailConfirmed: boolean
  roles: string[]
  permissions: string[]
}

export interface AuthResponseDto {
  accessToken: string
  refreshToken: string
  expiresAtUtc: string
  user: CurrentUserDto
}
