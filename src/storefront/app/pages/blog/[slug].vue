<script setup lang="ts">
import type { StorefrontArticleDetailDto } from '~/types/api'

const route = useRoute()
const router = useRouter()
const config = useRuntimeConfig()
const api = useApi()
const { setPageSeo } = useSeo()
const { storeName, formatStoreText } = useStoreSettings()

const slug = computed(() => (route.params.slug as string)?.toLowerCase() || '')

// Fetch Article Detail from backend
const { data: article } = await useAsyncData(
  `article-${slug.value}`,
  async () => {
    try {
      const res = await api.get<StorefrontArticleDetailDto>(`/api/v1/storefront/cms/articles/${slug.value}`, { lang: 'fa' })
      return res || null
    } catch {
      return null
    }
  }
)

if (!article.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'مقاله مورد نظر یافت نشد یا هنوز منتشر نشده است.',
    fatal: true
  })
}

// SEO & Structured Data for Article
const currentArt = computed(() => article.value)

if (article.value) {
  setPageSeo({
    title: formatStoreText(article.value.metaTitle) || article.value.title,
    description: article.value.metaDescription || article.value.summary || article.value.title,
    canonicalPath: article.value.canonicalUrl || `/blog/${article.value.slug}`,
    image: article.value.featuredImageUrl,
    type: 'article',
    article: article.value,
    breadcrumbs: [
      { name: 'صفحه اصلی', path: '/' },
      { name: 'مجله و راهنمای خرید', path: '/blog' },
      { name: article.value.category, path: `/blog?category=${encodeURIComponent(article.value.category)}` },
      { name: article.value.title, path: `/blog/${article.value.slug}` }
    ]
  })
}

// Social Sharing Helpers
const copySuccess = ref(false)
const shareUrl = computed(() => {
  if (import.meta.client) {
    return window.location.href
  }
  return `${config.public.siteUrl}/blog/${currentArt.value.slug}`
})

