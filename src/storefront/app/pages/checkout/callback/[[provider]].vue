<script setup lang="ts">
import type { PaymentVerificationResponseDto, OrderDetailDto } from '~/types/api'

const route = useRoute()
const api = useApi()
const cartStore = useCartStore()
const { setPageSeo } = useSeo()
const { currencyUnit } = useStoreSettings()

setPageSeo({
  title: 'نتیجه تراکنش پرداخت و وضعیت سفارش',
  noindex: true
})

// Gateways may repeat a query key (Zibal appends its own `orderId`), so every
// parameter is read defensively instead of assuming a single string value.
const queryValue = (value: unknown): string => {
  if (Array.isArray(value)) {
    const first = value.find(v => typeof v === 'string' && v.trim())
    return typeof first === 'string' ? first.trim() : ''
  }
  return typeof value === 'string' ? value.trim() : ''
}

const routeProvider = computed(() => queryValue(route.params.provider))

// Query parameters from bank gateway redirect
const authority = computed(() => queryValue(route.query.authority) || queryValue(route.query.trackId))
const rawStatus = computed(() => queryValue(route.query.status))
const rawSuccess = computed(() => queryValue(route.query.success))
const provider = computed(() => routeProvider.value || queryValue(route.query.provider))
const queryOrderId = computed(() => {
  const candidates = [route.query.orderId]
    .flat()
    .filter((value): value is string => typeof value === 'string')
    .map(value => value.trim())
  return candidates.find(value => /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value)) || ''
})
const queryOrderNumber = computed(() => queryValue(route.query.orderNumber))

// Calculate normalized status (Do not default to 'OK' if missing)
const status = computed(() => {
  if (rawSuccess.value === '1') return 'OK'
  if (rawSuccess.value === '0') return 'NOK'
  if (rawStatus.value) return rawStatus.value
  return ''
})

const isAmbiguousStatus = computed(() => !rawStatus.value && !rawSuccess.value)

const isProcessing = ref(true)
const isSuccess = ref(false)
const verificationResult = ref<PaymentVerificationResponseDto | null>(null)
const orderDetails = ref<OrderDetailDto | null>(null)
const errorMessage = ref('')

const resolvedOrderNumber = computed(() => {
  return verificationResult.value?.orderNumber || orderDetails.value?.orderNumber || queryOrderNumber.value || ''
})

const resolvedReferenceNumber = computed(() => {
  return verificationResult.value?.referenceNumber || verificationResult.value?.trackingNumber || authority.value
})

const resolvedOrderId = computed(() => {
  return orderDetails.value?.id || verificationResult.value?.orderId || queryOrderId.value || ''
})

const resolvedGatewayName = computed(() => {
  if (verificationResult.value?.gatewayDisplayName) {
    return verificationResult.value.gatewayDisplayName
  }
  const p = (provider.value || verificationResult.value?.gatewayName || '').toLowerCase()
  if (p === 'zibal') return 'درگاه پرداخت اینترنتی زیبال'
  if (p === 'zarinpal') return 'درگاه پرداخت زرین‌پال'
  if (p === 'sadad') return 'درگاه پرداخت اینترنتی سداد (بانک ملی)'
  if (p === 'behpardakht') return 'درگاه به‌پرداخت (بانک ملت)'
  if (p === 'asanpardakht') return 'درگاه آسان‌پرداخت (آپ)'
  if (p === 'fake') return 'درگاه آزمایشی سیستم'
  return provider.value || 'درگاه بانکی شاپرک'
})

const resolvedAmount = computed(() => {
  return verificationResult.value?.amount || orderDetails.value?.totalAmount || 0
})

const formatPrice = (val?: number) => {
  if (val === undefined || val === null || isNaN(val)) return '۰'
  return new Intl.NumberFormat('fa-IR').format(val)
}

const formatDate = (iso?: string) => {
  if (!iso) return ''
  try {
    return new Date(iso).toLocaleDateString('fa-IR')
  } catch {
    return iso
  }
}

