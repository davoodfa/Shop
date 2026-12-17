<script setup lang="ts">
import type { PagedList, ProductSummaryDto } from '~/types/api'

const route = useRoute()
const router = useRouter()
const api = useApi()
const { setPageSeo } = useSeo()
const { storeName } = useStoreSettings()

// Persian normalization for search terms
const normalizePersian = (text: unknown): string => {
  if (typeof text !== 'string') return ''
  return text
    .replace(/ي/g, 'ی')
    .replace(/ك/g, 'ک')
    .replace(/[\u200C\u200B]/g, ' ')
    .trim()
}

// Safely extract query string (supporting ?q= and ?search= and handling string arrays)
const rawQuery = computed(() => {
  const param = route.query.q ?? route.query.search ?? ''
  if (Array.isArray(param)) {
    return String(param[0] || '')
  }
  return typeof param === 'string' ? param : ''
})

const searchQuery = computed(() => normalizePersian(rawQuery.value))
const page = computed(() => Math.max(1, parseInt(String(route.query.page || 1), 10) || 1))

// Local search input for in-page search bar
const localInput = ref(rawQuery.value)
watch(rawQuery, (newVal) => {
  localInput.value = newVal
})

const executeSearch = (term?: string) => {
  const queryToUse = typeof term === 'string' ? term : localInput.value
  const normalized = normalizePersian(queryToUse)
  if (normalized) {
    router.push({ path: '/search', query: { q: normalized } })
  } else {
    router.push({ path: '/search' })
  }
}

// Popular search tags for quick suggestions
const popularTags = ['سیب', 'شیر', 'برنج', 'روغن', 'پنیر', 'گوشت', 'تخم‌مرغ', 'ماکارونی']

// SEO
setPageSeo({
  title: searchQuery.value ? `نتایج جستجو برای "${searchQuery.value}" | ${storeName.value}` : `جستجوی محصولات ${storeName.value}`,
  description: searchQuery.value
    ? `مشاهده نتایج جستجوی کالاها برای عبارت ${searchQuery.value} در ${storeName.value}`
    : `جستجو در میان کالاهای ${storeName.value} با تحویل فوری`,
  noindex: true // Search results pages have noindex to avoid duplicate content penalty
})

// Dynamic title update for client-side navigation
useHead({
  title: computed(() =>
    searchQuery.value
      ? `نتایج جستجو برای "${searchQuery.value}"`
      : 'جستجوی کالاهای سوپرمارکت'
  )
})

