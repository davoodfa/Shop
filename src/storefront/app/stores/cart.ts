import { defineStore } from 'pinia'
import type { CartDto } from '~/types/api'

export const useCartStore = defineStore('cart', () => {
  const cart = ref<CartDto | null>(null)
  const isLoading = ref(false)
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

  return {
    cart,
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
    clearCart
  }
})
