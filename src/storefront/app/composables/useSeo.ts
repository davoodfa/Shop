import type { ProductDetailDto, StorefrontArticleDetailDto } from '~/types/api'

export interface BreadcrumbItem {
  name: string
  path: string
}

export const useSeo = () => {
  const config = useRuntimeConfig()
  const { settings, currencyCode } = useStoreSettings()
  const siteUrl = computed(() => settings.value.canonicalDomain || (config.public.siteUrl as string) || 'http://localhost:3000')
  const siteName = computed(() => settings.value.siteTitle || settings.value.storeName || (config.public.siteName as string) || 'فروشگاه اینترنتی')

  const setPageSeo = (options: {
    title: string
    description?: string
    canonicalPath?: string
    image?: string
    type?: 'website' | 'article' | 'product'
    noindex?: boolean
    breadcrumbs?: BreadcrumbItem[]
    product?: ProductDetailDto
    article?: StorefrontArticleDetailDto
  }) => {
    const baseUrl = siteUrl.value
    const brandName = siteName.value
    const canonicalUrl = `${baseUrl}${options.canonicalPath || ''}`
    const fullTitle = !options.title || options.title === brandName
      ? brandName
      : `${options.title} | ${brandName}`
    const desc = options.description || settings.value.metaDescription || (config.public.siteDescription as string)
    const imgUrl = options.image?.startsWith('http')
      ? options.image
      : options.image
        ? `${config.public.apiBaseUrl}${options.image}`
        : `${baseUrl}/og-image.jpg`

    useServerSeoMeta({
      title: options.title,
      description: desc,
      robots: options.noindex ? 'noindex, nofollow' : 'index, follow',
      ogTitle: fullTitle,
      ogDescription: desc,
      ogUrl: canonicalUrl,
      ogImage: imgUrl,
      ogType: options.type === 'product' ? 'product' : options.type === 'article' ? 'article' : 'website',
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
            'item': `${baseUrl}${item.path}`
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
            'priceCurrency': currencyCode.value,
            'price': p.price,
            'itemCondition': 'https://schema.org/NewCondition',
            'availability': p.isAvailable ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock'
          }
        })
      })
    }

    // 3. Article Schema.org JSON-LD
    if (options.article) {
      const art = options.article
      const artImg = art.featuredImageUrl
        ? (art.featuredImageUrl.startsWith('http') ? art.featuredImageUrl : `${config.public.apiBaseUrl}${art.featuredImageUrl}`)
        : `${baseUrl}/og-image.jpg`

      scripts.push({
        type: 'application/ld+json',
        innerHTML: JSON.stringify({
          '@context': 'https://schema.org',
          '@type': 'Article',
          'headline': art.title,
          'description': art.summary || art.metaDescription || art.title,
          'image': [artImg],
          'datePublished': art.publishedAtUtc,
          'dateModified': art.publishedAtUtc,
          'author': {
            '@type': 'Person',
            'name': art.author || brandName
          },
          'publisher': {
            '@type': 'Organization',
            'name': brandName,
            'logo': {
              '@type': 'ImageObject',
              'url': `${baseUrl}/favicon.ico`
            }
          },
          'mainEntityOfPage': {
            '@type': 'WebPage',
            '@id': canonicalUrl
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
