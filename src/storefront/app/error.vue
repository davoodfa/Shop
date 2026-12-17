<script setup lang="ts">
import type { NuxtError } from '#app'

const props = defineProps<{
  error: NuxtError
}>()

const { storeName } = useStoreSettings()

const isNotFound = computed(() => props.error?.statusCode === 404)

const handleError = () => {
  clearError({ redirect: '/' })
}
</script>

<template>
  <div class="min-h-screen flex flex-col bg-slate-50 text-slate-900 font-sans" dir="rtl">
    <!-- Clean, store-independent header for error page to prevent hydration crashes -->
    <header class="bg-white border-b border-slate-200 py-4 px-6 shadow-sm">
      <div class="max-w-7xl mx-auto flex items-center justify-between">
        <NuxtLink to="/" class="flex items-center gap-3 group">
          <div class="w-10 h-10 rounded-2xl bg-primary-600 flex items-center justify-center text-white shadow-md group-hover:scale-105 transition-transform">
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z" />
            </svg>
          </div>
          <span class="font-extrabold text-lg text-slate-900 group-hover:text-primary-700 transition">{{ storeName }}</span>
        </NuxtLink>
        <NuxtLink to="/" class="text-xs sm:text-sm font-bold text-primary-600 hover:text-primary-700 transition">
          صفحه اصلی
        </NuxtLink>
      </div>
    </header>

    <main class="flex-1 flex items-center justify-center p-6">
      <div class="max-w-md w-full bg-white rounded-3xl p-8 border border-slate-100 shadow-xl text-center">
        <div class="w-20 h-20 bg-primary-50 text-primary-600 rounded-3xl flex items-center justify-center mx-auto mb-6 text-3xl font-extrabold shadow-inner">
          {{ error.statusCode || '۴۰۴' }}
        </div>

        <h1 class="text-xl font-extrabold text-slate-800 mb-2">
          {{ isNotFound ? 'صفحه یا مقاله مورد نظر یافت نشد' : 'خطایی در بارگذاری صفحه رخ داد' }}
        </h1>

        <p class="text-sm text-slate-500 mb-6 leading-relaxed">
          {{ isNotFound ? 'ممکن است آدرس وارد شده تغییر کرده باشد یا این مقاله هنوز منتشر نشده باشد.' : (error.message || 'مشکلی در ارتباط با سرور رخ داده است. لطفاً مجدداً تلاش کنید.') }}
        </p>

        <div class="flex flex-col sm:flex-row gap-3 justify-center">
          <button
            @click="handleError"
            class="py-3 px-6 bg-primary-600 hover:bg-primary-700 text-white font-bold text-sm rounded-2xl shadow-lg shadow-primary-600/20 transition duration-200"
          >
            بازگشت به صفحه اصلی
          </button>
          <NuxtLink
            to="/blog"
            class="py-3 px-6 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-sm rounded-2xl transition duration-200"
          >
            مشاهده مجله و مقالات
          </NuxtLink>
        </div>
      </div>
    </main>

    <!-- Clean footer -->
    <footer class="bg-white border-t border-slate-200 py-6 text-center text-xs text-slate-500">
      © ۱۴۰۳ تمامی حقوق متعلق به {{ storeName }} می‌باشد.
    </footer>
  </div>
</template>
