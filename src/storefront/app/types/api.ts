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
  defaultVariantId?: string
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
  imageUrl?: string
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
  productId?: string
  productVariantId?: string
  variantId?: string
  productName: string
  productSlug?: string
  productImageUrl?: string
  mainImageUrl?: string
  sku: string
  unitPrice?: number
  finalUnitPrice?: number
  basePrice?: number
  salePrice?: number
  quantity: number
  totalPrice?: number
  lineTotal?: number
  weightKg?: number
  isInStock?: boolean
  availableStock?: number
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

export interface PaymentVerificationResponseDto {
  isSuccess: boolean
  paymentId: string
  trackingNumber: string
  status: string
  orderNumber: string
  orderId?: string
  referenceNumber?: string
  maskedCardNumber?: string
  errorMessage?: string
  amount?: number
  gatewayName?: string
  gatewayDisplayName?: string
}

export interface PaymentDto {
  id: string
  orderId: string
  orderNumber: string
  amount: number
  amountRefunded: number
  currency: string
  status: string
  providerName: string
  trackingNumber: string
  referenceNumber?: string
  authorityToken?: string
  maskedCardNumber?: string
  cardHolderName?: string
  failureReason?: string
  paidAtUtc?: string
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
  productVariantId: string
  productId: string
  productName: string
  variantSku: string
  unitPrice: number
  discountAmount: number
  quantity: number
  totalPrice: number
}

export interface OrderDetailDto {
  id: string
  orderNumber: string
  status: string
  paymentStatus?: string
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
export interface SendOtpResponseDto {
  phoneNumber: string
  expiresInSeconds: number
  message: string
}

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

export interface CustomerAddressDto {
  id: string
  userId: string
  title: string
  fullName: string
  phoneNumber: string
  country: string
  stateOrProvince: string
  city: string
  streetLine1: string
  streetLine2?: string
  postalCode: string
  isDefault: boolean
  createdAtUtc: string
}

// CMS & SEO Types
export interface StorefrontCmsPageDto {
  id: string
  slug: string
  title: string
  content: string
  language: string
  publishedAtUtc?: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  robotsNoIndex: boolean
}

export interface StorefrontBannerDto {
  id: string
  title: string
  subtitle?: string
  imageUrl: string
  linkUrl?: string
  slot: string
  displayOrder: number
  language: string
}

export interface StorefrontMenuItemDto {
  id: string
  title: string
  url: string
  icon?: string
  target: string
  displayOrder: number
  children: StorefrontMenuItemDto[]
}

export interface StorefrontMenuDto {
  id: string
  code: string
  title: string
  language: string
  items: StorefrontMenuItemDto[]
}

export interface StorefrontHomeSectionDto {
  id: string
  sectionType: string
  title: string
  subtitle?: string
  configJson: string
  displayOrder: number
}

export interface StorefrontLandingPageDto {
  id: string
  slug: string
  title: string
  language: string
  heroTitle?: string
  heroSubtitle?: string
  heroImageUrl?: string
  ctaText?: string
  ctaUrl?: string
  customCss?: string
  contentHtml: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  robotsNoIndex: boolean
}

export interface StorefrontRedirectDto {
  sourcePath: string
  targetPath: string
  statusCode: number
}

export interface StorefrontSitemapItemDto {
  url: string
  priority: number
  changeFrequency: string
  lastModifiedUtc: string
}

export interface StorefrontArticleSummaryDto {
  id: string
  title: string
  slug: string
  summary: string
  featuredImageUrl?: string
  imageAlt?: string
  category: string
  tags?: string
  author: string
  readingTimeMinutes: number
  publishedAtUtc: string
  viewCount: number
  language: string
}

export interface StorefrontArticleDetailDto {
  id: string
  title: string
  slug: string
  summary: string
  content: string
  featuredImageUrl?: string
  imageAlt?: string
  category: string
  tags?: string
  author: string
  readingTimeMinutes: number
  publishedAtUtc: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  language: string
  viewCount: number
  relatedArticles: StorefrontArticleSummaryDto[]
}

export interface StorefrontArticleCategoryDto {
  name: string
  count: number
}
