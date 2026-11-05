<script setup lang="ts">
import type { PagedList, ProductSummaryDto } from '~/types/api'

const route = useRoute()
const api = useApi()
const { setPageSeo } = useSeo()

const searchQuery = computed(() => (route.query.q as string) || '')
const page = computed(() => Number(route.query.page) || 1)

// SEO
setPageSeo({
  title: searchQuery.value ? `نتایج جستجو برای "${searchQuery.value}"` : 'جستجوی محصولات',
  description: `مشاهده نتایج جستجوی کالاها برای عبارت ${searchQuery.value} در فروشگاه اینترنتی`,
  noindex: !searchQuery.value // Search results pages should have noindex to avoid duplicate content penalty
})

const { data: searchResults, pending } = await useAsyncData(
  () => `search-${searchQuery.value}-${page.value}`,
  async () => {
    if (!searchQuery.value.trim()) {
      return { items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false }
    }
    return await api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
      search: searchQuery.value,
      pageNumber: page.value,
      pageSize: 12
    }).catch(() => ({ items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false }))
  },
  { watch: [searchQuery, page] }
)
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <!-- Header -->
    <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm">
      <h1 class="text-xl sm:text-2xl font-black text-slate-800">
        نتایج جستجو برای: <span class="text-blue-600">"{{ searchQuery }}"</span>
      </h1>
      <p class="text-xs text-slate-500 mt-1">
        تعداد کالاهای یافت شده: <span class="font-bold text-slate-800">{{ searchResults?.totalCount || 0 }}</span>
      </p>
    </div>

    <!-- Results -->
    <div v-if="pending" class="py-12">
      <LoadingSpinner />
    </div>

    <div
      v-else-if="searchResults?.items && searchResults.items.length > 0"
      class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-6"
    >
      <ProductCard
        v-for="product in searchResults.items"
        :key="product.id"
        :product="product"
      />
    </div>

    <div v-else class="text-center py-16 bg-white rounded-3xl border border-slate-100 p-8">
      <svg class="w-16 h-16 text-slate-300 mx-auto mb-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
      </svg>
      <h3 class="text-base font-bold text-slate-700 mb-1">کالایی با این مشخصات یافت نشد</h3>
      <p class="text-xs text-slate-400">لطفاً عبارت دیگری را جستجو کنید یا املای کلمات را بررسی نمایید.</p>
    </div>

    <!-- Pagination -->
    <Pagination
      v-if="searchResults"
      :page-number="searchResults.pageNumber"
      :total-pages="searchResults.totalPages"
      :has-previous-page="searchResults.hasPreviousPage"
      :has-next-page="searchResults.hasNextPage"
    />
  </div>
</template>
