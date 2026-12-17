<script setup lang="ts">
import type {
  CategoryTreeDto,
  PagedList,
  ProductSummaryDto,
  StorefrontBannerDto,
  BrandSummaryDto,
  StorefrontHomeSectionDto,
  StorefrontArticleSummaryDto
} from '~/types/api'

const api = useApi()
const { setPageSeo } = useSeo()
const { settings, storeName, formatStoreText, resolveAssetUrl } = useStoreSettings()

// Dynamic SEO setup from store settings
setPageSeo({
  title: settings.value.siteTitle || settings.value.storeName || 'فروشگاه اینترنتی',
  description: settings.value.metaDescription || settings.value.description || 'خرید آنلاین انواع محصولات با بهترین قیمت و ارسال سریع',
  canonicalPath: '/',
  type: 'website'
})

// Fetch all home data with full SSR
const { data: homeData, pending } = await useAsyncData('home-data', async () => {
  const [categories, newestProducts, specialProducts, brands, heroBanners, midBanners, homeSections, articlesRes] = await Promise.all([
    api.get<CategoryTreeDto[]>('/api/v1/storefront/catalog/categories').catch(() => []),
    api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
      pageSize: 8,
      sortBy: 'newest'
    }).catch(() => ({ items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false })),
    api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
      pageSize: 8,
      sortBy: 'price-desc'
    }).catch(() => ({ items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false })),
    api.get<BrandSummaryDto[]>('/api/v1/storefront/catalog/brands').catch(() => []),
    api.get<StorefrontBannerDto[]>('/api/v1/storefront/cms/banners', { slot: 'HomeHero', lang: 'fa' }).catch(() => []),
    api.get<StorefrontBannerDto[]>('/api/v1/storefront/cms/banners', { slot: 'HomeMid', lang: 'fa' }).catch(() => []),
    api.get<StorefrontHomeSectionDto[]>('/api/v1/storefront/cms/home-layout', { lang: 'fa' }).catch(() => []),
    api.get<PagedList<StorefrontArticleSummaryDto>>('/api/v1/storefront/cms/articles', { pageSize: 8, sortBy: 'newest' }).catch(() => ({ items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false }))
  ])

  return {
    categories: categories || [],
    newestProducts: newestProducts.items || [],
    specialProducts: specialProducts.items || [],
    brands: brands || [],
    heroBanners: heroBanners || [],
    midBanners: midBanners || [],
    homeSections: homeSections || [],
    articles: articlesRes?.items || []
  }
})

// Active Hero Slide & Autoplay
const currentHeroIdx = ref(0)
const isHeroPaused = ref(false)
let heroTimer: ReturnType<typeof setInterval> | null = null

const heroBanners = computed(() => {
  if (homeData.value?.heroBanners && homeData.value.heroBanners.length > 0) {
    return homeData.value.heroBanners
  }
  if (settings.value.heroTitle) {
    return [
      {
        id: 'configured-hero-1',
        title: settings.value.heroTitle,
        subtitle: settings.value.heroSubtitle || settings.value.description || '',
        imageUrl: settings.value.heroBannerUrl || '/uploads/banners/banner-hero-fresh.webp',
        linkUrl: '/products'
      }
    ]
  }
  return [
    {
      id: 'default-hero-1',
      title: 'طراوت و تازگی مواد غذایی، هر روز در خانه شما',
      subtitle: 'ارسال اکسپرس زیر ۲ ساعت با بسته‌بندی بهداشتی و حفظ زنجیره سرمایش',
      imageUrl: '/uploads/banners/banner-hero-fresh.webp',
      linkUrl: '/products'
    },
    {
      id: 'default-hero-2',
      title: `جشنواره تخفیف‌های پروتئین و لبنیات ${storeName.value}`,
      subtitle: 'تا ۳۰٪ تخفیف روی منتخب محصولات کاله، میهن، پگاه و گوشت تازه کشتار روز',
      imageUrl: '/uploads/banners/banner-hero-discount.webp',
      linkUrl: '/c/dairy-and-eggs'
    }
  ]
})

const activeHero = computed(() => heroBanners.value[currentHeroIdx.value] || heroBanners.value[0])

const nextHero = () => {
  if (heroBanners.value.length > 1) {
    currentHeroIdx.value = (currentHeroIdx.value + 1) % heroBanners.value.length
  }
}

const prevHero = () => {
  if (heroBanners.value.length > 1) {
    currentHeroIdx.value = (currentHeroIdx.value - 1 + heroBanners.value.length) % heroBanners.value.length
  }
}

