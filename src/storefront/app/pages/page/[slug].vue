<script setup lang="ts">
import type { StorefrontCmsPageDto } from '~/types/api'

const route = useRoute()
const slug = computed(() => route.params.slug as string)
const api = useApi()
const { setPageSeo } = useSeo()

// Fetch CMS Page with full SSR
const { data: page, error } = await useAsyncData<StorefrontCmsPageDto | null>(
  `cms-page-${slug.value}`,
  async () => {
    try {
      return await api.get<StorefrontCmsPageDto>(`/api/v1/storefront/cms/pages/${slug.value}`, {
        lang: 'fa'
      })
    } catch {
      return null
    }
  }
)

// Fallback static dictionary if backend database has not been seeded yet
const staticFallback: Record<string, { title: string; content: string; description: string }> = {
  'about-us': {
    title: 'درباره ما',
    description: 'آشنایی با تاریخچه، اهداف و مأموریت فروشگاه آنلاین ما در ارائه بهترین خدمات تجارت الکترونیک.',
    content: `
      <p class="leading-relaxed mb-4">فروشگاه آنلاین ما با هدف ایجاد بستری امن، سریع و لذت‌بخش برای خرید انواع کالاهای اصل و باکیفیت بنیان نهاده شده است.</p>
      <h3 class="text-base font-bold text-slate-800 mb-2">اصول کاری ما:</h3>
      <ul class="list-disc list-inside space-y-2 mb-4">
        <li>تضمین ۱۰۰٪ اصالت و سلامت تمامی کالاها</li>
        <li>سرعت بالا در پردازش و تحویل سفارش‌ها</li>
        <li>پشتیبانی همه‌روزه و پاسخگویی مسئولانه به مشتریان</li>
        <li>شفافیت کامل در قیمت‌گذاری و مالیات</li>
      </ul>
    `
  },
  'privacy-policy': {
    title: 'سیاست حفظ حریم خصوصی',
    description: 'قوانین و رویه‌های ما در حفاظت از اطلاعات شخصی و محرمانه کاربران فروشگاه.',
    content: `
      <p class="leading-relaxed mb-4">ما به حریم خصوصی کاربران خود نهایت احترام را می‌گذاریم. اطلاعات ثبت‌شده توسط کاربران صرفاً جهت پردازش سفارش‌ها مورد استفاده قرار می‌گیرد.</p>
    `
  },
  'terms': {
    title: 'شرایط و قوانین استفاده',
    description: 'مقررات عمومی و حقوقی حاکم بر خرید و تعاملات کاربران در فروشگاه اینترنتی.',
    content: `
      <p class="leading-relaxed mb-4">ورود کاربران به وب‌سایت و ثبت سفارش به معنای آگاهی کامل و پذیرش شرایط و قوانین فروشگاه است.</p>
    `
  },
  'faq': {
    title: 'پرسش‌های متداول',
    description: 'پاسخ به سوالات متداول خریداران پیرامون سفارش، نحوه پرداخت و پیگیری مرسولات.',
    content: `
      <div class="space-y-4">
        <div class="border border-slate-100 p-4 rounded-2xl bg-slate-50">
          <h4 class="font-bold text-slate-800 mb-1">چگونه سفارش خود را پیگیری کنم؟</h4>
          <p class="text-xs text-slate-600">پس از ارسال کالا، کد رهگیری پستی پیامک شده و در بخش «سفارش‌های من» قابل مشاهده است.</p>
        </div>
      </div>
    `
  }
}

const activePage = computed(() => {
  if (page.value) {
    return {
      title: page.value.title,
      content: page.value.content,
      description: page.value.metaDescription || page.value.title,
      metaTitle: page.value.metaTitle,
      canonicalUrl: page.value.canonicalUrl,
      robotsNoIndex: page.value.robotsNoIndex
    }
  }

  const fallback = staticFallback[slug.value]
  if (fallback) {
    return {
      title: fallback.title,
      content: fallback.content,
      description: fallback.description,
      metaTitle: undefined,
      canonicalUrl: undefined,
      robotsNoIndex: false
    }
  }

  return null
})

if (!activePage.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'صفحه مورد نظر یافت نشد.',
    fatal: true
  })
}

// Dynamic SEO setup
setPageSeo({
  title: activePage.value.metaTitle || activePage.value.title,
  description: activePage.value.description,
  canonicalPath: activePage.value.canonicalUrl || `/page/${slug.value}`,
  noindex: activePage.value.robotsNoIndex,
  type: 'article',
  breadcrumbs: [
    { name: 'صفحه اصلی', path: '/' },
    { name: activePage.value.title, path: `/page/${slug.value}` }
  ]
})
</script>

<template>
  <div v-if="activePage" class="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-10 space-y-8">
    <Breadcrumbs
      :items="[
        { name: 'صفحه اصلی', path: '/' },
        { name: activePage.title, path: `/page/${slug}` }
      ]"
    />

    <article class="bg-white rounded-3xl p-8 sm:p-12 shadow-sm border border-slate-100">
      <header class="border-b border-slate-100 pb-6 mb-8">
        <h1 class="text-2xl sm:text-3xl font-black text-slate-900 tracking-tight">
          {{ activePage.title }}
        </h1>
        <p class="text-slate-500 text-sm mt-2 leading-relaxed">
          {{ activePage.description }}
        </p>
      </header>

      <div
        class="prose prose-slate max-w-none text-slate-700 leading-relaxed text-sm sm:text-base space-y-4"
        v-html="activePage.content"
      />
    </article>
  </div>
</template>
