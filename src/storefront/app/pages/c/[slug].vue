<script setup lang="ts">
import type { CategoryTreeDto, PagedList, ProductSummaryDto } from '~/types/api'

const route = useRoute()
const slug = computed(() => route.params.slug as string)
const page = computed(() => Number(route.query.page) || 1)
const sortBy = computed(() => (route.query.sortBy as string) || 'newest')

const api = useApi()
const { setPageSeo } = useSeo()

// Fetch category tree to find current category
const { data, pending, error } = await useAsyncData(`category-page-${slug.value}-${page.value}-${sortBy.value}`, async () => {
  const categories = await api.get<CategoryTreeDto[]>('/api/v1/storefront/catalog/categories').catch(() => [])

  // Find category recursively
  const findCategory = (list: CategoryTreeDto[]): CategoryTreeDto | null => {
    for (const c of list) {
      if (c.slug.toLowerCase() === slug.value.toLowerCase()) return c
      if (c.children?.length) {
        const found = findCategory(c.children)
        if (found) return found
      }
    }
    return null
  }

  const category = findCategory(categories)
  if (!category) {
    throw createError({ statusCode: 404, statusMessage: 'دسته‌بندی مورد نظر یافت نشد.' })
  }

  // Fetch products in this category
  const products = await api.get<PagedList<ProductSummaryDto>>('/api/v1/storefront/catalog/products', {
    categoryId: category.id,
    pageNumber: page.value,
    pageSize: 12,
    sortBy: sortBy.value
  }).catch(() => ({
    items: [],
    pageNumber: 1,
    totalPages: 1,
    totalCount: 0,
    hasPreviousPage: false,
    hasNextPage: false
  }))

  return {
    category,
    products
  }
})

// Set SEO
if (data.value?.category) {
  const cat = data.value.category
  setPageSeo({
    title: `خرید انواع ${cat.name} | بهترین قیمت و ضمانت اصالت`,
    description: cat.description || `مشاهده قیمت و خرید آنلاین جدیدترین مدل‌های ${cat.name} با امکان مقایسه و ارسال سریع.`,
    canonicalPath: `/c/${cat.slug}`,
    breadcrumbs: [
      { name: 'محصولات', path: '/products' },
      { name: cat.name, path: `/c/${cat.slug}` }
    ]
  })
}
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <!-- Breadcrumbs -->
    <Breadcrumbs
      v-if="data?.category"
      :items="[
        { name: 'همه محصولات', path: '/products' },
        { name: data.category.name, path: `/c/${data.category.slug}` }
      ]"
    />

    <!-- Category Header Banner -->
    <div v-if="data?.category" class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm">
      <h1 class="text-2xl sm:text-3xl font-extrabold text-slate-800 mb-2">
        {{ data.category.name }}
      </h1>
      <p v-if="data.category.description" class="text-sm text-slate-500 max-w-3xl leading-relaxed">
        {{ data.category.description }}
      </p>
    </div>

    <!-- Toolbar -->
    <div class="bg-white p-4 rounded-2xl border border-slate-100 shadow-sm flex items-center justify-between">
      <div class="text-xs text-slate-500 font-medium">
        تعداد کالاها: <span class="font-bold text-slate-800">{{ data?.products.totalCount || 0 }}</span>
      </div>

      <div class="flex items-center gap-2 text-xs">
        <span class="text-slate-500">مرتب‌سازی:</span>
        <select
          :value="sortBy"
          @change="(e) => navigateTo({ query: { ...route.query, sortBy: (e.target as HTMLSelectElement).value, page: undefined } })"
          class="bg-slate-50 border border-slate-200 rounded-xl px-3 py-1.5 text-xs text-slate-700 focus:outline-none focus:border-blue-500"
        >
          <option value="newest">جدیدترین</option>
          <option value="price_asc">ارزان‌ترین</option>
          <option value="price_desc">گران‌ترین</option>
        </select>
      </div>
    </div>

    <!-- Products -->
    <div v-if="pending" class="py-12">
      <LoadingSpinner />
    </div>

    <div
      v-else-if="data?.products.items && data.products.items.length > 0"
      class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-6"
    >
      <ProductCard
        v-for="product in data.products.items"
        :key="product.id"
        :product="product"
      />
    </div>

    <div v-else class="text-center py-16 bg-white rounded-3xl border border-slate-100 p-8">
      <p class="text-slate-500 text-sm">در حال حاضر کالایی در این دسته‌بندی قرار ندارد.</p>
    </div>

    <!-- Pagination -->
    <Pagination
      v-if="data?.products"
      :page-number="data.products.pageNumber"
      :total-pages="data.products.totalPages"
      :has-previous-page="data.products.hasPreviousPage"
      :has-next-page="data.products.hasNextPage"
    />
  </div>
</template>
