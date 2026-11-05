import type { CategoryTreeDto, PagedList, ProductSummaryDto } from '~/types/api'

export default defineEventHandler(async (event) => {
  const config = useRuntimeConfig()
  const siteUrl = (config.public.siteUrl as string) || 'http://localhost:3000'
  const apiBaseUrl = (config.public.apiBaseUrl as string) || 'http://localhost:5000'

  const staticUrls = [
    { loc: '/', priority: '1.0', changefreq: 'daily' },
    { loc: '/products', priority: '0.9', changefreq: 'daily' },
    { loc: '/contact', priority: '0.6', changefreq: 'monthly' },
    { loc: '/page/about-us', priority: '0.5', changefreq: 'monthly' },
    { loc: '/page/privacy-policy', priority: '0.4', changefreq: 'monthly' },
    { loc: '/page/terms', priority: '0.4', changefreq: 'monthly' },
    { loc: '/page/faq', priority: '0.6', changefreq: 'weekly' }
  ]

  let categoryUrls: Array<{ loc: string; priority: string; changefreq: string }> = []
  let productUrls: Array<{ loc: string; priority: string; changefreq: string }> = []

  try {
    const categories = await $fetch<any>(`${apiBaseUrl}/api/v1/storefront/catalog/categories`)
    const catList = categories?.data || categories || []
    const extractCats = (list: any[]) => {
      for (const c of list) {
        if (c.slug) {
          categoryUrls.push({
            loc: `/c/${c.slug}`,
            priority: '0.8',
            changefreq: 'weekly'
          })
        }
        if (c.children?.length) extractCats(c.children)
      }
    }
    if (Array.isArray(catList)) extractCats(catList)
  } catch {
    // If backend is unavailable during build, continue with static URLs
  }

  try {
    const productsRes = await $fetch<any>(`${apiBaseUrl}/api/v1/storefront/catalog/products?pageSize=100`)
    const items = productsRes?.data?.items || productsRes?.items || []
    if (Array.isArray(items)) {
      for (const p of items) {
        if (p.slug) {
          productUrls.push({
            loc: `/p/${p.slug}`,
            priority: '0.8',
            changefreq: 'daily'
          })
        }
      }
    }
  } catch {
    // If backend is unavailable during build, continue with available URLs
  }

  const allUrls = [...staticUrls, ...categoryUrls, ...productUrls]
  const today = new Date().toISOString().split('T')[0]

  const sitemapXml = `<?xml version="1.0" encoding="UTF-8"?>
<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
${allUrls
  .map(
    (u) => `  <url>
    <loc>${siteUrl}${u.loc}</loc>
    <lastmod>${today}</lastmod>
    <changefreq>${u.changefreq}</changefreq>
    <priority>${u.priority}</priority>
  </url>`
  )
  .join('\n')}
</urlset>`

  setHeader(event, 'content-type', 'application/xml; charset=utf-8')
  return sitemapXml
})
