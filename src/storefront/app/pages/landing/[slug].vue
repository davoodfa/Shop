<script setup lang="ts">
import type { StorefrontLandingPageDto } from '~/types/api'

const route = useRoute()
const slug = computed(() => route.params.slug as string)
const api = useApi()
const { setPageSeo } = useSeo()

// Fetch Landing Page with full SSR
const { data: landing, error } = await useAsyncData<StorefrontLandingPageDto | null>(
  `landing-page-${slug.value}`,
  async () => {
    try {
      return await api.get<StorefrontLandingPageDto>(`/api/v1/storefront/cms/landing-pages/${slug.value}`, {
        lang: 'fa'
      })
    } catch {
      return null
    }
  }
)

if (!landing.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'صفحه فرود مورد نظر یافت نشد.',
    fatal: true
  })
}

// SEO
setPageSeo({
  title: landing.value.metaTitle || landing.value.title,
  description: landing.value.metaDescription || landing.value.heroSubtitle || landing.value.title,
  canonicalPath: landing.value.canonicalUrl || `/landing/${slug.value}`,
  noindex: landing.value.robotsNoIndex,
  image: landing.value.heroImageUrl,
  type: 'website'
})
</script>

<template>
  <div v-if="landing" class="pb-16 space-y-12">
    <!-- Hero Section -->
    <section class="relative bg-gradient-to-l from-indigo-900 via-blue-900 to-slate-900 text-white overflow-hidden py-16 sm:py-24">
      <div v-if="landing.heroImageUrl" class="absolute inset-0 opacity-20">
        <img :src="landing.heroImageUrl" :alt="landing.title" class="w-full h-full object-cover" />
      </div>

      <div class="relative max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 text-center space-y-6">
        <span class="inline-block px-4 py-1.5 bg-blue-500/20 border border-blue-400/30 rounded-full text-xs font-bold text-blue-300">
          {{ landing.title }}
        </span>

        <h1 class="text-3xl sm:text-5xl md:text-6xl font-black tracking-tight leading-tight">
          {{ landing.heroTitle || landing.title }}
        </h1>

        <p v-if="landing.heroSubtitle" class="text-slate-300 text-base sm:text-xl max-w-2xl mx-auto leading-relaxed">
          {{ landing.heroSubtitle }}
        </p>

        <div v-if="landing.ctaText" class="pt-4">
          <NuxtLink
            :to="landing.ctaUrl || '/products'"
            class="inline-block px-8 py-4 bg-blue-600 hover:bg-blue-500 text-white font-extrabold text-lg rounded-2xl shadow-xl transition-transform hover:-translate-y-0.5"
          >
            {{ landing.ctaText }}
          </NuxtLink>
        </div>
      </div>
    </section>

    <!-- Custom Content Body -->
    <div class="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8">
      <div
        class="bg-white rounded-3xl p-8 sm:p-12 shadow-sm border border-slate-100 prose prose-slate max-w-none text-slate-700 leading-relaxed"
        v-html="landing.contentHtml"
      />
    </div>
  </div>
</template>