const verifyAndLoadOrder = async () => {
  isProcessing.value = true
  errorMessage.value = ''

  if (!authority.value) {
    isProcessing.value = false
    isSuccess.value = false
    errorMessage.value = 'شناسه تراکنش نامعتبر است یا اطلاعات بازگشت از درگاه مفقود می‌باشد.'
    return
  }

  try {
    // 1. Send verification to backend callback endpoint
    const providerName = provider.value
    if (!providerName) {
      throw new Error('نوع درگاه پرداخت در اطلاعات بازگشت مشخص نیست. سبد خرید شما حفظ شده است؛ برای بررسی وضعیت پرداخت با پشتیبانی تماس بگیرید.')
    }
    const res = await api.get<PaymentVerificationResponseDto>(
      `/api/v1/storefront/payments/callback/${encodeURIComponent(providerName)}`,
      {
        authority: authority.value,
        status: status.value || (isAmbiguousStatus.value ? 'UNKNOWN' : 'NOK')
      }
    )

    verificationResult.value = res
    isSuccess.value = Boolean(res?.isSuccess || (res as any)?.status === 'Succeeded')

    if (!isSuccess.value) {
      errorMessage.value = res?.errorMessage || (isAmbiguousStatus.value
        ? 'وضعیت تراکنش از سوی درگاه نامشخص گزارش شد یا تأیید نگردید.'
        : 'تراکنش توسط درگاه بانکی تأیید نگردید یا توسط مشتری لغو شد.')
    } else {
      // 2. Ensure client cart is wiped cleanly ONLY upon confirmed successful purchase
      cartStore.clearCart()
      api.delete('/api/v1/storefront/cart', { guestId: cartStore.guestIdCookie }).catch(() => {})
    }

    // 3. Try to fetch order details for rich display if orderId is known
    const targetOrderId = verificationResult.value?.orderId || queryOrderId.value
    if (targetOrderId) {
      try {
        const orderData = await api.get<OrderDetailDto>(`/api/v1/storefront/orders/${targetOrderId}`)
        if (orderData) {
          orderDetails.value = orderData
        }
      } catch {
        // User may be a guest or not authenticated, ignore orderDetail fetch failure
      }
    }
  } catch (err: any) {
    isSuccess.value = false
    errorMessage.value = err?.message || 'خطا در ارتباط با سرور و تأیید نهایی تراکنش بانکی.'
  } finally {
    isProcessing.value = false
  }
}

onMounted(async () => {
  await verifyAndLoadOrder()
})
</script>

