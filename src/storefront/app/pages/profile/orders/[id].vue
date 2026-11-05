<script setup lang="ts">
import type { OrderDetailDto } from '~/types/api'

const route = useRoute()
const orderId = computed(() => route.params.id as string)
const authStore = useAuthStore()
const router = useRouter()
const api = useApi()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'جزئیات سفارش',
  noindex: true
})

const order = ref<OrderDetailDto | null>(null)
const isLoading = ref(true)
const cancelReason = ref('')
const isCancelling = ref(false)
const cancelError = ref('')

onMounted(async () => {
  if (!authStore.isAuthenticated) {
    router.replace(`/auth/login?redirect=/profile/orders/${orderId.value}`)
    return
  }

  await loadOrder()
})

const loadOrder = async () => {
  isLoading.value = true
  try {
    const res = await api.get<OrderDetailDto>(`/api/v1/storefront/orders/${orderId.value}`)
    order.value = res
  } catch {
    order.value = null
  } finally {
    isLoading.value = false
  }
}

const handleCancel = async () => {
  if (!confirm('آیا از لغو این سفارش اطمینان دارید؟')) return
  isCancelling.value = true
  cancelError.value = ''
  try {
    await api.post(`/api/v1/storefront/orders/${orderId.value}/cancel`, {
      reason: cancelReason.value || 'انصراف خریدار از خرید'
    })
    await loadOrder()
  } catch (err: any) {
    cancelError.value = err?.message || 'خطا در لغو سفارش.'
  } finally {
    isCancelling.value = false
  }
}

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR')
  } catch {
    return iso
  }
}
</script>

