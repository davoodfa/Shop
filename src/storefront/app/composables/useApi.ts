import type { ApiResponse } from '~/types/api'

export const useApi = () => {
  const config = useRuntimeConfig()
  const tokenCookie = useCookie<string | null>('shop_auth_token', {
    maxAge: 60 * 60 * 24 * 7,
    sameSite: 'lax'
  })
  const refreshTokenCookie = useCookie<string | null>('shop_refresh_token', {
    maxAge: 60 * 60 * 24 * 30,
    sameSite: 'lax'
  })

  const baseUrl = config.public.apiBaseUrl as string

  const request = async <T>(
    endpoint: string,
    options: {
      method?: 'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH'
      body?: any
      params?: Record<string, any>
      headers?: Record<string, string>
      timeout?: number
    } = {}
  ): Promise<T> => {
    const headers: Record<string, string> = {
      'Accept': 'application/json',
      ...(options.headers || {})
    }

    if (tokenCookie.value) {
      headers['Authorization'] = `Bearer ${tokenCookie.value}`
    }

    const url = endpoint.startsWith('http') ? endpoint : `${baseUrl}${endpoint.startsWith('/') ? '' : '/'}${endpoint}`

    try {
      const response = await $fetch<ApiResponse<T>>(url, {
        method: options.method || 'GET',
        body: options.body,
        params: options.params,
        headers,
        timeout: options.timeout ?? 6000
      })

      if (response && typeof response === 'object' && 'isSuccess' in response) {
        if (!response.isSuccess) {
          throw new Error(response.error?.message || 'خطایی در پردازش درخواست رخ داد.')
        }
        return response.data as T
      }

      return response as unknown as T
    } catch (err: any) {
      // Check for 401 Unauthorized
      if (err?.status === 401 && refreshTokenCookie.value) {
        try {
          const refreshRes = await $fetch<ApiResponse<{ accessToken: string; refreshToken: string }>>(
            `${baseUrl}/api/v1/auth/refresh-token`,
            {
              method: 'POST',
              body: { refreshToken: refreshTokenCookie.value }
            }
          )

          if (refreshRes?.isSuccess && refreshRes.data) {
            tokenCookie.value = refreshRes.data.accessToken
            refreshTokenCookie.value = refreshRes.data.refreshToken

            // Retry original request with new token
            headers['Authorization'] = `Bearer ${refreshRes.data.accessToken}`
            const retryRes = await $fetch<ApiResponse<T>>(url, {
              method: options.method || 'GET',
              body: options.body,
              params: options.params,
              headers
            })
            return retryRes.data as T
          }
        } catch {
          // Token refresh failed; clear cookies
          tokenCookie.value = null
          refreshTokenCookie.value = null
        }
      }

      const errorMsg =
        err?.data?.detail ||
        err?.data?.error?.message ||
        err?.data?.title ||
        err?.message ||
        'خطایی در ارتباط با سرور رخ داده است.'

      throw new Error(errorMsg)
    }
  }

  return {
    get: <T>(endpoint: string, params?: Record<string, any>, extra?: { headers?: Record<string, string>; timeout?: number }) =>
      request<T>(endpoint, { method: 'GET', params, headers: extra?.headers, timeout: extra?.timeout }),
    post: <T>(endpoint: string, body?: any, extra?: { headers?: Record<string, string>; timeout?: number }) =>
      request<T>(endpoint, { method: 'POST', body, headers: extra?.headers, timeout: extra?.timeout }),
    put: <T>(endpoint: string, body?: any, extra?: { headers?: Record<string, string>; timeout?: number }) =>
      request<T>(endpoint, { method: 'PUT', body, headers: extra?.headers, timeout: extra?.timeout }),
    delete: <T>(endpoint: string, params?: Record<string, any>, extra?: { headers?: Record<string, string>; timeout?: number }) =>
      request<T>(endpoint, { method: 'DELETE', params, headers: extra?.headers, timeout: extra?.timeout })
  }
}
