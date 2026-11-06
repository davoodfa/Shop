import type { StorefrontRedirectDto } from '~/types/api'

export default defineNuxtRouteMiddleware(async (to) => {
  // Only check redirects for non-api, non-asset, and non-home routes
  if (to.path === '/' || to.path.startsWith('/_nuxt') || to.path.startsWith('/api') || to.path.includes('.')) {
    return
  }

  const api = useApi()

  try {
    const redirect = await api.get<StorefrontRedirectDto>(
      '/api/v1/storefront/seo/redirects/resolve',
      { path: to.path },
      { timeout: 1500 }
    )

    if (redirect && redirect.targetPath && redirect.targetPath !== to.path) {
      return navigateTo(redirect.targetPath, {
        redirectCode: redirect.statusCode || 301,
        external: false
      })
    }
  } catch {
    // 404 or no redirect found; continue normal routing
  }
})