const startHeroAutoplay = () => {
  stopHeroAutoplay()
  if (heroBanners.value.length > 1) {
    heroTimer = setInterval(() => {
      if (!isHeroPaused.value) {
        nextHero()
      }
    }, 5500)
  }
}

const stopHeroAutoplay = () => {
  if (heroTimer) {
    clearInterval(heroTimer)
    heroTimer = null
  }
}

onMounted(() => {
  startHeroAutoplay()
})

onUnmounted(() => {
  stopHeroAutoplay()
})

const { resolveImage } = useMediaUrl()

// Promotional Mid Banners
const midBanners = computed(() => {
  if (homeData.value?.midBanners && homeData.value.midBanners.length > 0) {
    return homeData.value.midBanners
  }
  return [
    {
      id: 'default-mid-1',
      title: 'میوه و سبزیجات تازه دستچین باغات مازندران و دماوند',
      subtitle: 'تضمین ۱۰۰٪ تازگی',
      imageUrl: '/uploads/banners/banner-mid-fruits.webp',
      linkUrl: '/c/fresh-fruits'
    },
    {
      id: 'default-mid-2',
      title: 'خرید آسان خواربار، برنج طارم، روغن و پاستا',
      subtitle: 'قیمت عمده مصرف‌کننده',
      imageUrl: '/uploads/banners/banner-mid-pantry.webp',
      linkUrl: '/c/rice-and-grains'
    }
  ]
})

// Safe JSON parser helper for section configs
const parseSecConfig = (configJson: string | undefined) => {
  if (!configJson) return {}
  try {
    return JSON.parse(configJson)
  } catch {
    return {}
  }
}

// Fallback Default Sections (Used only if backend homeSections table is unseeded)
const defaultSections = computed<StorefrontHomeSectionDto[]>(() => [
  { id: 'def-1', sectionType: 'HeroSlider', title: 'اسلایدر اصلی', subtitle: 'طراوت و تازگی مواد غذایی، هر روز در خانه شما', configJson: '{}', displayOrder: 1 },
  { id: 'def-2', sectionType: 'FeaturesGrid', title: 'مزایای فروشگاه', subtitle: `چهار ویژگی برجسته ${storeName.value}`, configJson: '{}', displayOrder: 2 },
  { id: 'def-3', sectionType: 'FeaturedCategories', title: `دسته‌بندی‌های ${storeName.value}`, subtitle: 'انتخاب و دسترسی سریع به گروه‌های مواد غذایی و مایحتاج روزمره', configJson: '{}', displayOrder: 3 },
  { id: 'def-4', sectionType: 'ProductCarousel', title: `پیشنهادهای شگفت‌انگیز ${storeName.value}`, subtitle: 'تخفیف‌های ویژه روی کالاهای مصرفی، لبنیات و پروتئین روز', configJson: '{"source":"discounted","limit":8}', displayOrder: 4 },
  { id: 'def-5', sectionType: 'BannerGrid', title: 'بنرهای میانی تبلیغاتی', subtitle: 'بنرهای اطلاع‌رسانی ارسال و شگفت‌انگیزها', configJson: '{"slot":"HomeMid"}', displayOrder: 5 },
  { id: 'def-6', sectionType: 'BrandsGrid', title: 'برندهای معتبر و اصیل بازار ایران', subtitle: 'تضمین اصالت و بهترین تاریخ مصرف محصولات از کارخانجات برتر', configJson: '{}', displayOrder: 6 },
  { id: 'def-7', sectionType: 'Magazine', title: `خواندنی‌ها و راهنماهای ${storeName.value}`, subtitle: 'مجله سبک زندگی و سلامت • راهنمای خرید هوشمندانه', configJson: '{"limit":4,"mode":"latest","category":"","layout":"grid","badgeText":"مجله سبک زندگی و سلامت"}', displayOrder: 7 },
  { id: 'def-8', sectionType: 'ColdChain', title: 'سفارش شما چگونه خنک و تازه به دستتان می‌رسد؟', subtitle: 'ناوگان یخچال‌دار و زنجیره سرمایش', configJson: '{"description":"تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی در بسته‌بندی‌های ایزوله حرارتی با یخ خشک اختصاصی و با خودروهای مجهز به یخچال حمل می‌شوند تا تازگی محصول همانند لحظه خروج از خط تولید حفظ شود.","badgeText":"ناوگان یخچال‌دار و زنجیره سرمایش","ctaText":"شروع خرید سوپرمارکتی","ctaUrl":"/products","bgStyle":"dark"}', displayOrder: 8 }
])

