<script setup lang="ts">
import type { PagedList, StorefrontArticleSummaryDto, StorefrontArticleCategoryDto } from '~/types/api'

const api = useApi()
const route = useRoute()
const router = useRouter()
const { setPageSeo } = useSeo()
const { storeName } = useStoreSettings()

// Query State
const selectedCategory = ref<string>((route.query.category as string) || '')
const searchQuery = ref<string>((route.query.q as string) || '')
const currentPage = ref<number>(Number(route.query.page) || 1)
const sortBy = ref<string>((route.query.sort as string) || 'newest')
const pageSize = 9

// SEO Setup
setPageSeo({
  title: `مجله سبک زندگی، تغذیه و سلامت ${storeName.value}`,
  description: `مقالات تخصصی راهنمای خرید برنج، نگهداری سبزیجات، خواص آبزیان و تغذیه سالم در وبلاگ ${storeName.value}.`,
  canonicalPath: '/blog',
  type: 'website',
  breadcrumbs: [
    { name: 'صفحه اصلی', path: '/' },
    { name: 'مجله و راهنمای خرید', path: '/blog' }
  ]
})

// Fetch Categories & Articles with full SSR
const { data: blogData, pending, refresh } = await useAsyncData(
  () => `blog-index-${selectedCategory.value}-${searchQuery.value}-${currentPage.value}-${sortBy.value}`,
  async () => {
    const params: Record<string, any> = {
      lang: 'fa',
      pageNumber: currentPage.value,
      pageSize,
      sortBy: sortBy.value
    }
    if (selectedCategory.value) params.category = selectedCategory.value
    if (searchQuery.value) params.search = searchQuery.value

    const [articlesRes, categoriesRes] = await Promise.all([
      api.get<PagedList<StorefrontArticleSummaryDto>>('/api/v1/storefront/cms/articles', params)
        .catch(() => ({ items: [], pageNumber: 1, totalPages: 1, totalCount: 0, hasPreviousPage: false, hasNextPage: false })),
      api.get<StorefrontArticleCategoryDto[]>('/api/v1/storefront/cms/articles/categories', { lang: 'fa' })
        .catch(() => [])
    ])

    return {
      articles: articlesRes.items || [],
      totalCount: articlesRes.totalCount || 0,
      totalPages: articlesRes.totalPages || 1,
      pageNumber: articlesRes.pageNumber || 1,
      categories: categoriesRes || []
    }
  },
  {
    watch: [selectedCategory, searchQuery, currentPage, sortBy]
  }
)

const articles = computed(() => blogData.value?.articles || [])
const categories = computed(() => blogData.value?.categories || [])
const totalPages = computed(() => blogData.value?.totalPages || 1)
const totalCount = computed(() => blogData.value?.totalCount || 0)

// Featured Article: First item on page 1 with no search filter
const featuredArticle = computed(() => {
  if (currentPage.value === 1 && !searchQuery.value && articles.value.length > 0) {
    return articles.value[0]
  }
  return null
})

// Grid Articles: exclude featured if present
const gridArticles = computed(() => {
  if (featuredArticle.value) {
    return articles.value.slice(1)
  }
  return articles.value
})

const handleCategoryChange = (catName: string) => {
  selectedCategory.value = catName
  currentPage.value = 1
  router.push({
    path: '/blog',
    query: {
      ...(catName ? { category: catName } : {}),
      ...(searchQuery.value ? { q: searchQuery.value } : {}),
      ...(sortBy.value !== 'newest' ? { sort: sortBy.value } : {})
    }
  })
}

const handleSearch = () => {
  currentPage.value = 1
  router.push({
    path: '/blog',
    query: {
      ...(selectedCategory.value ? { category: selectedCategory.value } : {}),
      ...(searchQuery.value ? { q: searchQuery.value } : {}),
      ...(sortBy.value !== 'newest' ? { sort: sortBy.value } : {})
    }
  })
}

