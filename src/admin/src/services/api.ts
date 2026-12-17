import { ref } from 'vue'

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

// Global Notification State
export const snackbar = ref({
  show: false,
  text: '',
  color: 'success',
  timeout: 4000
})

export const notify = (text: string, color: 'success' | 'error' | 'info' | 'warning' = 'success') => {
  snackbar.value = {
    show: true,
    text,
    color,
    timeout: 4000
  }
}

const BASE_URL = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/+$/, '')

/**
 * Resolves relative backend upload paths (e.g. `/uploads/...`) against `VITE_API_BASE_URL`
 * while preserving full URLs, data/blob URIs, and local static assets.
 */
export function resolveAssetUrl(url?: string | null, fallback = ''): string {
  if (!url) return fallback
  const trimmed = url.trim()
  if (!trimmed) return fallback
  if (/^(https?:|data:|blob:)/i.test(trimmed)) return trimmed
  if (trimmed.startsWith('/uploads/')) return `${BASE_URL}${trimmed}`
  if (trimmed.startsWith('uploads/')) return `${BASE_URL}/${trimmed}`
  return trimmed
}

export const api = {
  async request<T>(
    endpoint: string,
    options: {
      method?: 'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH'
      body?: any
      params?: Record<string, any>
      isFormData?: boolean
    } = {}
  ): Promise<T> {
    const isFormData = Boolean(options.isFormData || (typeof FormData !== 'undefined' && options.body instanceof FormData))
    const token = localStorage.getItem('admin_token')
    const headers: Record<string, string> = {
      'Accept': 'application/json'
    }

    if (!isFormData) {
      headers['Content-Type'] = 'application/json'
    }

    if (token) {
      headers['Authorization'] = `Bearer ${token}`
    }

    let url = endpoint.startsWith('http') ? endpoint : `${BASE_URL}${endpoint.startsWith('/') ? '' : '/'}${endpoint}`

    if (options.params) {
      const queryParams = new URLSearchParams()
      for (const [key, value] of Object.entries(options.params)) {
        if (value !== undefined && value !== null && value !== '') {
          queryParams.append(key, String(value))
        }
      }
      const qs = queryParams.toString()
      if (qs) {
        url += (url.includes('?') ? '&' : '?') + qs
      }
    }

    try {
      const response = await fetch(url, {
        method: options.method || 'GET',
        headers,
        body: isFormData ? options.body : (options.body ? JSON.stringify(options.body) : undefined)
      })

      if (response.status === 401) {
        localStorage.removeItem('admin_token')
        localStorage.removeItem('admin_user')
        window.location.href = '/login'
        throw new Error('نشست شما منقضی شده است. لطفاً مجدداً وارد شوید.')
      }

      if (response.status === 403) {
        notify('شما مجوز دسترسی به این بخش یا عملیات را ندارید.', 'error')
        throw new Error('دسترسی غیرمجاز (۴۰۳)')
      }

      let data: any = null
      const contentType = response.headers.get('content-type')
      if (contentType && (contentType.includes('application/json') || contentType.includes('+json'))) {
        try {
          data = await response.json()
        } catch {
          data = null
        }
      } else {
        try {
          const text = await response.text()
          if (text && text.trim().startsWith('{')) {
            try {
              data = JSON.parse(text)
            } catch {
              data = text
            }
          } else {
            data = text
          }
        } catch {
          data = null
        }
      }

      if (data && typeof data === 'object' && 'isSuccess' in data) {
        if (!data.isSuccess) {
          const msg = data.error?.message || data.message || 'خطایی در اجرای عملیات رخ داد.'
          throw new Error(msg)
        }
        return data.data as T
      }

      if (!response.ok) {
        let errorMsg = 'خطای سرور'
        if (data) {
          if (typeof data === 'string' && data.trim()) {
            errorMsg = data.trim()
          } else if (data.detail) {
            errorMsg = data.detail
          } else if (data.message) {
            errorMsg = data.message
          } else if (data.errors && typeof data.errors === 'object') {
            const firstKey = Object.keys(data.errors)[0]
            const firstErr = firstKey ? data.errors[firstKey] : undefined
            errorMsg = Array.isArray(firstErr) ? firstErr[0] : (firstErr ? String(firstErr) : (data.title || errorMsg))
          } else if (data.title) {
            errorMsg = data.title
          }
        }
        throw new Error(errorMsg)
      }

      return data as T
    } catch (err: any) {
      throw err
    }
  },

  get<T>(endpoint: string, params?: Record<string, any>) {
    return this.request<T>(endpoint, { method: 'GET', params })
  },

  post<T>(endpoint: string, body?: any, isFormData?: boolean) {
    return this.request<T>(endpoint, { method: 'POST', body, isFormData })
  },

  put<T>(endpoint: string, body?: any) {
    return this.request<T>(endpoint, { method: 'PUT', body })
  },

  patch<T>(endpoint: string, body?: any) {
    return this.request<T>(endpoint, { method: 'PATCH', body })
  },

  delete<T>(endpoint: string, params?: Record<string, any>) {
    return this.request<T>(endpoint, { method: 'DELETE', params })
  }
}
