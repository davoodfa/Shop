import { defineStore } from 'pinia'
import type { CartDto, CartItemDto, ProductDetailDto, ProductSummaryDto } from '~/types/api'

export const useCartStore = defineStore('cart', () => {
  const cart = ref<CartDto | null>(null)
  const isLoading = ref(false)
  const variantByProductId = ref<Record<string, string>>({})
  const pendingVariantLookups = new Map<string, Promise<string | null>>()
  const api = useApi()

  const guestIdCookie = useCookie<string>('shop_guest_id', {
    maxAge: 60 * 60 * 24 * 90,
    sameSite: 'lax'
  })

  // Ensure guestId exists
  if (!guestIdCookie.value) {
    guestIdCookie.value = typeof crypto !== 'undefined' && crypto.randomUUID
      ? crypto.randomUUID()
      : 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
          const r = (Math.random() * 16) | 0
          return (c === 'x' ? r : (r & 0x3) | 0x8).toString(16)
        })
  }

  const itemsCount = computed(() => {
    if (!cart.value?.items) return 0
    return cart.value.items.reduce((sum, item) => sum + item.quantity, 0)
  })

  const subtotal = computed(() => cart.value?.subtotal || 0)
  const discountAmount = computed(() => cart.value?.discountAmount || 0)
  const finalTotal = computed(() => cart.value?.finalTotal || 0)

  const fetchCart = async () => {
    isLoading.value = true
    try {
      const data = await api.get<CartDto>('/api/v1/storefront/cart', {
        guestId: guestIdCookie.value
      })
      cart.value = data
      return data
    } catch {
      return null
    } finally {
      isLoading.value = false
    }
  }

  const addItem = async (variantId: string, quantity: number = 1) => {
    isLoading.value = true
    try {
      const data = await api.post<CartDto>('/api/v1/storefront/cart/items', {
        variantId,
        quantity,
        guestId: guestIdCookie.value
      })
      cart.value = data
      return data
    } finally {
      isLoading.value = false
    }
  }

  const updateQuantity = async (cartItemId: string, quantity: number) => {
    isLoading.value = true
    try {
      const data = await api.put<CartDto>(`/api/v1/storefront/cart/items/${cartItemId}`, {
        quantity,
        guestId: guestIdCookie.value
      })
      cart.value = data
      return data
    } finally {
      isLoading.value = false
    }
  }

  const removeItem = async (cartItemId: string) => {
    isLoading.value = true
    try {
      const data = await api.delete<CartDto>(`/api/v1/storefront/cart/items/${cartItemId}`, {
        guestId: guestIdCookie.value
      })
      cart.value = data
      return data
    } finally {
      isLoading.value = false
    }
  }

  const applyCoupon = async (code: string) => {
    isLoading.value = true
    try {
      const data = await api.post<CartDto>('/api/v1/storefront/cart/coupon', {
        code,
        guestId: guestIdCookie.value
      })
      cart.value = data
      return data
    } finally {
      isLoading.value = false
    }
  }

  const removeCoupon = async () => {
    isLoading.value = true
    try {
      const data = await api.delete<CartDto>('/api/v1/storefront/cart/coupon', {
        guestId: guestIdCookie.value
      })
      cart.value = data
      return data
    } finally {
      isLoading.value = false
    }
  }

  const clearCart = () => {
    cart.value = null
  }

  const findCartItem = (product: Pick<ProductSummaryDto, 'id' | 'name' | 'slug' | 'defaultVariantId'>): CartItemDto | null => {
    const items = cart.value?.items
    if (!items || items.length === 0) return null

    const knownVariantId = product.defaultVariantId || variantByProductId.value[product.id]
    if (knownVariantId) {
      const byVariant = items.find((item) => (item.productVariantId || item.variantId) === knownVariantId)
      if (byVariant) return byVariant
    }

    return (
      items.find((item) => item.productId && item.productId === product.id) ||
      items.find((item) => item.productSlug && item.productSlug === product.slug) ||
      items.find((item) => item.productName === product.name) ||
      null
    )
  }

  const resolveProductVariantId = async (
    product: Pick<ProductSummaryDto, 'id' | 'name' | 'slug' | 'defaultVariantId'>
  ): Promise<string | null> => {
    if (product.defaultVariantId) {
      variantByProductId.value[product.id] = product.defaultVariantId
      return product.defaultVariantId
    }

    const cached = variantByProductId.value[product.id]
    if (cached) return cached

    const existingItem = findCartItem(product)
    const existingVariantId = existingItem?.productVariantId || existingItem?.variantId
    if (existingVariantId) {
      variantByProductId.value[product.id] = existingVariantId
      return existingVariantId
    }

    const pending = pendingVariantLookups.get(product.id)
    if (pending) return pending

    const lookup = (async () => {
      try {
        const detail = await api.get<ProductDetailDto>(`/api/v1/storefront/catalog/products/${product.slug}`)
        const variantId =
          detail.variants?.find((v) => v.isAvailable)?.id ||
          detail.variants?.[0]?.id ||
          null
        if (variantId) {
          variantByProductId.value[product.id] = variantId
        }
        return variantId
      } finally {
        pendingVariantLookups.delete(product.id)
      }
    })()

    pendingVariantLookups.set(product.id, lookup)
    return lookup
  }

  return {
    cart,
    guestIdCookie,
    isLoading,
    itemsCount,
    subtotal,
    discountAmount,
    finalTotal,
    fetchCart,
    addItem,
    updateQuantity,
    removeItem,
    applyCoupon,
    removeCoupon,
    clearCart,
    findCartItem,
    resolveProductVariantId
  }
})
