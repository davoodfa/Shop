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
      siteName: 'هایپر پروتئین طبیعت',
      siteDescription: 'خرید آنلاین انواع گوشت تازه، مرغ، ماهی، مواد پروتئینی و مایحتاج روز با تضمین کیفیت و ارسال سریع'
    }
  },
  app: {
    head: {
      htmlAttrs: {
        lang: 'fa',
        dir: 'rtl'
      },
      title: 'هایپر پروتئین طبیعت',
      titleTemplate: '%s | هایپر پروتئین طبیعت',
      meta: [
        { charset: 'utf-8' },
        { name: 'viewport', content: 'width=device-width, initial-scale=1' },
        { name: 'description', content: 'هایپر پروتئین طبیعت - خرید آسان گوشت، مرغ، ماهی و مایحتاج روزانه با ارسال سریع و ضمانت تازگی' },
        { property: 'og:site_name', content: 'هایپر پروتئین طبیعت' },
        { property: 'og:locale', content: 'fa_IR' },
        { name: 'theme-color', content: '#16a34a' }
      ],
      link: [
        { rel: 'icon', type: 'image/png', href: '/favicon.png' },
        { rel: 'icon', type: 'image/x-icon', href: '/favicon.ico' },
        {
          rel: 'preload',
          href: '/fonts/estedad/Estedad-VF.woff2',
          as: 'font',
          type: 'font/woff2',
          crossorigin: 'anonymous'
        }
      ]
    }
  },
  routeRules: {
    // Public pages: SWR / ISR cache rules
    '/': { isr: 60 },
    '/products': { isr: 60 },
    '/c/**': { isr: 60 },
    '/p/**': { isr: 60 },
    '/blog': { isr: 60 },
    '/blog/**': { isr: 60 },
    '/page/**': { isr: 300 },
    '/contact': { prerender: true },
    // Personal, Auth and Checkout pages: strict no-cache
    '/cart': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } },
    '/checkout/**': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } },
    '/profile/**': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } },
    '/auth/**': { ssr: true, headers: { 'cache-control': 'no-store, no-cache, must-revalidate, max-age=0' } }
  }
})
