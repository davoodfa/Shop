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

const BASE_URL = import.meta.env.VITE_API_BASE_URL || ''

export const api = {
  async request<T>(
    endpoint: string,
    options: {
      method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
      body?: any
      params?: Record<string, any>
      isFormData?: boolean
    } = {}
  ): Promise<T> {
    const token = localStorage.getItem('admin_token')
    const headers: Record<string, string> = {
      'Accept': 'application/json'
    }

    if (!options.isFormData) {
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
        body: options.isFormData ? options.body : (options.body ? JSON.stringify(options.body) : undefined)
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

      const data = await response.json()

      if (data && typeof data === 'object' && 'isSuccess' in data) {
        if (!data.isSuccess) {
          const msg = data.error?.message || 'خطایی در اجرای عملیات رخ داد.'
          notify(msg, 'error')
          throw new Error(msg)
        }
        return data.data as T
      }

      if (!response.ok) {
        const errorMsg = data?.detail || data?.title || 'خطای سرور'
        notify(errorMsg, 'error')
        throw new Error(errorMsg)
      }

      return data as T
    } catch (err: any) {
      if (err.message !== 'دسترسی غیرمجاز (۴۰۳)') {
        // notify(err.message, 'error')
      }
      throw err
    }
  },

  get<T>(endpoint: string, params?: Record<string, any>) {
    return this.request<T>(endpoint, { method: 'GET', params })
  },

  post<T>(endpoint: string, body?: any, isFormData: boolean = false) {
    return this.request<T>(endpoint, { method: 'POST', body, isFormData })
  },

  put<T>(endpoint: string, body?: any) {
    return this.request<T>(endpoint, { method: 'PUT', body })
  },

  delete<T>(endpoint: string, params?: Record<string, any>) {
    return this.request<T>(endpoint, { method: 'DELETE', params })
  }
}
