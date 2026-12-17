<script setup lang="ts">
import type { BrandDto, CategoryTreeDto, PagedList, ProductSummaryDto } from '~/types/api'

const route = useRoute()
const api = useApi()
const { setPageSeo } = useSeo()

const page = computed(() => Number(route.query.page) || 1)
const categoryId = computed(() => route.query.categoryId as string | undefined)
const brandId = computed(() => route.query.brandId as string | undefined)
const sortBy = computed(() => (route.query.sortBy as string) || 'newest')
const search = computed(() => route.query.search as string | undefined)

// Dynamic SEO
setPageSeo({
  title: 'محصولات فروشگاه | مشاهده و خرید آنلاین',
  description: 'لیست کامل محصولات فروشگاه با امکان فیلتر بر اساس برند، دسته‌بندی و قیمت با ضمانت اصالت کالا.',
  canonicalPath: '/products',
  breadcrumbs: [
    { name: 'محصولات', path: '/products' }
  ]
})

// Fetch products & filter options in SSR
const { data, pending, refresh } = await useAsyncData(
  () => `products-${page.value}-${categoryId.value}-${brandId.value}-${sortBy.value}-${search.value}`,
  async () => {
    const [productsRes, categories, brands] = await Promise.all([
      api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
        pageNumber: page.value,
        pageSize: 12,
        categoryId: categoryId.value,
        brandId: brandId.value,
        sortBy: sortBy.value,
        search: search.value
      }).catch(() => ({
        items: [],
        pageNumber: 1,
        totalPages: 1,
        totalCount: 0,
        hasPreviousPage: false,
        hasNextPage: false
      })),
      api.get<CategoryTreeDto[]>('/api/v1/storefront/catalog/categories').catch(() => []),
      api.get<BrandDto[]>('/api/v1/storefront/catalog/brands').catch(() => [])
    ])

    return {
      products: productsRes,
      categories,
      brands
    }
  },
  { watch: [page, categoryId, brandId, sortBy, search] }
)
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <!-- Breadcrumbs -->
    <Breadcrumbs :items="[{ name: 'همه محصولات', path: '/products' }]" />

    <div class="flex flex-col md:flex-row gap-8">
      <!-- Sidebar Filters -->
      <aside class="w-full md:w-64 flex-shrink-0 space-y-6">
        <div class="bg-white p-5 rounded-2xl border border-slate-100 shadow-sm space-y-6">
          <!-- Category Filter -->
          <div>
            <h3 class="text-sm font-bold text-slate-800 mb-3">دسته‌بندی‌ها</h3>
            <ul class="space-y-2 text-xs">
              <li>
                <NuxtLink
                  :to="{ query: { ...route.query, categoryId: undefined, page: undefined } }"
                  :class="[!categoryId ? 'text-primary-600 font-bold' : 'text-slate-600 hover:text-primary-600']"
                  class="block py-1 transition"
                >
                  همه دسته‌ها
                </NuxtLink>
              </li>
              <li v-for="cat in data?.categories" :key="cat.id">
                <NuxtLink
                  :to="{ query: { ...route.query, categoryId: cat.id, page: undefined } }"
                  :class="[categoryId === cat.id ? 'text-primary-600 font-bold' : 'text-slate-600 hover:text-primary-600']"
                  class="block py-1 transition"
                >
                  {{ cat.name }}
                </NuxtLink>
              </li>
            </ul>
          </div>

          <!-- Brand Filter -->
          <div v-if="data?.brands && data.brands.length > 0">
            <h3 class="text-sm font-bold text-slate-800 mb-3">برندها</h3>
            <ul class="space-y-2 text-xs max-h-48 overflow-y-auto">
              <li>
                <NuxtLink
                  :to="{ query: { ...route.query, brandId: undefined, page: undefined } }"
                  :class="[!brandId ? 'text-primary-600 font-bold' : 'text-slate-600 hover:text-primary-600']"
                  class="block py-1 transition"
                >
                  همه برندها
                </NuxtLink>
              </li>
              <li v-for="b in data.brands" :key="b.id">
                <NuxtLink
                  :to="{ query: { ...route.query, brandId: b.id, page: undefined } }"
                  :class="[brandId === b.id ? 'text-primary-600 font-bold' : 'text-slate-600 hover:text-primary-600']"
                  class="block py-1 transition"
                >
                  {{ b.name }}
                </NuxtLink>
              </li>
            </ul>
          </div>
        </div>
      </aside>

      <!-- Main Product Grid & Controls -->
      <section class="flex-1 space-y-6">
        <!-- Top Toolbar -->
        <div class="bg-white p-4 rounded-2xl border border-slate-100 shadow-sm flex flex-wrap items-center justify-between gap-4">
          <div class="text-xs text-slate-500 font-medium">
            تعداد کل کالاها: <span class="font-bold text-slate-800">{{ data?.products.totalCount || 0 }}</span>
          </div>

          <div class="flex items-center gap-2 text-xs">
            <span class="text-slate-500">مرتب‌سازی:</span>
            <select
              :value="sortBy"
              @change="(e) => navigateTo({ query: { ...route.query, sortBy: (e.target as HTMLSelectElement).value, page: undefined } })"
              class="bg-slate-50 border border-slate-200 rounded-xl px-3 py-1.5 text-xs text-slate-700 focus:outline-none focus:border-primary-500"
            >
              <option value="newest">جدیدترین</option>
              <option value="price_asc">ارزان‌ترین</option>
              <option value="price_desc">گران‌ترین</option>
              <option value="name">نام کالا</option>
            </select>
          </div>
        </div>

        <!-- Products -->
        <div v-if="pending" class="py-12">
          <LoadingSpinner />
        </div>

        <div
          v-else-if="data?.products.items && data.products.items.length > 0"
          class="grid grid-cols-2 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4 sm:gap-5"
        >
          <ProductCard
            v-for="product in data.products.items"
            :key="product.id"
            :product="product"
          />
        </div>

        <div v-else class="text-center py-16 bg-white rounded-3xl border border-slate-100 p-8">
          <svg class="w-16 h-16 text-slate-300 mx-auto mb-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M20 13V6a2 2 0 00-2-2H6a2 2 0 00-2 2v7m16 0v5a2 2 0 01-2 2H6a2 2 0 01-2-2v-5m16 0h-2.586a1 1 0 00-.707.293l-2.414 2.414a1 1 0 01-.707.293h-3.172a1 1 0 01-.707-.293l-2.414-2.414A1 1 0 006.586 13H4" />
          </svg>
          <h3 class="text-base font-bold text-slate-700 mb-1">کالایی یافت نشد</h3>
          <p class="text-xs text-slate-400">فیلترهای انتخابی خود را بررسی نمایید.</p>
        </div>

        <!-- Pagination -->
        <Pagination
          v-if="data?.products"
          :page-number="data.products.pageNumber"
          :total-pages="data.products.totalPages"
          :has-previous-page="data.products.hasPreviousPage"
          :has-next-page="data.products.hasNextPage"
        />
      </section>
    </div>
  </div>
</template>
