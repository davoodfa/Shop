import type { StorefrontSitemapItemDto } from '~/types/api'

export default defineEventHandler(async (event) => {
  const config = useRuntimeConfig()
  const siteUrl = (config.public.siteUrl as string) || 'http://localhost:3000'
  const apiBaseUrl = (config.public.apiBaseUrl as string) || 'http://localhost:5000'

  let sitemapItems: Array<{ loc: string; priority: string; changefreq: string; lastmod: string }> = []

  try {
    const res = await $fetch<any>(`${apiBaseUrl}/api/v1/storefront/seo/sitemap`)
    const rawList: StorefrontSitemapItemDto[] = res?.data || res || []

    if (Array.isArray(rawList) && rawList.length > 0) {
      sitemapItems = rawList.map(item => ({
        loc: item.url,
        priority: Number(item.priority || 0.8).toFixed(1),
        changefreq: item.changeFrequency || 'weekly',
        lastmod: item.lastModifiedUtc ? new Date(item.lastModifiedUtc).toISOString().split('T')[0] : new Date().toISOString().split('T')[0]
      }))
    }
  } catch {
    // If backend is unavailable during build, continue with default static URLs
  }

  if (sitemapItems.length === 0) {
    const today = new Date().toISOString().split('T')[0]
    sitemapItems = [
      { loc: '/', priority: '1.0', changefreq: 'daily', lastmod: today },
      { loc: '/products', priority: '0.9', changefreq: 'daily', lastmod: today },
      { loc: '/blog', priority: '0.8', changefreq: 'daily', lastmod: today },
      { loc: '/contact', priority: '0.6', changefreq: 'monthly', lastmod: today },
      { loc: '/page/about-us', priority: '0.5', changefreq: 'monthly', lastmod: today },
      { loc: '/page/privacy-policy', priority: '0.4', changefreq: 'monthly', lastmod: today },
      { loc: '/page/terms', priority: '0.4', changefreq: 'monthly', lastmod: today },
      { loc: '/page/faq', priority: '0.6', changefreq: 'weekly', lastmod: today }
    ]
  }

  // Construct XML
  const xml = `<?xml version="1.0" encoding="UTF-8"?>
<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
${sitemapItems
  .map(item => {
    const fullLoc = item.loc.startsWith('http') ? item.loc : `${siteUrl}${item.loc.startsWith('/') ? item.loc : '/' + item.loc}`
    return `  <url>
    <loc>${fullLoc}</loc>
    <lastmod>${item.lastmod}</lastmod>
    <changefreq>${item.changefreq}</changefreq>
    <priority>${item.priority}</priority>
  </url>`
  })
  .join('\n')}
</urlset>`

  setHeader(event, 'Content-Type', 'application/xml; charset=utf-8')
  setHeader(event, 'Cache-Control', 'public, max-age=3600, s-maxage=3600')
  return xml
})
