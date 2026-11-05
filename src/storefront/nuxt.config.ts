// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  compatibilityDate: '2024-11-01',
  future: {
    compatibilityVersion: 4,
  },
  ssr: true,
  modules: [
    '@pinia/nuxt',
    '@nuxtjs/tailwindcss'
  ],
  css: [
    '~/assets/css/main.css'
  ],
  runtimeConfig: {
    public: {
      apiBaseUrl: process.env.NUXT_PUBLIC_API_BASE_URL || 'http://localhost:5000',
      siteUrl: process.env.NUXT_PUBLIC_SITE_URL || 'http://localhost:3000',
      siteName: 'فروشگاه اینترنتی مدرن',
      siteDescription: 'پلتفرم جامع خرید آنلاین انواع کالای اصل با ارسال سریع، ضمانت اصالت و بهترین قیمت'
    }
  },
  app: {
    head: {
      htmlAttrs: {
        lang: 'fa',
        dir: 'rtl'
      },
      title: 'فروشگاه اینترنتی',
      titleTemplate: '%s | فروشگاه اینترنتی',
      meta: [
        { charset: 'utf-8' },
        { name: 'viewport', content: 'width=device-width, initial-scale=1' },
        { name: 'description', content: 'خرید اینترنتی انواع کالا با بهترین قیمت و ارسال سریع' },
        { property: 'og:site_name', content: 'فروشگاه اینترنتی' },
        { property: 'og:locale', content: 'fa_IR' },
        { name: 'theme-color', content: '#2563eb' }
      ],
      link: [
        { rel: 'icon', type: 'image/x-icon', href: '/favicon.ico' }
      ]
    }
  },
  routeRules: {
    // Public pages: SWR / ISR cache rules
    '/': { isr: 60 },
    '/products': { isr: 60 },
    '/c/**': { isr: 60 },
    '/p/**': { isr: 60 },
    '/page/**': { isr: 300 },
    '/contact': { prerender: true },
    // Personal, Auth and Checkout pages: strict no-cache
    '/cart': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } },
    '/checkout/**': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } },
    '/profile/**': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } },
    '/auth/**': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } }
  }
})
