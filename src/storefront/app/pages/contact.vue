<script setup lang="ts">
const { setPageSeo } = useSeo()
const { settings } = useStoreSettings()

setPageSeo({
  title: 'تماس با ما',
  description: `راه‌های ارتباطی، تلفن پشتیبانی و آدرس پستی ${settings.value.storeName}`,
  canonicalPath: '/contact',
  breadcrumbs: [
    { name: 'تماس با ما', path: '/contact' }
  ]
})

const form = reactive({
  name: '',
  email: '',
  subject: '',
  message: ''
})

const isSent = ref(false)

const handleSubmit = () => {
  isSent.value = true
  form.name = ''
  form.email = ''
  form.subject = ''
  form.message = ''
  setTimeout(() => {
    isSent.value = false
  }, 5000)
}
</script>

<template>
  <div class="max-w-5xl mx-auto px-4 py-8 space-y-8">
    <Breadcrumbs :items="[{ name: 'تماس با ما', path: '/contact' }]" />

    <div class="text-center max-w-xl mx-auto space-y-2">
      <h1 class="text-2xl sm:text-3xl font-black text-slate-800">ارتباط با پشتیبانی و امور مشتریان</h1>
      <p class="text-xs sm:text-sm text-slate-500">همکاران ما در واحد پشتیبانی مشتاقانه آماده پاسخگویی به پرسش‌ها و نظرات شما هستند.</p>
    </div>

    <div class="grid grid-cols-1 md:grid-cols-12 gap-8 items-start">
      <!-- Info Cards (Cols 5) -->
      <div class="md:col-span-5 space-y-4">
        <div class="bg-white p-6 rounded-3xl border border-slate-100 shadow-sm space-y-4">
          <div class="flex items-start gap-3">
            <div class="w-10 h-10 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
            </div>
            <div>
              <h4 class="text-xs font-bold text-slate-800">نشانی دفتر مرکزی:</h4>
              <p class="text-xs text-slate-500 mt-1 leading-relaxed">{{ settings.address || 'تهران، خیابان ولیعصر، تقاطع میرداماد، برج فناوری، طبقه ۴' }}</p>
            </div>
          </div>

          <div class="flex items-start gap-3">
            <div class="w-10 h-10 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 5a2 2 0 012-2h3.28a1 1 0 01.948.684l1.498 4.493a1 1 0 01-.502 1.21l-2.257 1.13a11.042 11.042 0 005.516 5.516l1.13-2.257a1 1 0 011.21-.502l4.493 1.498a1 1 0 01.684.949V19a2 2 0 01-2 2h-1C9.716 21 3 14.284 3 6V5z" />
              </svg>
            </div>
            <div>
              <h4 class="text-xs font-bold text-slate-800">شماره تماس ثابت:</h4>
              <p class="text-xs text-slate-500 mt-1 force-ltr font-mono">{{ settings.contactPhone || '021-88889999' }}</p>
            </div>
          </div>

          <div class="flex items-start gap-3">
            <div class="w-10 h-10 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center flex-shrink-0">
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 8l7.89 5.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
              </svg>
            </div>
            <div>
              <h4 class="text-xs font-bold text-slate-800">پست الکترونیک:</h4>
              <p class="text-xs text-slate-500 mt-1 force-ltr font-mono">{{ settings.contactEmail || 'support@shop.local' }}</p>
            </div>
          </div>
        </div>
      </div>

      <!-- Contact Form (Cols 7) -->
      <div class="md:col-span-7 bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-4">
        <h3 class="text-base font-extrabold text-slate-800 pb-2 border-b border-slate-100">
          ارسال پیام مستقیم
        </h3>

        <form @submit.prevent="handleSubmit" class="space-y-4">
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">نام و نام خانوادگی:</label>
              <input
                v-model="form.name"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">پست الکترونیک:</label>
              <input
                v-model="form.email"
                type="email"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
          </div>

          <div>
            <label class="block text-xs font-bold text-slate-700 mb-1">موضوع پیام:</label>
            <input
              v-model="form.subject"
              type="text"
              required
              class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
            />
          </div>

          <div>
            <label class="block text-xs font-bold text-slate-700 mb-1">متن پیام شما:</label>
            <textarea
              v-model="form.message"
              rows="4"
              required
              class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
            ></textarea>
          </div>

          <div v-if="isSent" class="p-3 bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs rounded-xl">
            پیام شما با موفقیت دریافت گردید. در اسرع وقت پاسخگوی شما خواهیم بود.
          </div>

          <button
            type="submit"
            class="py-3 px-8 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition"
          >
            ارسال پیام
          </button>
        </form>
      </div>
    </div>
  </div>
</template>