const handleCopyLink = async () => {
  if (import.meta.client && navigator.clipboard) {
    await navigator.clipboard.writeText(shareUrl.value)
    copySuccess.value = true
    setTimeout(() => {
      copySuccess.value = false
    }, 2500)
  }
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

const tagsList = computed(() => {
  if (!currentArt.value.tags) return []
  return currentArt.value.tags.split(',').map((t) => t.trim()).filter(Boolean)
})
</script>

<template>
  <article v-if="currentArt" class="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">
    <!-- Breadcrumbs Navigation -->
    <Breadcrumbs
      :items="[
        { name: 'صفحه اصلی', path: '/' },
        { name: 'مجله و راهنمای خرید', path: '/blog' },
        { name: currentArt.category, path: `/blog?category=${encodeURIComponent(currentArt.category)}` },
        { name: currentArt.title, path: `/blog/${currentArt.slug}` }
      ]"
    />

    <!-- Header Section -->
    <header class="space-y-4">
      <div class="flex items-center gap-3 flex-wrap">
        <NuxtLink
          :to="`/blog?category=${encodeURIComponent(currentArt.category)}`"
          class="px-3.5 py-1.5 bg-primary-50 text-primary-700 hover:bg-primary-100 rounded-xl text-xs font-black transition"
        >
          {{ currentArt.category }}
        </NuxtLink>
        <span class="text-xs text-slate-300">•</span>
        <span class="text-xs font-semibold text-slate-500 flex items-center gap-1">
          <svg class="w-4 h-4 text-slate-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
          </svg>
          <span>{{ currentArt.readingTimeMinutes }} دقیقه زمان مطالعه</span>
        </span>
        <span class="text-xs text-slate-300">•</span>
        <span class="text-xs text-slate-500 font-medium">
          {{ formatDate(currentArt.publishedAtUtc) }}
        </span>
      </div>

      <!-- Article Title -->
      <h1 class="text-2xl sm:text-4xl md:text-5xl font-black text-slate-900 leading-tight sm:leading-tight">
        {{ currentArt.title }}
      </h1>

      <!-- Author and Meta Row -->
      <div class="pt-2 flex flex-wrap items-center justify-between gap-4 border-b border-slate-200 pb-5">
        <div class="flex items-center gap-3">
          <div class="w-11 h-11 rounded-2xl bg-gradient-to-tr from-primary-600 to-emerald-500 text-white flex items-center justify-center font-black text-sm shadow-md">
            {{ currentArt.author?.[0] || 'ت' }}
          </div>
          <div>
            <div class="text-xs sm:text-sm font-bold text-slate-900">
              نویسنده: {{ formatStoreText(currentArt.author) }}
            </div>
            <div class="text-[11px] text-slate-400">
              تحریریه تخصصی {{ storeName }}
            </div>
          </div>
        </div>

        <!-- Social Share & Actions -->
        <div class="flex items-center gap-2">
          <button
            @click="handleCopyLink"
            class="px-3 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-xl text-xs font-bold transition flex items-center gap-1.5 shadow-sm"
            title="کپی لینک مقاله"
          >
            <svg v-if="!copySuccess" class="w-4 h-4 text-slate-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 16H6a2 2 0 01-2-2V6a2 2 0 012-2h8a2 2 0 012 2v2m-6 12h8a2 2 0 002-2v-8a2 2 0 00-2-2h-8a2 2 0 00-2 2v8a2 2 0 002 2z" />
            </svg>
            <svg v-else class="w-4 h-4 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
            </svg>
            <span>{{ copySuccess ? 'لینک کپی شد!' : 'اشتراک‌گذاری' }}</span>
          </button>

          <!-- Telegram Share -->
          <a
            :href="`https://t.me/share/url?url=${encodeURIComponent(shareUrl)}&text=${encodeURIComponent(currentArt.title)}`"
            target="_blank"
            rel="noopener noreferrer"
            aria-label="اشتراک در تلگرام"
            class="w-8 h-8 rounded-xl bg-slate-100 hover:bg-sky-50 hover:text-sky-600 text-slate-600 flex items-center justify-center transition"
          >
            <svg class="w-4 h-4" fill="currentColor" viewBox="0 0 24 24">
              <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm4.64 6.8c-.15 1.58-.8 5.42-1.13 7.19-.14.75-.42 1-.68 1.03-.58.05-1.02-.38-1.58-.75-.88-.58-1.38-.94-2.23-1.5-.99-.65-.35-1.01.22-1.59.15-.15 2.71-2.48 2.76-2.69a.2.2 0 00-.05-.18c-.06-.05-.14-.03-.21-.02-.09.02-1.49.95-4.22 2.79-.4.27-.76.41-1.08.4-.36-.01-1.04-.2-1.55-.37-.63-.2-1.12-.31-1.08-.66.02-.18.27-.36.74-.55 2.92-1.27 4.86-2.11 5.83-2.51 2.78-1.16 3.35-1.36 3.73-1.36.08 0 .27.02.39.12.1.08.13.19.14.27-.01.06.01.24 0 .38z"/>
            </svg>
          </a>

          <!-- WhatsApp Share -->
          <a
            :href="`https://api.whatsapp.com/send?text=${encodeURIComponent(currentArt.title + ' ' + shareUrl)}`"
            target="_blank"
            rel="noopener noreferrer"
            aria-label="اشتراک در واتساپ"
            class="w-8 h-8 rounded-xl bg-slate-100 hover:bg-emerald-50 hover:text-emerald-600 text-slate-600 flex items-center justify-center transition"
          >
            <svg class="w-4 h-4" fill="currentColor" viewBox="0 0 24 24">
              <path d="M12.04 2c-5.46 0-9.91 4.45-9.91 9.91 0 1.75.46 3.45 1.32 4.95L2.05 22l5.25-1.38c1.45.79 3.08 1.21 4.74 1.21 5.46 0 9.91-4.45 9.91-9.91 0-2.65-1.03-5.14-2.9-7.01A9.816 9.816 0 0012.04 2m.01 1.67c2.2 0 4.26.86 5.82 2.42a8.225 8.225 0 012.41 5.83c0 4.54-3.7 8.24-8.24 8.24-1.48 0-2.93-.4-4.2-1.15l-.3-.18-3.12.82.83-3.04-.2-.31a8.196 8.196 0 01-1.26-4.38c0-4.54 3.7-8.24 8.24-8.24m4.52 11.66c-.19-.09-1.12-.55-1.29-.62-.17-.06-.3-.09-.43.09-.12.19-.49.62-.6.75-.11.12-.23.14-.42.05-.19-.09-.8-.29-1.53-.94-.57-.51-.95-1.14-1.06-1.33-.11-.19-.01-.29.08-.38.08-.09.19-.23.28-.35.09-.12.13-.2.19-.33.06-.13.03-.25-.01-.34-.05-.09-.43-1.04-.59-1.42-.16-.38-.32-.32-.44-.33h-.37c-.13 0-.34.05-.52.24-.18.19-.69.67-.69 1.64s.71 1.9 1.8 1.9c.09 0 1.73 2.65 4.19 3.71.59.25 1.05.4 1.41.51.59.19 1.13.16 1.56.1.47-.07 1.45-.59 1.66-1.16.2-.57.2-1.06.14-1.16-.06-.1-.19-.15-.38-.24z"/>
            </svg>
          </a>
        </div>
      </div>

      <!-- Excerpt / Intro Callout Box -->
      <div v-if="currentArt.summary" class="bg-gradient-to-r from-primary-50 to-emerald-50/60 p-6 rounded-3xl border-r-4 border-primary-600 text-slate-700 text-sm sm:text-base leading-relaxed">
        <span class="font-black text-primary-800 block mb-1">خلاصه راهنما:</span>
        {{ currentArt.summary }}
      </div>
    </header>

    <!-- Featured Image -->
    <div v-if="currentArt.featuredImageUrl" class="rounded-3xl overflow-hidden shadow-xl border border-slate-200 aspect-[16/9] bg-slate-900">
      <img
        :src="currentArt.featuredImageUrl"
        :alt="currentArt.imageAlt || currentArt.title"
        width="1200"
        height="675"
        fetchpriority="high"
        loading="eager"
        decoding="async"
        class="w-full h-full object-cover"
      />
    </div>

    <!-- Article Content (Sanitized Rich-Text Body) -->
    <section class="article-body prose prose-slate max-w-none text-slate-800 leading-loose text-base sm:text-lg">
      <div v-html="currentArt.content"></div>
    </section>

    <!-- Tags Row -->
    <div v-if="tagsList.length > 0" class="pt-6 border-t border-slate-200">
      <div class="flex items-center gap-2 flex-wrap">
        <span class="text-xs font-bold text-slate-500">برچسب‌ها:</span>
        <span
          v-for="tag in tagsList"
          :key="tag"
          class="px-3 py-1 bg-slate-100 text-slate-700 rounded-xl text-xs font-semibold hover:bg-slate-200 transition"
        >
          # {{ tag }}
        </span>
      </div>
    </div>

    <!-- Back to Magazine Banner -->
    <div class="bg-slate-50 rounded-3xl p-6 sm:p-8 border border-slate-200 flex flex-col sm:flex-row items-center justify-between gap-4">
      <div>
        <h4 class="text-base font-extrabold text-slate-900">علاقه‌مند به مقالات بیشتر هستید؟</h4>
        <p class="text-xs text-slate-500 mt-1">
          در مجله {{ storeName }} صدها راهنمای خرید و دستور پخت ایرانی و ترفندهای خانه‌داری در دسترس شماست.
        </p>
      </div>

      <NuxtLink
        to="/blog"
        class="px-6 py-3 bg-primary-600 hover:bg-primary-500 text-white font-bold text-xs rounded-2xl shadow-md transition flex items-center gap-2 flex-shrink-0"
      >
        <span>مشاهده سایر مقالات مجله</span>
        <span>←</span>
      </NuxtLink>
    </div>

    <!-- Related Articles Section -->
    <section v-if="currentArt.relatedArticles && currentArt.relatedArticles.length > 0" class="pt-8 border-t border-slate-200 space-y-6">
      <div class="flex items-center justify-between">
        <div>
          <h3 class="text-xl font-black text-slate-900">مقالات مرتبط و پیشنهادی</h3>
          <p class="text-xs text-slate-500 mt-1">خواندنی‌های منتخب مرتبط با موضوع این مقاله</p>
        </div>
        <NuxtLink to="/blog" class="text-xs font-bold text-primary-600 hover:text-primary-700 transition">
          همه مطالب ←
        </NuxtLink>
      </div>

      <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
        <NuxtLink
          v-for="rel in currentArt.relatedArticles"
          :key="rel.id"
          :to="`/blog/${rel.slug}`"
          class="group bg-white rounded-2xl border border-slate-200/80 overflow-hidden shadow-sm hover:shadow-xl hover:-translate-y-1 transition-all duration-300 flex flex-col"
        >
          <div class="aspect-[4/3] w-full overflow-hidden bg-slate-100 relative">
            <img
              :src="rel.featuredImageUrl || '/images/placeholder.svg'"
              :alt="rel.imageAlt || rel.title"
              width="400"
              height="300"
              loading="lazy"
              class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500"
            />
            <span class="absolute top-2.5 right-2.5 bg-white/95 backdrop-blur-md text-primary-800 text-[10px] font-black px-2 py-0.5 rounded-lg shadow-sm">
              {{ rel.category }}
            </span>
          </div>

          <div class="p-3.5 flex flex-col flex-1">
            <span class="text-[10px] text-slate-400 font-medium mb-1.5">{{ rel.readingTimeMinutes }} دقیقه مطالعه</span>
            <h4 class="text-xs sm:text-sm font-bold text-slate-900 group-hover:text-primary-700 transition line-clamp-2 leading-snug mb-2">
              {{ rel.title }}
            </h4>
            <div class="mt-auto pt-2 border-t border-slate-100 flex items-center justify-between text-[11px] font-bold text-primary-600">
              <span>مطالعه</span>
              <span>←</span>
            </div>
          </div>
        </NuxtLink>
      </div>
    </section>
  </article>
