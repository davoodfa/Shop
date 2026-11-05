<script setup lang="ts">
import type { NuxtError } from '#app'

const props = defineProps<{
  error: NuxtError
}>()

const isNotFound = computed(() => props.error?.statusCode === 404)

const handleError = () => {
  clearError({ redirect: '/' })
}
</script>

<template>
  <div class="min-h-screen flex flex-col bg-slate-50 text-slate-900 font-sans" dir="rtl">
    <TheHeader />

    <main class="flex-1 flex items-center justify-center p-6">
      <div class="max-w-md w-full bg-white rounded-3xl p-8 border border-slate-100 shadow-xl text-center">
        <div class="w-20 h-20 bg-blue-50 text-blue-600 rounded-3xl flex items-center justify-center mx-auto mb-6 text-3xl font-extrabold shadow-inner">
          {{ error.statusCode || '500' }}
        </div>

        <h1 class="text-xl font-extrabold text-slate-800 mb-2">
          {{ isNotFound ? 'صفحه مورد نظر یافت نشد' : 'خطایی در بارگذاری صفحه رخ داد' }}
        </h1>

        <p class="text-sm text-slate-500 mb-6 leading-relaxed">
          {{ isNotFound ? 'ممکن است آدرس وارد شده تغییر کرده باشد یا این صفحه حذف شده باشد.' : (error.message || 'مشکلی در ارتباط با سرور رخ داده است. لطفاً مجدداً تلاش کنید.') }}
        </p>

        <button
          @click="handleError"
          class="w-full py-3 px-6 bg-blue-600 hover:bg-blue-700 text-white font-bold rounded-2xl shadow-lg shadow-blue-500/20 transition duration-200"
        >
          بازگشت به صفحه اصلی
        </button>
      </div>
    </main>

    <TheFooter />
  </div>
</template>
