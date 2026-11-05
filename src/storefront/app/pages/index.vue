<script setup lang="ts">
import type { CategoryTreeDto, PagedList, ProductSummaryDto, StorefrontBannerDto, StorefrontHomeSectionDto } from '~/types/api'

const api = useApi()
const { setPageSeo } = useSeo()

// SEO setup
setPageSeo({
  title: 'فروشگاه اینترنتی | خرید آنلاین انواع کالای دیجیتال و لوازم خانگی',
  description: 'جامع‌ترین فروشگاه اینترنتی کشور با تضمین اصالت کالا، بهترین قیمت، ارسال اکسپرس و ۷ روز ضمانت بازگشت کالا.',
  canonicalPath: '/',
  type: 'website'
})

// SSR Data Fetching
const { data: homeData, pending } = await useAsyncData('home-data', async () => {
  const [categories, products, heroBanners, midBanners, homeSections] = await Promise.all([
    api.get<CategoryTreeDto[]>('/api/v1/storefront/catalog/categories').catch(() => []),
    api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
      pageSize: 8,
      sortBy: 'newest'
    }).catch(() => ({ items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false })),
    api.get<StorefrontBannerDto[]>('/api/v1/storefront/cms/banners', { slot: 'HomeHero', lang: 'fa' }).catch(() => []),
    api.get<StorefrontBannerDto[]>('/api/v1/storefront/cms/banners', { slot: 'HomeMid', lang: 'fa' }).catch(() => []),
    api.get<StorefrontHomeSectionDto[]>('/api/v1/storefront/cms/home-layout', { lang: 'fa' }).catch(() => [])
  ])

  return {
    categories: categories || [],
    products: products.items || [],
    heroBanners: heroBanners || [],
    midBanners: midBanners || [],
    homeSections: homeSections || []
  }
})

const activeHero = computed(() => homeData.value?.heroBanners?.[0])
const activeMid = computed(() => homeData.value?.midBanners?.[0])
</script>

<template>
  <div class="space-y-12 pb-16">
    <!-- Hero Banner -->
    <section class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 pt-6">
      <div class="relative bg-gradient-to-l from-blue-700 via-blue-600 to-indigo-800 rounded-3xl p-8 sm:p-12 text-white shadow-xl overflow-hidden">
        <div class="max-w-xl relative z-10 space-y-4">
          <span class="inline-block px-3 py-1 bg-white/20 backdrop-blur-md rounded-full text-xs font-semibold text-blue-100">
            {{ activeHero?.subtitle || 'جشنواره تخفیف‌های ویژه فصل' }}
          </span>
          <h1 class="text-3xl sm:text-5xl font-black leading-tight tracking-tight">
            {{ activeHero?.title || 'جدیدترین محصولات روز، با بهترین قیمت بازار' }}
          </h1>
          <p class="text-blue-100 text-sm sm:text-base leading-relaxed">
            ارسال سریع به سراسر کشور با ضمانت اصالت و سلامت فیزیکی کلیه کالاها.
          </p>
          <div class="pt-2 flex items-center gap-4">
            <NuxtLink
              :to="activeHero?.linkUrl || '/products'"
              class="px-6 py-3 bg-white text-blue-700 font-bold text-sm rounded-xl shadow-lg hover:bg-blue-50 transition"
            >
              مشاهده محصولات
            </NuxtLink>
            <NuxtLink
              to="/landing/special-campaign"
              class="px-6 py-3 bg-white/10 hover:bg-white/20 text-white font-medium text-sm rounded-xl transition"
            >
              کمپین شگفت‌انگیز
            </NuxtLink>
          </div>
        </div>

        <!-- Decorative Pattern -->
        <div class="absolute -left-12 -bottom-12 w-96 h-96 bg-white/10 rounded-full blur-3xl pointer-events-none"></div>
      </div>
    </section>

    <!-- Categories Section -->
    <section v-if="homeData?.categories && homeData.categories.length > 0" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
      <div class="flex items-center justify-between mb-6">
        <div>
          <h2 class="text-xl font-extrabold text-slate-800">دسته‌بندی‌های محبوب</h2>
          <p class="text-xs text-slate-500 mt-1">کالای مد نظر خود را به سادگی پیدا کنید</p>
        </div>
      </div>

      <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-6 gap-4">
        <NuxtLink
          v-for="cat in homeData.categories"
          :key="cat.id"
          :to="`/c/${cat.slug}`"
          class="group bg-white p-4 rounded-2xl border border-slate-100 text-center shadow-sm hover:shadow-md hover:border-blue-200 transition-all flex flex-col items-center"
        >
          <div class="w-14 h-14 rounded-2xl bg-blue-50 text-blue-600 flex items-center justify-center mb-3 group-hover:scale-110 group-hover:bg-blue-600 group-hover:text-white transition duration-300">
            <svg class="w-7 h-7" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z" />
            </svg>
          </div>
          <span class="text-xs font-bold text-slate-700 group-hover:text-blue-600 transition">
            {{ cat.name }}
          </span>
        </NuxtLink>
      </div>
    </section>

    <!-- Latest Products Section -->
    <section class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
      <div class="flex items-center justify-between mb-6">
        <div>
          <h2 class="text-xl font-extrabold text-slate-800">جدیدترین محصولات</h2>
          <p class="text-xs text-slate-500 mt-1">تازه‌ترین کالاهای اضافه شده به انبار فروشگاه</p>
        </div>
        <NuxtLink to="/products" class="text-sm font-bold text-blue-600 hover:text-blue-700 flex items-center gap-1">
          <span>مشاهده همه</span>
          <svg class="w-4 h-4 rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
          </svg>
        </NuxtLink>
      </div>

      <div v-if="pending" class="py-12">
        <LoadingSpinner />
      </div>

      <div v-else-if="homeData?.products && homeData.products.length > 0" class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-6">
        <ProductCard
          v-for="product in homeData.products"
          :key="product.id"
          :product="product"
        />
      </div>

      <div v-else class="text-center py-12 bg-white rounded-3xl border border-slate-100 p-8">
        <p class="text-slate-500 text-sm">در حال حاضر کالایی موجود نیست.</p>
      </div>
    </section>
  </div>
</template>
