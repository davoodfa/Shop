import type { ProductDetailDto } from '~/types/api'

export interface BreadcrumbItem {
  name: string
  path: string
}

export const useSeo = () => {
  const config = useRuntimeConfig()
  const siteUrl = (config.public.siteUrl as string) || 'http://localhost:3000'
  const siteName = (config.public.siteName as string) || 'فروشگاه اینترنتی'

  const setPageSeo = (options: {
    title: string
    description?: string
    canonicalPath?: string
    image?: string
    type?: 'website' | 'article' | 'product'
    noindex?: boolean
    breadcrumbs?: BreadcrumbItem[]
    product?: ProductDetailDto
  }) => {
    const canonicalUrl = `${siteUrl}${options.canonicalPath || ''}`
    const fullTitle = `${options.title} | ${siteName}`
    const desc = options.description || (config.public.siteDescription as string)
    const imgUrl = options.image?.startsWith('http')
      ? options.image
      : options.image
        ? `${config.public.apiBaseUrl}${options.image}`
        : `${siteUrl}/og-image.jpg`

    useServerSeoMeta({
      title: options.title,
      description: desc,
      robots: options.noindex ? 'noindex, nofollow' : 'index, follow',
      ogTitle: fullTitle,
      ogDescription: desc,
      ogUrl: canonicalUrl,
      ogImage: imgUrl,
      ogType: options.type === 'product' ? 'product' : 'website',
      ogLocale: 'fa_IR',
      twitterCard: 'summary_large_image',
      twitterTitle: fullTitle,
      twitterDescription: desc,
      twitterImage: imgUrl
    })

    const scripts: any[] = []

    // 1. Breadcrumb Schema.org JSON-LD
    if (options.breadcrumbs && options.breadcrumbs.length > 0) {
      scripts.push({
        type: 'application/ld+json',
        innerHTML: JSON.stringify({
          '@context': 'https://schema.org',
          '@type': 'BreadcrumbList',
          'itemListElement': options.breadcrumbs.map((item, index) => ({
            '@type': 'ListItem',
            'position': index + 1,
            'name': item.name,
            'item': `${siteUrl}${item.path}`
          }))
        })
      })
    }

    // 2. Product Schema.org JSON-LD
    if (options.product) {
      const p = options.product
      const mainImg = p.images?.find((img) => img.isMain)?.imageUrl || p.images?.[0]?.imageUrl
      scripts.push({
        type: 'application/ld+json',
        innerHTML: JSON.stringify({
          '@context': 'https://schema.org',
          '@type': 'Product',
          'name': p.name,
          'image': mainImg ? (mainImg.startsWith('http') ? mainImg : `${config.public.apiBaseUrl}${mainImg}`) : undefined,
          'description': p.shortDescription || p.metaDescription || p.name,
          'sku': p.sku,
          'brand': p.brand ? { '@type': 'Brand', 'name': p.brand.name } : undefined,
          'offers': {
            '@type': 'Offer',
            'url': canonicalUrl,
            'priceCurrency': 'USD',
            'price': p.price,
            'itemCondition': 'https://schema.org/NewCondition',
            'availability': p.isAvailable ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock'
          }
        })
      })
    }

    useHead({
      link: [
        {
          rel: 'canonical',
          href: canonicalUrl
        }
      ],
      script: scripts
    })
  }

  return {
    setPageSeo,
    siteUrl,
    siteName
  }
}