</template>

<style scoped>
.article-body :deep(h2) {
  font-size: 1.5rem;
  font-weight: 800;
  color: #0f172a;
  margin-top: 2.2rem;
  margin-bottom: 1rem;
  line-height: 1.4;
  position: relative;
  padding-right: 0.8rem;
  border-right: 4px solid #16a34a;
}

.article-body :deep(h3) {
  font-size: 1.25rem;
  font-weight: 700;
  color: #1e293b;
  margin-top: 1.8rem;
  margin-bottom: 0.8rem;
  line-height: 1.5;
}

.article-body :deep(p) {
  margin-bottom: 1.25rem;
  line-height: 2.1;
  color: #334155;
}

.article-body :deep(ul) {
  list-style-type: disc;
  padding-right: 1.75rem;
  margin-bottom: 1.5rem;
}

.article-body :deep(ol) {
  list-style-type: decimal;
  padding-right: 1.75rem;
  margin-bottom: 1.5rem;
}

.article-body :deep(li) {
  margin-bottom: 0.5rem;
  line-height: 2;
  color: #334155;
}

.article-body :deep(blockquote) {
  background-color: #f8fafc;
  border-right: 4px solid #16a34a;
  padding: 1.2rem 1.5rem;
  border-radius: 1rem;
  margin: 1.75rem 0;
  font-style: normal;
  color: #1e293b;
  box-shadow: 0 1px 3px 0 rgba(0, 0, 0, 0.05);
}

.article-body :deep(strong) {
  color: #0f172a;
  font-weight: 700;
}

.article-body :deep(a) {
  color: #16a34a;
  text-decoration: underline;
  font-weight: 600;
}

.article-body :deep(img) {
  border-radius: 1.5rem;
  margin: 2rem 0;
  box-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.1);
}
</style>