const handlePageChange = (newPage: number) => {
  currentPage.value = newPage
  router.push({
    path: '/blog',
    query: {
      ...(selectedCategory.value ? { category: selectedCategory.value } : {}),
      ...(searchQuery.value ? { q: searchQuery.value } : {}),
      ...(sortBy.value !== 'newest' ? { sort: sortBy.value } : {}),
      ...(newPage > 1 ? { page: newPage } : {})
    }
  })
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

const formatDate = (dateStr?: string) => {
  if (!dateStr) return ''
  try {
    return new Intl.DateTimeFormat('fa-IR', {
      year: 'numeric',
      month: 'long',
      day: 'numeric'
    }).format(new Date(dateStr))
  } catch {
    return dateStr
  }
}
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-10">
    <!-- Breadcrumbs -->
    <Breadcrumbs
      :items="[
        { name: 'صفحه اصلی', path: '/' },
        { name: `مجله ${storeName}`, path: '/blog' }
      ]"
    />

    <!-- Magazine Hero Banner / Intro Header -->
    <div class="relative rounded-3xl overflow-hidden bg-gradient-to-r from-primary-800 via-primary-700 to-emerald-900 text-white p-8 sm:p-12 shadow-xl border border-primary-600/30">
      <div class="relative z-10 max-w-2xl space-y-4">
        <div class="inline-flex items-center gap-2 px-3 py-1.5 bg-white/10 backdrop-blur-md rounded-full text-xs font-bold text-accent-300">
          <span class="w-2 h-2 rounded-full bg-accent-400 animate-pulse"></span>
          <span>مجله سبک زندگی، تغذیه و سلامت {{ storeName }}</span>
        </div>

        <h1 class="text-2xl sm:text-4xl md:text-5xl font-black text-white tracking-tight leading-tight">
          خواندنی‌ها و راهنمای خرید سوپرمارکت
        </h1>

        <p class="text-primary-100 text-sm sm:text-base leading-relaxed max-w-xl">
          تازه‌ترین مقالات تخصصی، دستورهای پخت سنتی و اصیل ایرانی، راهنمای تشخیص اصالت برنج و حبوبات، و رازهای حفظ طراوت سبزیجات و لبنیات روز.
        </p>

        <!-- Search Bar -->
        <div class="pt-2 max-w-md">
          <form @submit.prevent="handleSearch" class="relative flex items-center">
            <input
              v-model="searchQuery"
              type="text"
              placeholder="جستجو در مقالات مجله..."
              class="w-full bg-white text-slate-800 placeholder-slate-400 text-sm rounded-2xl py-3.5 pr-11 pl-24 focus:outline-none shadow-lg focus:ring-2 focus:ring-accent-400 transition"
            />
            <div class="absolute right-3.5 text-slate-400">
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
              </svg>
            </div>
            <button
              type="submit"
              class="absolute left-1.5 px-4 py-2 bg-primary-600 hover:bg-primary-500 text-white text-xs font-bold rounded-xl transition shadow"
            >
              جستجو
            </button>
          </form>
        </div>
      </div>

      <!-- Decorative Background Glow -->
      <div class="absolute -left-10 -bottom-10 w-96 h-96 bg-primary-500/20 rounded-full blur-3xl pointer-events-none"></div>
    </div>

    <!-- Category Filter Pills Bar -->
    <div class="flex items-center justify-between flex-wrap gap-4 border-b border-slate-200 pb-5">
      <div class="flex items-center gap-2 overflow-x-auto pb-2 scrollbar-none w-full sm:w-auto">
        <button
          @click="handleCategoryChange('')"
          class="px-4 py-2 rounded-2xl text-xs font-bold transition flex-shrink-0"
          :class="!selectedCategory ? 'bg-primary-600 text-white shadow-md shadow-primary-600/30' : 'bg-slate-100 text-slate-700 hover:bg-slate-200'"
        >
          همه مقالات
          <span class="ms-1 px-1.5 py-0.5 rounded-full text-[10px]" :class="!selectedCategory ? 'bg-white/20' : 'bg-slate-200'">
            {{ totalCount }}
          </span>
        </button>

        <button
          v-for="cat in categories"
          :key="cat.name"
          @click="handleCategoryChange(cat.name)"
          class="px-4 py-2 rounded-2xl text-xs font-bold transition flex-shrink-0"
          :class="selectedCategory === cat.name ? 'bg-primary-600 text-white shadow-md shadow-primary-600/30' : 'bg-slate-100 text-slate-700 hover:bg-slate-200'"
        >
          {{ cat.name }}
          <span class="ms-1 px-1.5 py-0.5 rounded-full text-[10px]" :class="selectedCategory === cat.name ? 'bg-white/20' : 'bg-slate-200'">
            {{ cat.count }}
          </span>
        </button>
      </div>

      <!-- Sorting -->
      <div class="flex items-center gap-2 text-xs font-medium text-slate-500">
        <span>مرتب‌سازی:</span>
        <select
          v-model="sortBy"
          @change="handleSearch"
          class="bg-slate-100 text-slate-800 text-xs font-bold rounded-xl py-2 px-3 border-transparent focus:border-primary-500 focus:bg-white focus:outline-none"
        >
          <option value="newest">جدیدترین مقالات</option>
          <option value="views">پربازدیدترین‌ها</option>
          <option value="oldest">قدیمی‌ترین‌ها</option>
          <option value="title">عنوان (الفبا)</option>
        </select>
      </div>
    </div>

    <!-- Featured Article (Hero Spotlight) -->
    <div v-if="featuredArticle" class="mb-12">
      <NuxtLink
        :to="`/blog/${featuredArticle.slug}`"
        class="group grid grid-cols-1 lg:grid-cols-12 gap-6 bg-white rounded-3xl border border-slate-200 overflow-hidden shadow-sm hover:shadow-2xl transition-all duration-300 block"
      >
        <!-- Large Featured Image -->
        <div class="lg:col-span-7 aspect-[16/10] overflow-hidden bg-slate-100 relative">
          <img
            :src="featuredArticle.featuredImageUrl || '/images/placeholder.svg'"
            :alt="featuredArticle.imageAlt || featuredArticle.title"
            width="1200"
            height="750"
            class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-700"
          />
          <div class="absolute top-4 right-4 bg-primary-600 text-white text-xs font-extrabold px-3 py-1.5 rounded-xl shadow-lg flex items-center gap-1.5">
            <svg class="w-4 h-4 text-accent-300" fill="currentColor" viewBox="0 0 20 20">
              <path d="M9.049 2.927c.3-.921 1.603-.921 1.902 0l1.07 3.292a1 1 0 00.95.69h3.462c.969 0 1.371 1.24.588 1.81l-2.8 2.034a1 1 0 00-.364 1.118l1.07 3.292c.3.921-.755 1.688-1.54 1.118l-2.8-2.034a1 1 0 00-1.175 0l-2.8 2.034c-.784.57-1.838-.197-1.539-1.118l1.07-3.292a1 1 0 00-.364-1.118L2.98 8.72c-.783-.57-.38-1.81.588-1.81h3.461a1 1 0 00.951-.69l1.07-3.292z" />
            </svg>
            <span>مقاله برگزیده</span>
          </div>
        </div>

        <!-- Featured Content -->
        <div class="lg:col-span-5 p-6 sm:p-8 flex flex-col justify-between">
          <div class="space-y-4">
            <div class="flex items-center gap-3">
              <span class="text-xs font-bold text-primary-700 bg-primary-50 px-3 py-1 rounded-lg">
                {{ featuredArticle.category }}
              </span>
              <span class="text-xs text-slate-400">•</span>
              <span class="text-xs text-slate-500 font-medium">
                {{ featuredArticle.readingTimeMinutes }} دقیقه مطالعه
              </span>
            </div>

            <h2 class="text-xl sm:text-2xl md:text-3xl font-extrabold text-slate-900 group-hover:text-primary-600 transition-colors leading-snug">
              {{ featuredArticle.title }}
            </h2>

            <p class="text-slate-600 text-sm sm:text-base leading-relaxed line-clamp-3">
              {{ featuredArticle.summary }}
            </p>
          </div>

          <div class="pt-6 mt-6 border-t border-slate-100 flex items-center justify-between">
            <div class="flex items-center gap-2.5">
              <div class="w-9 h-9 rounded-full bg-primary-100 text-primary-700 flex items-center justify-center font-bold text-xs">
                {{ featuredArticle.author?.[0] || 'ت' }}
              </div>
              <div class="flex flex-col">
                <span class="text-xs font-bold text-slate-800">{{ featuredArticle.author }}</span>
                <span class="text-[11px] text-slate-400">{{ formatDate(featuredArticle.publishedAtUtc) }}</span>
              </div>
            </div>

            <span class="inline-flex items-center gap-1.5 text-xs font-bold text-primary-600 group-hover:text-primary-700 group-hover:translate-x-[-4px] transition-transform">
              <span>مطالعه کامل</span>
              <span class="text-base">←</span>
            </span>
          </div>
        </div>
      </NuxtLink>
    </div>

    <!-- Articles Grid Section -->
    <div>
      <div v-if="gridArticles.length > 0" class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
        <NuxtLink
          v-for="art in gridArticles"
          :key="art.id"
          :to="`/blog/${art.slug}`"
          class="group bg-white rounded-3xl border border-slate-200 overflow-hidden shadow-sm hover:shadow-xl hover:-translate-y-1 transition-all duration-300 flex flex-col"
        >
          <!-- Article Image with 4:3 Ratio -->
          <div class="aspect-[4/3] w-full overflow-hidden bg-slate-100 relative">
            <img
              :src="art.featuredImageUrl || '/images/placeholder.svg'"
              :alt="art.imageAlt || art.title"
              width="600"
              height="450"
              loading="lazy"
              decoding="async"
              class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500"
            />
            <span class="absolute top-3 right-3 bg-white/95 backdrop-blur-md text-primary-800 text-[11px] font-black px-2.5 py-1 rounded-xl shadow-sm">
              {{ art.category }}
            </span>
          </div>

          <!-- Body -->
          <div class="p-5 sm:p-6 flex flex-col flex-1">
            <div class="flex items-center justify-between text-[11px] text-slate-400 font-medium mb-2.5">
              <span>{{ art.readingTimeMinutes }} دقیقه مطالعه</span>
              <span>{{ formatDate(art.publishedAtUtc) }}</span>
            </div>

            <h3 class="text-base font-bold text-slate-900 group-hover:text-primary-700 transition leading-snug line-clamp-2 mb-2">
              {{ art.title }}
            </h3>

            <p class="text-xs text-slate-500 line-clamp-2 leading-relaxed mb-4">
              {{ art.summary }}
            </p>

            <div class="mt-auto pt-3.5 border-t border-slate-100 flex items-center justify-between text-xs">
              <span class="text-slate-500 font-medium text-[11px]">نویسنده: {{ art.author }}</span>
              <div class="font-bold text-primary-600 group-hover:text-primary-700 flex items-center gap-1">
                <span>مطالعه مقاله</span>
                <span>←</span>
              </div>
            </div>
          </div>
        </NuxtLink>
      </div>

      <!-- Empty State -->
      <div v-else-if="!pending" class="text-center py-16 bg-slate-50 rounded-3xl border border-slate-200">
        <div class="max-w-md mx-auto space-y-3">
          <div class="w-16 h-16 rounded-2xl bg-primary-100 text-primary-600 mx-auto flex items-center justify-center">
            <svg class="w-8 h-8" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 20H5a2 2 0 01-2-2V6a2 2 0 012-2h10a2 2 0 012 2v1m2 13a2 2 0 01-2-2V7m2 13a2 2 0 002-2V9a2 2 0 00-2-2h-2m-4-3H9M7 16h6M7 8h6v4H7V8z" />
            </svg>
          </div>
          <h3 class="text-lg font-bold text-slate-800">مقاله‌ای در این بخش یافت نشد</h3>
          <p class="text-xs text-slate-500">
            می‌توانید فیلتر دسته‌بندی را تغییر دهید یا عبارت دیگری را جستجو فرمایید.
          </p>
          <button
            @click="handleCategoryChange('')"
            class="px-5 py-2.5 bg-primary-600 hover:bg-primary-500 text-white rounded-xl text-xs font-bold transition shadow"
          >
            مشاهده همه مقالات
          </button>
        </div>
      </div>
    </div>

    <!-- Pagination -->
    <div v-if="totalPages > 1" class="pt-6">
      <Pagination
        :current-page="currentPage"
        :total-pages="totalPages"
        @page-change="handlePageChange"
      />
    </div>
  </div>
</template>