// Ordered active sections driven strictly by CMS database
const activeSections = computed(() => {
  if (homeData.value?.homeSections && homeData.value.homeSections.length > 0) {
    const sorted = [...homeData.value.homeSections].sort((a, b) => a.displayOrder - b.displayOrder)
    const singletonTypes = new Set(['HeroSlider', 'FeaturesGrid', 'FeaturedCategories', 'BrandsGrid', 'Magazine', 'ColdChain'])
    const seen = new Set<string>()
    const list = sorted.filter((sec) => {
      if (singletonTypes.has(sec.sectionType)) {
        if (seen.has(sec.sectionType)) return false
        seen.add(sec.sectionType)
      }
      return true
    })
    // If BrandsGrid is not explicitly in homeSections list, ensure brands are shown after products or banners
    const hasBrands = list.some(s => s.sectionType === 'BrandsGrid')
    if (!hasBrands && homeData.value?.brands && homeData.value.brands.length > 0) {
      list.push({
        id: 'dyn-brands',
        sectionType: 'BrandsGrid',
        title: 'برندهای معتبر و اصیل بازار ایران',
        subtitle: 'تضمین اصالت و بهترین تاریخ مصرف محصولات از کارخانجات برتر',
        configJson: '{}',
        displayOrder: 6.5
      })
      list.sort((a, b) => a.displayOrder - b.displayOrder)
    }
    return list
  }
  return defaultSections.value
})

// Articles computed for Magazine Section
const getSectionArticles = (config: any) => {
  const list = homeData.value?.articles || []
  const limit = Number(config?.limit) || 4
  if (config?.category) {
    return list.filter(a => a.category === config.category).slice(0, limit)
  }
  return list.slice(0, limit)
}
</script>

