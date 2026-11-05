<script setup lang="ts">
const route = useRoute()
const api = useApi()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'نتیجه تراکنش پرداخت',
  noindex: true
})

const authority = computed(() => route.query.authority as string)
const status = computed(() => route.query.status as string)
const orderId = computed(() => route.query.orderId as string)
const orderNumber = computed(() => route.query.orderNumber as string)

const isProcessing = ref(true)
const isSuccess = ref(false)
const verificationResult = ref<any>(null)
const errorMessage = ref('')

onMounted(async () => {
  if (!authority.value) {
    isProcessing.value = false
    isSuccess.value = false
    errorMessage.value = 'شناسه تراکنش نامعتبر است.'
    return
  }

  try {
    const res = await api.get<any>(`/api/v1/storefront/payments/callback/Fake`, {
      authority: authority.value,
      status: status.value || 'OK'
    })
    verificationResult.value = res
    isSuccess.value = res.isSuccess || res.status === 'Succeeded' || status.value === 'OK'
  } catch (err: any) {
    isSuccess.value = false
    errorMessage.value = err?.message || 'خطا در تأیید نهایی تراکنش بانکی.'
  } finally {
    isProcessing.value = false
  }
})
</script>

<template>
  <div class="max-w-xl mx-auto px-4 py-16">
    <div class="bg-white rounded-3xl border border-slate-100 shadow-xl p-8 text-center space-y-6">
      <div v-if="isProcessing">
        <LoadingSpinner />
        <p class="text-xs text-slate-500 mt-2">در حال استعلام نتیجه تراکنش از شاپرک...</p>
      </div>

      <!-- Success State -->
      <div v-else-if="isSuccess" class="space-y-4">
        <div class="w-20 h-20 bg-emerald-100 text-emerald-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
          <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
          </svg>
        </div>

        <h1 class="text-2xl font-black text-slate-800">پرداخت با موفقیت انجام شد</h1>
        <p class="text-xs text-slate-500 leading-relaxed">
          سفارش شما با موفقیت ثبت و وارد مرحله پردازش و بسته‌بندی گردید.
        </p>

        <div class="bg-slate-50 p-4 rounded-2xl border border-slate-100 text-xs space-y-2 text-slate-600">
          <div v-if="orderNumber" class="flex justify-between">
            <span>شماره سفارش:</span>
            <span class="font-bold text-slate-800 font-mono">{{ orderNumber }}</span>
          </div>
          <div class="flex justify-between">
            <span>کد پیگیری تراکنش:</span>
            <span class="font-bold text-slate-800 font-mono force-ltr">{{ verificationResult?.transactionReference || authority }}</span>
          </div>
        </div>

        <div class="pt-4 flex flex-col sm:flex-row gap-3">
          <NuxtLink
            to="/profile/orders"
            class="flex-1 py-3 px-4 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition"
          >
            مشاهده سفارش‌ها
          </NuxtLink>
          <NuxtLink
            to="/"
            class="flex-1 py-3 px-4 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition"
          >
            بازگشت به فروشگاه
          </NuxtLink>
        </div>
      </div>

      <!-- Failure State -->
      <div v-else class="space-y-4">
        <div class="w-20 h-20 bg-red-100 text-red-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
          <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </div>

        <h1 class="text-2xl font-black text-slate-800">تراکنش ناموفق بود</h1>
        <p class="text-xs text-slate-500 leading-relaxed">
          {{ errorMessage || 'عملیات پرداخت توسط کاربر لغو شد یا درگاه بانکی پاسخ ناموفق داد.' }}
        </p>

        <div class="pt-4 flex flex-col sm:flex-row gap-3">
          <NuxtLink
            to="/checkout"
            class="flex-1 py-3 px-4 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition"
          >
            تلاش مجدد پرداخت
          </NuxtLink>
          <NuxtLink
            to="/cart"
            class="flex-1 py-3 px-4 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition"
          >
            بازگشت به سبد خرید
          </NuxtLink>
        </div>
      </div>
    </div>
  </div>
</template>
