export default defineEventHandler((event) => {
  const config = useRuntimeConfig()
  const siteUrl = (config.public.siteUrl as string) || 'http://localhost:3000'

  const robots = `User-agent: *
Disallow: /cart
Disallow: /checkout
Disallow: /checkout/*
Disallow: /profile
Disallow: /profile/*
Disallow: /auth
Disallow: /auth/*
Disallow: /search?*

Allow: /
Allow: /products
Allow: /c/*
Allow: /p/*
Allow: /blog
Allow: /blog/*
Allow: /page/*
Allow: /contact

Sitemap: ${siteUrl}/sitemap.xml
`

  setHeader(event, 'content-type', 'text/plain; charset=utf-8')
  return robots
})
