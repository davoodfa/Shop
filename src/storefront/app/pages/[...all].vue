<script setup lang="ts">
const event = useRequestEvent()
if (event) {
  setResponseStatus(event, 404)
}

const { setPageSeo } = useSeo()

setPageSeo({
  title: 'صفحه مورد نظر یافت نشد (۴۰۴)',
  description: 'صفحه‌ای که به دنبال آن هستید وجود ندارد یا حذف شده است.',
  noindex: true
})
</script>

<template>
  <div class="max-w-md mx-auto px-4 py-20 text-center">
    <div class="bg-white rounded-3xl border border-slate-100 shadow-xl p-8 space-y-6">
      <div class="w-24 h-24 bg-blue-50 text-blue-600 rounded-3xl flex items-center justify-center mx-auto text-3xl font-extrabold shadow-inner">
        ۴۰۴
      </div>

      <h1 class="text-xl font-extrabold text-slate-800">
        صفحه مورد نظر یافت نشد
      </h1>

      <p class="text-xs text-slate-500 leading-relaxed">
        ممکن است آدرس وارد شده تغییر کرده باشد یا این صفحه از فروشگاه حذف شده باشد.
      </p>

      <NuxtLink
        to="/"
        class="block w-full py-3 px-6 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition"
      >
        بازگشت به صفحه اصلی فروشگاه
      </NuxtLink>
    </div>
  </div>
</template>