<template>
  <div class="max-w-2xl mx-auto px-4 py-12 sm:py-16">
    <div class="bg-white rounded-3xl border border-slate-100 shadow-xl overflow-hidden transition-all">
      <!-- Loading State -->
      <div v-if="isProcessing" class="p-10 sm:p-14 text-center space-y-4">
        <LoadingSpinner />
        <h2 class="text-lg font-bold text-slate-800">در حال استعلام وضعیت سفارش از شبکه بانکی...</h2>
        <p class="text-xs text-slate-500">لطفاً صفحه را نبندید یا رفرش نکنید. تراکنش در حال ثبت و استعلام نهایی است.</p>
      </div>

      <!-- Success State -->
      <div v-else-if="isSuccess" class="p-6 sm:p-10 space-y-6">
        <div class="text-center space-y-3">
          <div class="w-20 h-20 bg-emerald-100 text-emerald-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
            <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M5 13l4 4L19 7" />
            </svg>
          </div>

          <h1 class="text-2xl font-black text-slate-800">پرداخت شما با موفقیت انجام شد</h1>
          <p class="text-xs text-slate-500 max-w-md mx-auto leading-relaxed">
            سفارش شما با موفقیت در سیستم ثبت گردید و جهت انبارداری و ارسال در صف پردازش قرار گرفت.
          </p>
        </div>

        <!-- Transaction & Order Receipt Summary Box -->
        <div class="bg-slate-50 p-5 rounded-2xl border border-slate-200/80 text-xs space-y-3 text-slate-600">
          <div v-if="resolvedOrderNumber" class="flex justify-between items-center py-1 border-b border-slate-200/50">
            <span class="font-medium text-slate-500">شماره سفارش:</span>
            <span class="font-black text-slate-900 font-mono text-sm">#{{ resolvedOrderNumber }}</span>
          </div>

          <div v-if="resolvedReferenceNumber" class="flex justify-between items-center py-1 border-b border-slate-200/50">
            <span class="font-medium text-slate-500">شماره پیگیری تراکنش (شاپرک):</span>
            <span class="font-bold text-emerald-700 font-mono text-xs force-ltr select-all">{{ resolvedReferenceNumber }}</span>
          </div>

          <div v-if="verificationResult?.maskedCardNumber" class="flex justify-between items-center py-1 border-b border-slate-200/50">
            <span class="font-medium text-slate-500">شماره کارت پرداخت‌کننده:</span>
            <span class="font-mono text-slate-700 force-ltr text-xs">{{ verificationResult.maskedCardNumber }}</span>
          </div>

          <div class="flex justify-between items-center py-1 border-b border-slate-200/50">
            <span class="font-medium text-slate-500">درگاه پرداخت:</span>
            <span class="font-bold text-slate-800">{{ resolvedGatewayName }}</span>
          </div>

          <div v-if="resolvedAmount > 0" class="flex justify-between items-center py-1 border-b border-slate-200/50">
            <span class="font-medium text-slate-500">مبلغ پرداخت شده:</span>
            <span class="font-black text-slate-900 text-sm">{{ formatPrice(resolvedAmount) }} {{ currencyUnit }}</span>
          </div>

          <div class="flex justify-between items-center py-1">
            <span class="font-medium text-slate-500">وضعیت پرداخت:</span>
            <span class="px-2.5 py-0.5 rounded-full text-[11px] font-bold bg-emerald-100 text-emerald-800 border border-emerald-300">
              پرداخت موفق
            </span>
          </div>
        </div>

        <!-- Detailed Items if Order Loaded -->
        <div v-if="orderDetails && orderDetails.items && orderDetails.items.length > 0" class="space-y-3">
          <h3 class="text-xs font-bold text-slate-700">اقلام خریداری شده:</h3>
          <div class="border border-slate-100 rounded-2xl divide-y divide-slate-100 overflow-hidden bg-white text-xs">
            <div
              v-for="item in orderDetails.items"
              :key="item.id"
              class="p-3 sm:p-4 flex items-center justify-between gap-3"
            >
              <div>
                <p class="font-bold text-slate-800">{{ item.productName }}</p>
                <p class="text-[11px] text-slate-400 mt-0.5">تعداد: {{ item.quantity }} عدد</p>
              </div>
              <div class="text-left font-black text-slate-900">
                {{ formatPrice(item.totalPrice) }} <span class="text-[10px] font-normal text-slate-400">{{ currencyUnit }}</span>
              </div>
            </div>
          </div>
        </div>

        <!-- Next Steps Actions -->
        <div class="pt-2 flex flex-col sm:flex-row gap-3">
          <NuxtLink
            v-if="resolvedOrderId"
            :to="`/profile/orders/${resolvedOrderId}`"
            class="flex-1 py-3 px-4 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition text-center"
          >
            مشاهده جزئیات سفارش
          </NuxtLink>
          <NuxtLink
            v-else
            to="/profile/orders"
            class="flex-1 py-3 px-4 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition text-center"
          >
            مشاهده سوابق سفارش‌ها
          </NuxtLink>

          <NuxtLink
            to="/"
            class="flex-1 py-3 px-4 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition text-center"
          >
            بازگشت به صفحه اصلی فروشگاه
          </NuxtLink>
        </div>
      </div>

      <!-- Ambiguous / Unknown State -->
      <div v-else-if="isAmbiguousStatus" class="p-6 sm:p-10 space-y-6">
        <div class="text-center space-y-3">
          <div class="w-20 h-20 bg-amber-100 text-amber-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
            <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
            </svg>
          </div>

          <h1 class="text-2xl font-black text-slate-800">وضعیت پرداخت در حال بررسی است</h1>
          <p class="text-xs text-amber-800 max-w-md mx-auto leading-relaxed font-medium">
            اطلاعات دریافتی از درگاه بانکی ناقص بوده و وضعیت تراکنش به صورت قطعی مشخص نشده است.
          </p>
          <p class="text-[11px] text-slate-500">
            اگر وجهی از حسابتان کسر شده است، ظرف حداکثر ۷۲ ساعت توسط سیستم بانکی برگشت خواهد خورد. در صورت نیاز می‌توانید با در دست داشتن اطلاعات زیر با پشتیبانی تماس بگیرید.
          </p>
        </div>

        <div v-if="resolvedOrderNumber || authority" class="bg-slate-50 p-4 rounded-2xl border border-slate-200/80 text-xs space-y-2 text-slate-600">
          <div v-if="resolvedOrderNumber" class="flex justify-between items-center">
            <span class="text-slate-500">شماره سفارش:</span>
            <span class="font-bold text-slate-800 font-mono">#{{ resolvedOrderNumber }}</span>
          </div>
          <div v-if="authority" class="flex justify-between items-center">
            <span class="text-slate-500">شناسه پیگیری درگاه:</span>
            <span class="font-mono text-slate-700 force-ltr text-[11px] select-all">{{ authority }}</span>
          </div>
          <div class="flex justify-between items-center">
            <span class="text-slate-500">وضعیت:</span>
            <span class="px-2 py-0.5 rounded-full text-[11px] font-bold bg-amber-100 text-amber-800 border border-amber-200">
              در حال پیگیری و بررسی
            </span>
          </div>
        </div>

        <div class="pt-2 flex flex-col sm:flex-row gap-3">
          <button
            @click="verifyAndLoadOrder"
            class="flex-1 py-3 px-4 bg-amber-600 hover:bg-amber-700 text-white font-bold text-xs rounded-xl shadow-md transition text-center"
          >
            استعلام مجدد وضعیت
          </button>
          <NuxtLink
            to="/cart"
            class="flex-1 py-3 px-4 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition text-center"
          >
            مشاهده سبد خرید
          </NuxtLink>
        </div>
      </div>

      <!-- Failure State -->
      <div v-else class="p-6 sm:p-10 space-y-6">
        <div class="text-center space-y-3">
          <div class="w-20 h-20 bg-red-100 text-red-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
            <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </div>

          <h1 class="text-2xl font-black text-slate-800">تراکنش پرداخت ناموفق بود</h1>
          <p class="text-xs text-red-600 max-w-md mx-auto leading-relaxed font-medium">
            {{ errorMessage || 'عملیات پرداخت توسط کاربر لغو شد یا درگاه بانکی پاسخ ناموفق داد.' }}
          </p>
          <p class="text-[11px] text-slate-400">
            سبد خرید شما محفوظ است. چنانچه وجهی از حساب بانکی شما کسر شده باشد، معمولاً طی حداکثر ۷۲ ساعت آینده توسط بانک به حسابتان عودت داده خواهد شد.
          </p>
        </div>

        <div v-if="resolvedOrderNumber || authority" class="bg-slate-50 p-4 rounded-2xl border border-slate-200/80 text-xs space-y-2 text-slate-600">
          <div v-if="resolvedOrderNumber" class="flex justify-between items-center">
            <span class="text-slate-500">شماره سفارش مربوطه:</span>
            <span class="font-bold text-slate-800 font-mono">#{{ resolvedOrderNumber }}</span>
          </div>
          <div v-if="authority" class="flex justify-between items-center">
            <span class="text-slate-500">شناسه پیگیری درگاه:</span>
            <span class="font-mono text-slate-700 force-ltr text-[11px] select-all">{{ authority }}</span>
          </div>
          <div class="flex justify-between items-center">
            <span class="text-slate-500">درگاه پرداخت:</span>
            <span class="font-bold text-slate-700">{{ resolvedGatewayName }}</span>
          </div>
          <div class="flex justify-between items-center">
            <span class="text-slate-500">وضعیت پرداخت:</span>
            <span class="px-2 py-0.5 rounded-full text-[11px] font-bold bg-red-100 text-red-700 border border-red-200">
              ناموفق / لغو شده
            </span>
          </div>
        </div>

        <div class="pt-2 flex flex-col sm:flex-row gap-3">
          <NuxtLink
            to="/checkout"
            class="flex-1 py-3 px-4 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition text-center"
          >
            تلاش مجدد برای پرداخت سفارش
          </NuxtLink>
          <NuxtLink
            to="/cart"
            class="flex-1 py-3 px-4 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition text-center"
          >
            بازگشت به سبد خرید
          </NuxtLink>
        </div>
      </div>
    </div>
  </div>
</template>