const { data: searchResults, pending, error, refresh } = await useAsyncData(
  () => `search-${searchQuery.value}-${page.value}`,
  async () => {
    if (!searchQuery.value.trim()) {
      return { items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false }
    }
    return await api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
      search: searchQuery.value,
      pageNumber: page.value,
      pageSize: 12
    })
  },
  { watch: [searchQuery, page] }
)
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <!-- Search Header & In-page Search Bar -->
    <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-200/80 shadow-sm space-y-5">
      <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 v-if="rawQuery" class="text-xl sm:text-2xl font-black text-slate-900">
            نتایج جستجو برای: <span class="text-primary-600">«{{ rawQuery }}»</span>
          </h1>
          <h1 v-else class="text-xl sm:text-2xl font-black text-slate-900">
            جستجو در کالاهای {{ storeName }}
          </h1>
          <p v-if="rawQuery" class="text-xs text-slate-500 mt-1">
            تعداد کالاهای منطبق در سوپرمارکت:
            <span class="font-bold text-slate-800">{{ searchResults?.totalCount || 0 }} کالا</span>
          </p>
          <p v-else class="text-xs text-slate-500 mt-1">
            نام محصول، برند یا دسته‌بندی مورد نظر خود را بنویسید
          </p>
        </div>

        <NuxtLink
          to="/products"
          class="text-xs font-bold text-primary-700 bg-primary-50 hover:bg-primary-100 px-4 py-2 rounded-xl transition self-start sm:self-auto flex items-center gap-1.5"
        >
          <span>مشاهده همه کالاهای سوپرمارکت</span>
          <span>←</span>
        </NuxtLink>
      </div>

      <!-- In-Page Search Form -->
      <form @submit.prevent="executeSearch()" class="relative max-w-2xl">
        <input
          v-model="localInput"
          type="text"
          placeholder="جستجوی نام کالا (مانند سیب، شیر، گوشت، برنج...)"
          class="w-full bg-slate-50 text-slate-800 text-sm rounded-2xl py-3 pr-11 pl-24 border border-slate-200 focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-100 transition"
        />
        <span class="absolute right-3.5 top-1/2 -translate-y-1/2 text-slate-400">
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </span>
        <button
          type="submit"
          class="absolute left-2 top-1/2 -translate-y-1/2 px-4 py-1.5 bg-primary-600 hover:bg-primary-700 text-white text-xs font-bold rounded-xl transition shadow-sm"
        >
          جستجو
        </button>
      </form>

      <!-- Quick Search Chips -->
      <div class="flex flex-wrap items-center gap-2 pt-1 text-xs">
        <span class="text-slate-400 font-medium">جستجوهای پرطرفدار:</span>
        <button
          v-for="tag in popularTags"
          :key="tag"
          type="button"
          @click="executeSearch(tag)"
          class="px-3 py-1 bg-slate-100 hover:bg-primary-50 hover:text-primary-700 text-slate-600 rounded-lg transition font-medium text-xs"
        >
          {{ tag }}
        </button>
      </div>
    </div>

    <!-- Error State -->
    <div v-if="error" class="bg-rose-50 border border-rose-200 text-rose-700 p-6 rounded-2xl flex items-center justify-between gap-4">
      <div class="flex items-center gap-3">
        <svg class="w-6 h-6 text-rose-500 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
        </svg>
        <div>
          <p class="font-bold text-sm">خطا در برقراری ارتباط با سرور</p>
          <p class="text-xs text-rose-600 mt-0.5">امکان دریافت نتایج جستجو در حال حاضر وجود ندارد. لطفاً دوباره تلاش کنید.</p>
        </div>
      </div>
      <button
        type="button"
        @click="refresh()"
        class="px-4 py-2 bg-rose-600 hover:bg-rose-700 text-white text-xs font-bold rounded-xl transition flex-shrink-0"
      >
        تلاش مجدد
      </button>
    </div>

    <!-- Loading State -->
    <div v-else-if="pending" class="py-16">
      <LoadingSpinner />
    </div>

    <!-- Results Grid -->
    <div
      v-else-if="searchResults?.items && searchResults.items.length > 0"
      class="grid grid-cols-2 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-4 sm:gap-6"
    >
      <ProductCard
        v-for="product in searchResults.items"
        :key="product.id"
        :product="product"
      />
    </div>

    <!-- Initial / Empty Query State -->
    <div
      v-else-if="!searchQuery"
      class="text-center py-16 bg-white rounded-3xl border border-slate-200/80 p-8 space-y-4"
    >
      <div class="w-16 h-16 rounded-2xl bg-primary-50 text-primary-600 mx-auto flex items-center justify-center">
        <svg class="w-8 h-8" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
        </svg>
      </div>
      <div>
        <h3 class="text-base font-bold text-slate-800 mb-1">کالای مورد نظر خود را جستجو کنید</h3>
        <p class="text-xs text-slate-500 max-w-md mx-auto leading-relaxed">
          می‌توانید نام میوه، لبنیات، خواربار، تنقلات یا سایر مایحتاج سوپرمارکتی خود را در کادر بالا بنویسید.
        </p>
      </div>
      <div class="pt-2 flex justify-center gap-3">
        <NuxtLink
          to="/products"
          class="px-5 py-2.5 bg-primary-600 hover:bg-primary-500 text-white text-xs font-bold rounded-xl transition shadow-md shadow-primary-600/20"
        >
          مشاهده کاتالوگ همه محصولات
        </NuxtLink>
        <NuxtLink
          to="/"
          class="px-5 py-2.5 bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-bold rounded-xl transition"
        >
          بازگشت به صفحه اصلی
        </NuxtLink>
      </div>
    </div>

    <!-- No Results State (Search Query entered, but 0 matches) -->
    <div v-else class="text-center py-16 bg-white rounded-3xl border border-slate-200/80 p-8 space-y-4">
      <div class="w-16 h-16 rounded-2xl bg-slate-100 text-slate-400 mx-auto flex items-center justify-center">
        <svg class="w-8 h-8" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
        </svg>
      </div>
      <div>
        <h3 class="text-base font-bold text-slate-800 mb-1">کالایی با عبارت «{{ rawQuery }}» یافت نشد</h3>
        <p class="text-xs text-slate-500 max-w-md mx-auto leading-relaxed">
          ممکن است نام کالا را به شکل دیگری بنویسید (مانند سیب، شیر، گوشت، برنج) یا املای کلمه را بررسی نمایید.
        </p>
      </div>
      <div class="pt-2 flex justify-center gap-3">
        <NuxtLink
          to="/products"
          class="px-5 py-2.5 bg-primary-600 hover:bg-primary-500 text-white text-xs font-bold rounded-xl transition shadow-md shadow-primary-600/20"
        >
          مشاهده کاتالوگ کامل
        </NuxtLink>
        <NuxtLink
          to="/"
          class="px-5 py-2.5 bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-bold rounded-xl transition"
        >
          بازگشت به صفحه اصلی
        </NuxtLink>
      </div>
    </div>

    <!-- Pagination -->
    <Pagination
      v-if="searchResults && searchResults.totalPages > 1"
      :page-number="searchResults.pageNumber"
      :total-pages="searchResults.totalPages"
      :has-previous-page="searchResults.hasPreviousPage"
      :has-next-page="searchResults.hasNextPage"
    />
  </div>
</template>