<template>
  <div class="max-w-4xl mx-auto px-4 py-8 space-y-6">
    <div class="flex items-center justify-between">
      <h1 class="text-2xl font-black text-slate-800">جزئیات سفارش</h1>
      <NuxtLink to="/profile/orders" class="text-xs font-bold text-blue-600 hover:underline">
        بازگشت به لیست سفارش‌ها
      </NuxtLink>
    </div>

    <div v-if="isLoading" class="py-16">
      <LoadingSpinner />
    </div>

    <div v-else-if="!order" class="text-center py-20 bg-white rounded-3xl border border-slate-100 p-8">
      <p class="text-slate-500 text-sm">سفارش مورد نظر یافت نشد یا دسترسی به آن مجاز نیست.</p>
    </div>

    <div v-else class="space-y-6">
      <!-- Order Header Card -->
      <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm flex flex-wrap items-center justify-between gap-4">
        <div>
          <span class="text-xs text-slate-400 block mb-1">شماره سفارش:</span>
          <span class="text-lg font-black text-slate-900 font-mono">{{ order.orderNumber }}</span>
        </div>

        <div>
          <span class="text-xs text-slate-400 block mb-1">تاریخ ثبت:</span>
          <span class="text-xs font-bold text-slate-700">{{ formatDate(order.createdAtUtc) }}</span>
        </div>

        <div>
          <span class="text-xs text-slate-400 block mb-1">وضعیت سفارش:</span>
          <span class="px-3 py-1 rounded-full text-xs font-bold bg-blue-50 text-blue-700 border border-blue-200">
            {{ order.status }}
          </span>
        </div>

        <div>
          <span class="text-xs text-slate-400 block mb-1">وضعیت پرداخت:</span>
          <span class="px-3 py-1 rounded-full text-xs font-bold bg-emerald-50 text-emerald-700 border border-emerald-200">
            {{ order.paymentStatus }}
          </span>
        </div>
      </div>

      <!-- Tracking Card (if shipped) -->
      <div v-if="order.trackingNumber" class="bg-blue-50/50 p-6 rounded-3xl border border-blue-200 shadow-sm space-y-2">
        <h3 class="text-sm font-bold text-blue-900 flex items-center gap-2">
          <svg class="w-5 h-5 text-blue-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M13 16V6a1 1 0 00-1-1H4a1 1 0 00-1 1v10a1 1 0 001 1h1m8-1a1 1 0 01-1 1H9m4-1V8a1 1 0 011-1h2.586a1 1 0 01.707.293l3.414 3.414a1 1 0 01.293.707V16a1 1 0 01-1 1h-1m-6-1a1 1 0 001 1h1M5 17a2 2 0 104 0m-4 0a2 2 0 114 0m6 0a2 2 0 104 0m-4 0a2 2 0 114 0" />
          </svg>
          <span>اطلاعات رهگیری پستی</span>
        </h3>
        <p class="text-xs text-blue-800">
          حامل: <strong>{{ order.shippingCarrier || 'پست جمهوری اسلامی ایران' }}</strong> | کد رهگیری: <strong class="force-ltr font-mono">{{ order.trackingNumber }}</strong>
        </p>
        <a
          v-if="order.trackingUrl"
          :href="order.trackingUrl"
          target="_blank"
          class="inline-block text-xs font-bold text-blue-600 underline hover:text-blue-800 pt-1"
        >
          مشاهده لحظه‌ای وضعیت در سامانه پستی ↗
        </a>
      </div>

      <!-- Shipping Address Snapshot -->
      <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-3">
        <h3 class="text-sm font-extrabold text-slate-800 pb-2 border-b border-slate-100">
          نشانی تحویل گیرنده (ثبت نهایی)
        </h3>
        <div class="text-xs text-slate-600 space-y-1 leading-relaxed">
          <p>تحویل‌گیرنده: <strong>{{ order.shippingAddress.firstName }} {{ order.shippingAddress.lastName }}</strong> (شماره تماس: <span class="force-ltr font-mono">{{ order.shippingAddress.phoneNumber }}</span>)</p>
          <p>آدرس: {{ order.shippingAddress.province }}، {{ order.shippingAddress.city }}، {{ order.shippingAddress.streetAddress }} - {{ order.shippingAddress.unit || '' }}</p>
          <p>کد پستی: <span class="force-ltr font-mono">{{ order.shippingAddress.postalCode }}</span></p>
        </div>
      </div>

      <!-- Items List -->
      <div class="bg-white rounded-3xl border border-slate-100 shadow-sm overflow-hidden divide-y divide-slate-100">
        <div class="p-4 sm:p-6 bg-slate-50 font-bold text-xs text-slate-700">
          اقلام سفارش
        </div>
        <div
          v-for="item in order.items"
          :key="item.id"
          class="p-4 sm:p-6 flex items-center justify-between gap-4"
        >
          <div>
            <h4 class="text-sm font-bold text-slate-800">{{ item.productName }}</h4>
            <div class="text-xs text-slate-400 mt-0.5 font-mono">SKU: {{ item.sku }}</div>
            <div class="text-xs text-slate-500 mt-1">تعداد: {{ item.quantity }} عدد × {{ formatPrice(item.unitPrice) }} تومان</div>
          </div>
          <div class="text-left">
            <span class="text-sm font-black text-slate-900 block">{{ formatPrice(item.totalPrice) }}</span>
            <span class="text-[10px] text-slate-400">تومان</span>
          </div>
        </div>
      </div>

      <!-- Price Breakdown -->
      <div class="bg-white p-6 rounded-3xl border border-slate-100 shadow-sm space-y-3 max-w-sm mr-auto text-xs text-slate-600">
        <div class="flex justify-between">
          <span>جمع اقلام:</span>
          <span class="font-bold text-slate-800">{{ formatPrice(order.subtotal) }} تومان</span>
        </div>
        <div v-if="order.discountAmount > 0" class="flex justify-between text-red-600">
          <span>تخفیف:</span>
          <span class="font-bold">- {{ formatPrice(order.discountAmount) }} تومان</span>
        </div>
        <div class="flex justify-between">
          <span>هزینه ارسال:</span>
          <span class="font-bold text-slate-800">{{ formatPrice(order.shippingFee) }} تومان</span>
        </div>
        <div v-if="order.taxAmount > 0" class="flex justify-between">
          <span>مالیات:</span>
          <span class="font-bold text-slate-800">{{ formatPrice(order.taxAmount) }} تومان</span>
        </div>
        <div class="pt-3 border-t border-slate-100 flex justify-between items-baseline text-sm">
          <span class="font-extrabold text-slate-800">مبلغ کل:</span>
          <span class="text-lg font-black text-blue-600">{{ formatPrice(order.totalAmount) }} تومان</span>
        </div>
      </div>

      <!-- Cancellation if Pending -->
      <div v-if="order.status === 'PendingPayment'" class="bg-red-50 p-6 rounded-3xl border border-red-200 space-y-3">
        <h4 class="text-sm font-bold text-red-800">انصراف از سفارش</h4>
        <p class="text-xs text-red-600">این سفارش هنوز پرداخت نشده است و می‌توانید آن را لغو فرمایید.</p>
        <button
          @click="handleCancel"
          :disabled="isCancelling"
          class="py-2.5 px-6 bg-red-600 hover:bg-red-700 text-white font-bold text-xs rounded-xl transition"
        >
          {{ isCancelling ? 'در حال لغو...' : 'لغو این سفارش' }}
        </button>
        <p v-if="cancelError" class="text-xs text-red-700 font-bold">{{ cancelError }}</p>
      </div>
    </div>
  </div>
</template>
