import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { api, notify } from '@/services/api'

export interface CurrentUser {
  id: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
  permissions: string[]
}

export const useAuthStore = defineStore('admin-auth', () => {
  const token = ref<string | null>(localStorage.getItem('admin_token'))
  const user = ref<CurrentUser | null>(
    localStorage.getItem('admin_user') ? JSON.parse(localStorage.getItem('admin_user')!) : null
  )

  const isAuthenticated = computed(() => !!token.value && !!user.value)

  const isSuperAdmin = computed(() => user.value?.roles.includes('SuperAdmin') ?? false)

  const hasRole = (role: string) => {
    if (isSuperAdmin.value) return true
    return user.value?.roles.includes(role) ?? false
  }

  const hasPermission = (permission: string) => {
    if (isSuperAdmin.value) return true
    return user.value?.permissions.includes(permission) ?? false
  }

  const setAuth = (authToken: string, currentUser: CurrentUser) => {
    token.value = authToken
    user.value = currentUser
    localStorage.setItem('admin_token', authToken)
    localStorage.setItem('admin_user', JSON.stringify(currentUser))
  }

  const clearAuth = () => {
    token.value = null
    user.value = null
    localStorage.removeItem('admin_token')
    localStorage.removeItem('admin_user')
  }

  const login = async (email: string, password: string) => {
    const res = await api.post<{ accessToken: string; refreshToken: string; user: CurrentUser }>('/api/v1/auth/login', {
      email,
      password
    })

    // Verify user is not a regular customer
    const isStaff = res.user.roles.some((r) => r !== 'Customer')
    if (!isStaff) {
      notify('شما اجازه ورود به پنل مدیریت را ندارید.', 'error')
      throw new Error('کاربر عادی مجاز به ورود به پنل مدیریت نمی‌باشد.')
    }

    setAuth(res.accessToken, res.user)
    notify(`خوش آمدید، ${res.user.firstName}!`, 'success')
    return res
  }

  const logout = async () => {
    try {
      // Clear token
    } finally {
      clearAuth()
      window.location.href = '/login'
    }
  }

  const refreshUser = async () => {
    if (!token.value) return null
    try {
      const u = await api.get<CurrentUser>('/api/v1/auth/me')
      user.value = u
      localStorage.setItem('admin_user', JSON.stringify(u))
      return u
    } catch {
      clearAuth()
      return null
    }
  }

  return {
    token,
    user,
    isAuthenticated,
    isSuperAdmin,
    hasRole,
    hasPermission,
    login,
    logout,
    refreshUser
  }
})