<template>
  <div class="space-y-10 sm:space-y-14 md:space-y-16 pb-16">
    <!-- Dynamic Sections Loop -->
    <template v-for="sec in activeSections" :key="sec.id || sec.sectionType">
      <!-- 1. Hero Slider Section -->
      <section
        v-if="sec.sectionType === 'HeroSlider'"
        class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 pt-3 sm:pt-6"
        @mouseenter="isHeroPaused = true"
        @mouseleave="isHeroPaused = false"
      >
        <div class="relative rounded-2xl sm:rounded-3xl overflow-hidden shadow-xl border border-slate-200/60 min-h-[340px] sm:min-h-[440px] flex items-center bg-slate-900 group">
          <!-- Background Hero Image -->
          <img
            :src="activeHero?.imageUrl || '/uploads/banners/banner-hero-fresh.webp'"
            :alt="formatStoreText(activeHero?.title) || storeName"
            width="1920"
            height="800"
            fetchpriority="high"
            loading="eager"
            decoding="async"
            class="absolute inset-0 w-full h-full object-cover object-center filter brightness-[0.72] sm:brightness-[0.78] transition-all duration-700"
          />

          <!-- Gradient Dark Overlay for RTL Reading -->
          <div class="absolute inset-0 bg-gradient-to-t sm:bg-gradient-to-l from-slate-950/95 via-slate-950/75 sm:via-slate-900/65 to-slate-900/40 sm:to-transparent"></div>

          <!-- Banner Content -->
          <div class="relative z-10 max-w-2xl px-5 sm:px-12 py-8 sm:py-12 space-y-3.5 sm:space-y-4">
            <div class="inline-flex items-center gap-2 px-3 py-1.5 bg-primary-600/90 backdrop-blur-md rounded-full text-xs font-bold text-white shadow-sm">
              <span class="w-2 h-2 rounded-full bg-accent-400 animate-pulse"></span>
              <span>{{ activeHero?.subtitle || sec.subtitle || 'تحویل سریع زیر ۲ ساعت' }}</span>
            </div>

            <h1 class="text-xl sm:text-3xl md:text-5xl font-black text-white leading-tight tracking-tight drop-shadow-md">
              {{ activeHero?.title || sec.title || 'طراوت و تازگی مواد غذایی، هر روز در خانه شما' }}
            </h1>

            <p class="text-slate-200 text-xs sm:text-base leading-relaxed line-clamp-2 max-w-xl">
              دستچین روز از بهترین باغات و مزارع کشور با تضمین ۱۰۰٪ کیفیت و ارسال اکسپرس درب واحد با ناوگان مجهز {{ storeName }}.
            </p>

            <div class="pt-2 sm:pt-3 flex flex-wrap items-center gap-2.5 sm:gap-3">
              <NuxtLink
                :to="activeHero?.linkUrl || '/products'"
                class="px-5 sm:px-6 py-2.5 sm:py-3.5 bg-primary-600 hover:bg-primary-500 active:scale-95 text-white font-bold text-xs sm:text-sm rounded-xl sm:rounded-2xl shadow-lg shadow-primary-950/30 hover:shadow-xl transition-all flex items-center gap-2"
              >
                <span>خرید فوری مایحتاج</span>
                <svg class="w-4 h-4 rtl:rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M9 5l7 7-7 7" />
                </svg>
              </NuxtLink>

              <NuxtLink
                to="/products"
                class="px-4 sm:px-5 py-2.5 sm:py-3.5 bg-white/15 hover:bg-white/25 active:scale-95 text-white font-semibold text-xs sm:text-sm rounded-xl sm:rounded-2xl backdrop-blur-md transition-all"
              >
                مشاهده همه محصولات
              </NuxtLink>
            </div>
          </div>

          <!-- Slide Navigation Arrows (Desktop) -->
          <div v-if="heroBanners.length > 1" class="hidden md:flex items-center justify-between absolute inset-x-4 top-1/2 -translate-y-1/2 z-20 pointer-events-none opacity-0 group-hover:opacity-100 transition-opacity">
            <button
              @click="prevHero"
              class="w-10 h-10 rounded-full bg-slate-900/60 hover:bg-slate-900 text-white backdrop-blur-md flex items-center justify-center transition pointer-events-auto shadow-lg"
              aria-label="اسلاید قبلی"
            >
              <svg class="w-5 h-5 rtl:rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M15 19l-7-7 7-7" />
              </svg>
            </button>
            <button
              @click="nextHero"
              class="w-10 h-10 rounded-full bg-slate-900/60 hover:bg-slate-900 text-white backdrop-blur-md flex items-center justify-center transition pointer-events-auto shadow-lg"
              aria-label="اسلاید بعدی"
            >
              <svg class="w-5 h-5 rtl:rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M9 5l7 7-7 7" />
              </svg>
            </button>
          </div>

          <!-- Slide Controls / Indicators -->
          <div v-if="heroBanners.length > 1" class="absolute bottom-4 left-6 z-20 flex items-center gap-1.5 bg-slate-950/40 px-2.5 py-1.5 rounded-full backdrop-blur-md">
            <button
              v-for="(_, idx) in heroBanners"
              :key="idx"
              @click="currentHeroIdx = idx"
              class="h-2 rounded-full transition-all duration-300"
              :class="currentHeroIdx === idx ? 'w-6 bg-primary-400' : 'w-2 bg-white/50 hover:bg-white'"
              :aria-label="`اسلاید شماره ${idx + 1}`"
            ></button>
          </div>
        </div>
      </section>

      <!-- 2. Features Grid Section (مزایای سوپرمارکت تازه‌چین) -->
      <section v-else-if="sec.sectionType === 'FeaturesGrid'" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div class="grid grid-cols-2 lg:grid-cols-4 gap-3 sm:gap-4">
          <div class="bg-white p-3.5 sm:p-5 rounded-2xl border border-slate-200/80 shadow-sm flex items-center gap-3 sm:gap-3.5 hover:border-primary-300 hover:shadow-md transition">
            <div class="w-10 h-10 sm:w-12 sm:h-12 rounded-xl sm:rounded-2xl bg-primary-50 text-primary-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5 sm:w-6 sm:h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
            <div class="min-w-0">
              <h4 class="text-xs sm:text-sm font-bold text-slate-900 truncate">ارسال زیر ۲ ساعت</h4>
              <p class="text-[11px] sm:text-xs text-slate-500 mt-0.5 truncate sm:whitespace-normal">تحویل فوری درب منزل</p>
            </div>
          </div>

          <div class="bg-white p-3.5 sm:p-5 rounded-2xl border border-slate-200/80 shadow-sm flex items-center gap-3 sm:gap-3.5 hover:border-primary-300 hover:shadow-md transition">
            <div class="w-10 h-10 sm:w-12 sm:h-12 rounded-xl sm:rounded-2xl bg-emerald-50 text-emerald-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5 sm:w-6 sm:h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
              </svg>
            </div>
            <div class="min-w-0">
              <h4 class="text-xs sm:text-sm font-bold text-slate-900 truncate">تضمین ۱۰۰٪ تازگی</h4>
              <p class="text-[11px] sm:text-xs text-slate-500 mt-0.5 truncate sm:whitespace-normal">دستچین روز باغات</p>
            </div>
          </div>

          <div class="bg-white p-3.5 sm:p-5 rounded-2xl border border-slate-200/80 shadow-sm flex items-center gap-3 sm:gap-3.5 hover:border-primary-300 hover:shadow-md transition">
            <div class="w-10 h-10 sm:w-12 sm:h-12 rounded-xl sm:rounded-2xl bg-blue-50 text-blue-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5 sm:w-6 sm:h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 2v20m10-10H2m17.07-7.07l-14.14 14.14m0-14.14l14.14 14.14" />
              </svg>
            </div>
            <div class="min-w-0">
              <h4 class="text-xs sm:text-sm font-bold text-slate-900 truncate">زنجیره سرمایش</h4>
              <p class="text-[11px] sm:text-xs text-slate-500 mt-0.5 truncate sm:whitespace-normal">خودروهای یخچال‌دار</p>
            </div>
          </div>

          <div class="bg-white p-3.5 sm:p-5 rounded-2xl border border-slate-200/80 shadow-sm flex items-center gap-3 sm:gap-3.5 hover:border-primary-300 hover:shadow-md transition">
            <div class="w-10 h-10 sm:w-12 sm:h-12 rounded-xl sm:rounded-2xl bg-amber-50 text-amber-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5 sm:w-6 sm:h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
              </svg>
            </div>
            <div class="min-w-0">
              <h4 class="text-xs sm:text-sm font-bold text-slate-900 truncate">ضمانت بازگشت</h4>
              <p class="text-[11px] sm:text-xs text-slate-500 mt-0.5 truncate sm:whitespace-normal">مرجوعی بدون قید و شرط</p>
            </div>
          </div>
        </div>
      </section>

      <!-- 3. Featured Categories Grid -->
      <section v-else-if="sec.sectionType === 'FeaturedCategories' && homeData?.categories && homeData.categories.length > 0" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div class="flex items-center justify-between mb-5 sm:mb-6">
          <div>
            <h2 class="text-lg sm:text-2xl font-black text-slate-900">{{ formatStoreText(sec.title) || `دسته‌بندی‌های ${storeName}` }}</h2>
            <p class="text-xs sm:text-sm text-slate-500 mt-0.5 sm:mt-1">{{ sec.subtitle || 'انتخاب و دسترسی سریع به گروه‌های مواد غذایی و مایحتاج روزمره' }}</p>
          </div>
          <NuxtLink to="/products" class="text-xs sm:text-sm font-bold text-primary-600 hover:text-primary-700 transition flex items-center gap-1">
            <span>همه دسته‌ها</span>
            <svg class="w-4 h-4 rtl:rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
            </svg>
          </NuxtLink>
        </div>

        <div class="grid grid-cols-3 sm:grid-cols-4 md:grid-cols-5 lg:grid-cols-7 gap-2.5 sm:gap-4">
          <NuxtLink
            v-for="cat in homeData.categories"
            :key="cat.id"
            :to="`/c/${cat.slug}`"
            class="group bg-white p-2.5 sm:p-3 rounded-2xl border border-slate-200/80 hover:border-primary-400 text-center shadow-sm hover:shadow-xl hover:-translate-y-1 transition-all duration-300 flex flex-col items-center"
          >
            <div class="aspect-square w-full rounded-xl overflow-hidden bg-slate-50/80 mb-2 p-1.5 relative flex items-center justify-center">
              <img
                :src="resolveImage(cat.imageUrl || cat.iconUrl)"
                :alt="cat.name"
                width="200"
                height="200"
                loading="lazy"
                decoding="async"
                class="w-full h-full object-contain group-hover:scale-110 transition-transform duration-300"
              />
            </div>
            <span class="text-xs font-bold text-slate-800 group-hover:text-primary-700 transition leading-snug truncate max-w-full px-1">
              {{ cat.name }}
            </span>
          </NuxtLink>
        </div>
      </section>

      <!-- 4. Product Carousel / Grid Section -->
      <section v-else-if="sec.sectionType === 'ProductCarousel'" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <!-- Variant A: Discounted / Special Offers (Gradient Box) -->
        <div
          v-if="parseSecConfig(sec.configJson).source === 'discounted' || sec.title.includes('شگفت‌انگیز') || sec.title.includes('تخفیف')"
          class="bg-gradient-to-br from-primary-700 via-primary-600 to-emerald-800 rounded-2xl sm:rounded-3xl p-4 sm:p-8 text-white shadow-xl relative overflow-hidden"
        >
          <div class="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-3 sm:gap-4 mb-5 sm:mb-6">
            <div class="flex items-center gap-3">
              <div class="w-10 h-10 sm:w-12 sm:h-12 rounded-xl sm:rounded-2xl bg-white/20 backdrop-blur-md flex items-center justify-center text-accent-300 font-black text-xl sm:text-2xl shadow-inner flex-shrink-0">
                <svg class="w-5 h-5 sm:w-6 sm:h-6 text-accent-300" fill="currentColor" viewBox="0 0 20 20">
                  <path fill-rule="evenodd" d="M11.3 1.046A1 1 0 0112 2v5h4a1 1 0 01.82 1.573l-7 10A1 1 0 018 18v-5H4a1 1 0 01-.82-1.573l7-10a1 1 0 011.12-.38z" clip-rule="evenodd" />
                </svg>
              </div>
              <div>
                <h2 class="text-lg sm:text-2xl font-black text-white">{{ formatStoreText(sec.title) || `پیشنهادهای شگفت‌انگیز ${storeName}` }}</h2>
                <p class="text-xs sm:text-sm text-primary-100 mt-0.5 font-normal">{{ sec.subtitle || 'تخفیف‌های ویژه روی کالاهای مصرفی، لبنیات و پروتئین روز' }}</p>
              </div>
            </div>
            <NuxtLink
              to="/products"
              class="px-4 py-2 bg-white text-primary-800 hover:bg-primary-50 rounded-xl text-xs font-bold transition shadow self-end sm:self-auto flex items-center gap-1"
            >
              <span>مشاهده همه شگفت‌انگیزها</span>
              <svg class="w-3.5 h-3.5 rtl:rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
              </svg>
            </NuxtLink>
          </div>

          <div class="grid grid-cols-2 md:grid-cols-4 gap-3 sm:gap-4">
            <div
              v-for="p in homeData?.specialProducts?.slice(0, Number(parseSecConfig(sec.configJson).limit) || 4)"
              :key="p.id"
              class="h-full"
            >
              <ProductCard :product="p" />
            </div>
          </div>
        </div>

        <!-- Variant B: Standard Products Carousel (Fresh Produce or Newest) -->
        <div v-else>
          <div class="flex items-center justify-between mb-5 sm:mb-6">
            <div class="flex items-center gap-3">
              <div class="w-9 h-9 sm:w-10 sm:h-10 rounded-xl sm:rounded-2xl bg-primary-100 text-primary-700 flex items-center justify-center font-bold text-base sm:text-lg flex-shrink-0">
                <svg class="w-5 h-5 text-primary-700" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 3v4M3 5h4M6 17v4m-2-2h4m5-16l2.286 6.857L21 12l-5.714 2.143L13 21l-2.286-6.857L5 12l5.714-2.143L13 3z" />
                </svg>
              </div>
              <div>
                <h2 class="text-lg sm:text-2xl font-black text-slate-900">{{ sec.title }}</h2>
                <p v-if="sec.subtitle" class="text-xs sm:text-sm text-slate-500 mt-0.5">{{ sec.subtitle }}</p>
              </div>
            </div>
            <NuxtLink to="/products" class="text-xs sm:text-sm font-bold text-primary-600 hover:text-primary-700 transition flex items-center gap-1">
              <span>مشاهده همه</span>
              <svg class="w-4 h-4 rtl:rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
              </svg>
            </NuxtLink>
          </div>

          <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-4 gap-3 sm:gap-4">
            <div
              v-for="p in homeData?.newestProducts?.slice(0, Number(parseSecConfig(sec.configJson).limit) || 4)"
              :key="p.id"
              class="h-full"
            >
              <ProductCard :product="p" />
            </div>
          </div>
        </div>
      </section>

      <!-- 5. Promotional Banners Grid Section -->
      <!-- User Requirement: On mobile display ONLY 1 banner; on md and up display in 2 columns -->
      <section v-else-if="sec.sectionType === 'BannerGrid'" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div class="grid grid-cols-1 md:grid-cols-2 gap-4 sm:gap-6">
          <NuxtLink
            v-for="(banner, idx) in midBanners"
            :key="banner.id"
            :to="banner.linkUrl || '/products'"
            :class="[
              'group relative rounded-2xl sm:rounded-3xl overflow-hidden shadow-md hover:shadow-2xl border border-slate-200/80 transition-all duration-300 aspect-[16/8] sm:aspect-[16/7] bg-slate-900',
              idx > 0 ? 'hidden md:block' : 'block'
            ]"
          >
            <img
              :src="banner.imageUrl"
              :alt="formatStoreText(banner.title) || `بنر تبلیغاتی ${storeName}`"
              width="1200"
              height="450"
              loading="lazy"
              decoding="async"
              class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-700 filter brightness-[0.82] group-hover:brightness-90"
            />
            <div class="absolute inset-0 bg-gradient-to-t from-slate-950/90 via-slate-900/40 to-transparent p-5 sm:p-7 flex flex-col justify-end text-white">
              <span
                v-if="banner.subtitle"
                class="inline-flex items-center gap-1.5 px-3 py-1 bg-white/20 backdrop-blur-md rounded-full text-xs font-bold text-accent-300 w-fit mb-2 shadow-sm"
              >
                <span class="w-1.5 h-1.5 rounded-full bg-accent-400"></span>
                <span>{{ banner.subtitle }}</span>
              </span>
              <h3 class="text-base sm:text-xl font-black text-white group-hover:text-accent-300 transition-colors leading-tight line-clamp-2">
                {{ banner.title }}
              </h3>
              <div class="mt-2.5 flex items-center gap-1.5 text-xs font-bold text-slate-200 group-hover:text-white transition-colors">
                <span>مشاهده و خرید</span>
                <svg class="w-4 h-4 rtl:rotate-180 transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1 transition-transform" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M9 5l7 7-7 7" />
                </svg>
              </div>
            </div>
          </NuxtLink>
        </div>
      </section>

      <!-- 6. Featured Brands Grid Section -->
      <section v-else-if="sec.sectionType === 'BrandsGrid' && homeData?.brands && homeData.brands.length > 0" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div class="text-center max-w-xl mx-auto mb-6 sm:mb-8">
          <h2 class="text-lg sm:text-2xl font-black text-slate-900">{{ sec.title || 'برندهای معتبر و اصیل بازار ایران' }}</h2>
          <p class="text-xs sm:text-sm text-slate-500 mt-1 font-normal">{{ sec.subtitle || 'تضمین اصالت و بهترین تاریخ مصرف محصولات از کارخانجات برتر' }}</p>
        </div>

        <div class="grid grid-cols-3 sm:grid-cols-4 md:grid-cols-5 lg:grid-cols-10 gap-2.5 sm:gap-3">
          <NuxtLink
            v-for="brand in homeData.brands"
            :key="brand.id"
            :to="`/products?brand=${brand.slug}`"
            class="group bg-white p-2.5 sm:p-3 rounded-2xl border border-slate-200/80 hover:border-primary-400 shadow-sm hover:shadow-md transition-all flex flex-col items-center justify-center text-center aspect-square"
          >
            <div class="w-10 h-10 sm:w-12 sm:h-12 flex items-center justify-center mb-1 overflow-hidden">
              <img
                :src="resolveAssetUrl(brand.logoUrl, '/images/placeholder.svg')"
                :alt="brand.name"
                width="100"
                height="50"
                loading="lazy"
                class="max-w-full max-h-full object-contain group-hover:scale-110 transition-transform"
              />
            </div>
            <span class="text-[11px] font-bold text-slate-700 group-hover:text-primary-700 transition truncate max-w-full px-1">
              {{ brand.name }}
            </span>
          </NuxtLink>
        </div>
      </section>

      <!-- 7. Magazine / Articles Section -->
      <section
        v-else-if="sec.sectionType === 'Magazine' && getSectionArticles(parseSecConfig(sec.configJson)).length > 0"
        class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8"
      >
        <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 sm:gap-4 mb-6 sm:mb-8">
          <div>
            <div class="flex items-center gap-2 text-xs font-bold text-primary-600 mb-1">
              <span>{{ parseSecConfig(sec.configJson).badgeText || 'مجله سبک زندگی و سلامت' }}</span>
              <span v-if="sec.subtitle">•</span>
              <span v-if="sec.subtitle">{{ sec.subtitle }}</span>
            </div>
            <h2 class="text-lg sm:text-2xl font-black text-slate-900">{{ formatStoreText(sec.title) || `خواندنی‌ها و راهنماهای ${storeName}` }}</h2>
          </div>
          <NuxtLink
            to="/blog"
            class="inline-flex items-center gap-1.5 text-xs sm:text-sm font-bold text-primary-600 hover:text-primary-700 transition group self-start sm:self-auto"
          >
            <span>ورود به مجله {{ storeName }}</span>
            <svg class="w-4 h-4 rtl:rotate-180 transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1 transition-transform" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
            </svg>
          </NuxtLink>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-6">
          <NuxtLink
            v-for="art in getSectionArticles(parseSecConfig(sec.configJson))"
            :key="art.slug"
            :to="`/blog/${art.slug}`"
            class="group bg-white rounded-2xl sm:rounded-3xl border border-slate-200/80 hover:border-primary-300 overflow-hidden shadow-sm hover:shadow-xl transition-all duration-300 flex flex-col"
          >
            <!-- Article Image with 4:3 Ratio -->
            <div class="aspect-[4/3] w-full overflow-hidden bg-slate-100 relative">
              <img
                :src="art.featuredImageUrl || '/images/placeholder.svg'"
                :alt="art.imageAlt || art.title"
                width="800"
                height="600"
                loading="lazy"
                decoding="async"
                class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500"
              />
              <span v-if="art.category" class="absolute top-3 right-3 bg-white/95 backdrop-blur-md text-primary-800 text-[11px] font-black px-2.5 py-1 rounded-lg shadow-sm">
                {{ art.category }}
              </span>
            </div>

            <div class="p-4 sm:p-5 flex flex-col flex-1">
              <span class="text-[11px] text-slate-400 font-medium mb-2">{{ art.readingTimeMinutes }} دقیقه مطالعه</span>
              <h3 class="text-sm sm:text-base font-bold text-slate-900 group-hover:text-primary-700 transition leading-snug line-clamp-2 mb-2">
                {{ art.title }}
              </h3>
              <p class="text-xs text-slate-500 line-clamp-2 leading-relaxed mb-4">
                {{ art.summary }}
              </p>
              <div class="mt-auto pt-3 border-t border-slate-100 flex items-center justify-between text-xs font-bold text-primary-600 group-hover:text-primary-700">
                <span>مطالعه راهنما</span>
                <svg class="w-3.5 h-3.5 rtl:rotate-180 transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1 transition-transform" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
                </svg>
              </div>
            </div>
          </NuxtLink>
        </div>
      </section>

      <!-- 8. Delivery Benefits & Cold Chain Fleet Section («ناوگان یخچال‌دار و زنجیره سرمایش») -->
      <section v-else-if="sec.sectionType === 'ColdChain'" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div
          class="rounded-2xl sm:rounded-3xl p-6 sm:p-10 md:p-12 text-white relative overflow-hidden flex flex-col md:flex-row items-center justify-between gap-6 sm:gap-8 shadow-xl"
          :class="{
            'bg-slate-900': parseSecConfig(sec.configJson).bgStyle === 'dark' || !parseSecConfig(sec.configJson).bgStyle,
            'bg-gradient-to-r from-blue-950 via-primary-950 to-slate-900': parseSecConfig(sec.configJson).bgStyle === 'blue',
            'bg-gradient-to-r from-emerald-950 via-green-900 to-slate-900': parseSecConfig(sec.configJson).bgStyle === 'emerald',
            'bg-gradient-to-r from-indigo-950 via-purple-950 to-slate-900': parseSecConfig(sec.configJson).bgStyle === 'gradient'
          }"
        >
          <div class="max-w-xl space-y-3 z-10 text-center md:text-right">
            <div class="inline-flex items-center gap-1.5 px-3 py-1 bg-primary-600/40 text-primary-300 rounded-full text-xs font-bold">
              <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 2v20m10-10H2m17.07-7.07l-14.14 14.14m0-14.14l14.14 14.14"/></svg>
              <span>{{ parseSecConfig(sec.configJson).badgeText || sec.subtitle || 'ناوگان یخچال‌دار و زنجیره سرمایش' }}</span>
            </div>
            <h2 class="text-xl sm:text-3xl font-black">
              {{ sec.title || 'سفارش شما چگونه خنک و تازه به دستتان می‌رسد؟' }}
            </h2>
            <p class="text-slate-300 text-xs sm:text-sm leading-relaxed">
              {{ parseSecConfig(sec.configJson).description || 'تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی در بسته‌بندی‌های ایزوله حرارتی با یخ خشک اختصاصی و با خودروهای مجهز به یخچال حمل می‌شوند تا تازگی محصول همانند لحظه خروج از خط تولید حفظ شود.' }}
            </p>
          </div>

          <div class="flex flex-col sm:flex-row items-center gap-4 z-10 flex-shrink-0 w-full sm:w-auto">
            <NuxtLink
              :to="parseSecConfig(sec.configJson).ctaUrl || '/products'"
              class="w-full sm:w-auto text-center px-8 py-3.5 bg-primary-600 hover:bg-primary-500 active:scale-95 text-white font-bold text-sm rounded-2xl shadow-xl transition"
            >
              {{ parseSecConfig(sec.configJson).ctaText || 'شروع خرید سوپرمارکتی' }}
            </NuxtLink>
          </div>

          <!-- Decorative Glow -->
          <div class="absolute -right-20 -bottom-20 w-80 h-80 bg-primary-600/20 rounded-full blur-3xl pointer-events-none"></div>
        </div>
      </section>

      <!-- 9. Custom HTML Section (Sanitized) -->
      <section v-else-if="sec.sectionType === 'CustomHtml'" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div class="bg-white rounded-2xl sm:rounded-3xl p-5 sm:p-8 border border-slate-200/80 shadow-sm" v-html="parseSecConfig(sec.configJson).htmlContent || ''"></div>
      </section>
    </template>
  </div>
</template>
