export interface PublicStoreSettings {
  storeName: string
  description?: string | null
  logoUrl?: string | null
  faviconUrl?: string | null
  contactPhone?: string | null
  contactEmail?: string | null
  address?: string | null
  domain?: string | null
  currency: string
  displayCurrencyUnit: string
  vatRatePercentage: number
  pricesIncludeVat: boolean
  heroTitle?: string | null
  heroSubtitle?: string | null
  heroBannerUrl?: string | null
  siteTitle?: string | null
  metaDescription?: string | null
  defaultKeywords?: string | null
  canonicalDomain?: string | null
  isStorePublished: boolean
  topAnnouncementText?: string | null
  productDeliveryText?: string | null
}

const DEFAULT_SETTINGS: PublicStoreSettings = {
  storeName: 'فروشگاه اینترنتی',
  description: 'خرید آنلاین با تضمین کیفیت و ارسال سریع',
  logoUrl: '/images/logo.png',
  faviconUrl: '/favicon.png',
  contactPhone: '021-88889999',
  contactEmail: 'support@shop.local',
  address: 'تهران، خیابان ولیعصر، برج فناوری، طبقه ۴',
  domain: null,
  currency: 'TOMAN',
  displayCurrencyUnit: 'تومان',
  vatRatePercentage: 0,
  pricesIncludeVat: true,
  heroTitle: null,
  heroSubtitle: null,
  heroBannerUrl: null,
  siteTitle: 'فروشگاه اینترنتی',
  metaDescription: 'خرید آنلاین انواع محصولات با بهترین قیمت و ارسال سریع',
  defaultKeywords: null,
  canonicalDomain: null,
  isStorePublished: false,
  topAnnouncementText: 'تحویل اکسپرس سوپرمارکتی زیر ۲ ساعت | تضمین ۱۰۰٪ طراوت و کیفیت مواد غذایی',
  productDeliveryText: 'ارسال اکسپرس زیر ۲ ساعت با حفظ کامل زنجیره سرمایش و تازگی کالا'
}

export const useStoreSettings = () => {
  const api = useApi()
  const config = useRuntimeConfig()
  const settings = useState<PublicStoreSettings>('public-store-settings', () => ({ ...DEFAULT_SETTINGS }))

  const loadStoreSettings = async () => {
    try {
      const data = await api.get<PublicStoreSettings>('/api/v1/storefront/settings')
      if (data) {
        settings.value = {
          ...DEFAULT_SETTINGS,
          ...data
        }
      }
    } catch {
      // Fallback safely to defaults if API is unreachable during build/prerender
    }
    return settings.value
  }

  const currencyUnit = computed(() => {
    if (settings.value.displayCurrencyUnit) return settings.value.displayCurrencyUnit
    return settings.value.currency === 'IRR' ? 'ریال' : 'تومان'
  })

  const currencyCode = computed(() => {
    return settings.value.currency === 'IRR' ? 'IRR' : 'IRT'
  })

  const resolveAssetUrl = (url?: string | null, fallback = '/images/logo.png') => {
    if (!url) return fallback
    if (url.startsWith('http://') || url.startsWith('https://')) return url
    if (url.startsWith('/uploads/')) return `${config.public.apiBaseUrl}${url}`
    return url
  }

  const storeName = computed(() => settings.value.storeName?.trim() || 'فروشگاه اینترنتی')

  const formatStoreText = (text?: string | null) => {
    if (!text) return ''
    const name = storeName.value
    return text
      .replace(/سوپرمارکت آنلاین تازه‌چین/g, name)
      .replace(/سوپرمارکت اینترنتی تازه‌چین/g, name)
      .replace(/فروشگاه اینترنتی تازه‌چین/g, name)
      .replace(/سوپرمارکت تازه‌چین/g, name)
      .replace(/سوپرمارکت تازهچین/g, name)
      .replace(/فروشگاه تازه‌چین/g, name)
      .replace(/فروشگاه تازهچین/g, name)
      .replace(/تازه‌چین/g, name)
      .replace(/تازهچین/g, name)
  }

  return {
    settings,
    storeName,
    formatStoreText,
    currencyUnit,
    currencyCode,
    loadStoreSettings,
    resolveAssetUrl
  }
}
