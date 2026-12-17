import { defineStore } from 'pinia'
import type { CurrentUserDto, AuthResponseDto, SendOtpResponseDto } from '~/types/api'

export const useAuthStore = defineStore('auth', () => {
  const tokenCookie = useCookie<string | null>('shop_auth_token', {
    maxAge: 60 * 60 * 24 * 7,
    sameSite: 'lax'
  })
  const refreshTokenCookie = useCookie<string | null>('shop_refresh_token', {
    maxAge: 60 * 60 * 24 * 30,
    sameSite: 'lax'
  })
  const userCookie = useCookie<CurrentUserDto | null>('shop_user', {
    maxAge: 60 * 60 * 24 * 7,
    sameSite: 'lax'
  })

  // Plain refs for Pinia state to ensure safe SSR hydration
  const token = ref<string | null>(tokenCookie.value || null)
  const user = ref<CurrentUserDto | null>(userCookie.value || null)

  const isAuthenticated = computed(() => !!token.value)
  const api = useApi()

  const setAuth = (authData: AuthResponseDto) => {
    token.value = authData.accessToken
    user.value = authData.user

    tokenCookie.value = authData.accessToken
    refreshTokenCookie.value = authData.refreshToken
    userCookie.value = authData.user
  }

  const clearAuth = () => {
    token.value = null
    user.value = null

    tokenCookie.value = null
    refreshTokenCookie.value = null
    userCookie.value = null
  }

  const mergeGuestCart = async (guestId: string) => {
    try {
      await api.post('/api/v1/storefront/cart/merge', { guestId })
    } catch {
      // Ignore merge errors - guest cart will be loaded next time anyway
    }
  }

  const sendOtp = async (phoneNumber: string) => {
    return await api.post<SendOtpResponseDto>('/api/v1/auth/send-otp', { phoneNumber })
  }

  const verifyOtp = async (phoneNumber: string, code: string) => {
    const res = await api.post<AuthResponseDto>('/api/v1/auth/verify-otp', { phoneNumber, code })
    setAuth(res)
    
    // Merge guest cart after successful authentication
    const cartStore = useCartStore()
    if (cartStore.guestIdCookie.value) {
      await mergeGuestCart(cartStore.guestIdCookie.value)
      await cartStore.fetchCart() // Refresh cart after merge
    }
    return res
  }

  const login = async (email: string, password: string) => {
    const res = await api.post<AuthResponseDto>('/api/v1/auth/login', { email, password })
    setAuth(res)
    
    // Merge guest cart after successful authentication
    const cartStore = useCartStore()
    if (cartStore.guestIdCookie.value) {
      await mergeGuestCart(cartStore.guestIdCookie.value)
      await cartStore.fetchCart() // Refresh cart after merge
    }
    return res
  }

  const register = async (payload: {
    email: string
    password: string
    firstName: string
    lastName: string
    phoneNumber?: string
  }) => {
    const res = await api.post<AuthResponseDto>('/api/v1/auth/register', payload)
    setAuth(res)
    
    // Merge guest cart after successful authentication
    const cartStore = useCartStore()
    if (cartStore.guestIdCookie.value) {
      await mergeGuestCart(cartStore.guestIdCookie.value)
      await cartStore.fetchCart() // Refresh cart after merge
    }
    return res
  }

  const logout = async () => {
    try {
      if (refreshTokenCookie.value) {
        await api.post('/api/v1/auth/logout', { refreshToken: refreshTokenCookie.value })
      }
    } catch {
      // Ignore network errors on logout
    } finally {
      clearAuth()
    }
  }

  const fetchCurrentUser = async () => {
    if (!tokenCookie.value) return null
    try {
      const res = await api.get<CurrentUserDto>('/api/v1/auth/me')
      user.value = res
      userCookie.value = res
      return res
    } catch {
      clearAuth()
      return null
    }
  }

  const updateProfile = async (payload: {
    firstName: string
    lastName: string
    phoneNumber?: string
  }) => {
    const res = await api.put<CurrentUserDto>('/api/v1/auth/me', payload)
    user.value = res
    userCookie.value = res
    return res
  }

  return {
    token,
    user,
    isAuthenticated,
    sendOtp,
    verifyOtp,
    login,
    register,
    logout,
    fetchCurrentUser,
    updateProfile
  }
})
