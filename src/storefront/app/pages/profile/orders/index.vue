<script setup lang="ts">
import type { OrderSummaryDto, PagedList } from '~/types/api'

const authStore = useAuthStore()
const router = useRouter()
const api = useApi()
const { setPageSeo } = useSeo()
const { currencyUnit } = useStoreSettings()

setPageSeo({
  title: 'سفارش‌های من',
  noindex: true
})

const page = ref(1)
const orders = ref<PagedList<OrderSummaryDto> | null>(null)
const isLoading = ref(true)
const loadError = ref('')

onMounted(async () => {
  if (!authStore.isAuthenticated) {
    router.replace('/auth/login?redirect=/profile/orders')
    return
  }

  await loadOrders()
})

const loadOrders = async () => {
  isLoading.value = true
  loadError.value = ''
  try {
    const res = await api.get<PagedList<OrderSummaryDto>>('/api/v1/storefront/orders', {
      pageNumber: page.value,
      pageSize: 10
    })
    orders.value = res
  } catch (err: any) {
    orders.value = null
    loadError.value = err?.message || 'خطا در بارگذاری تاریخچه سفارش‌ها. لطفاً اتصال اینترنت خود را بررسی و دوباره تلاش فرمایید.'
  } finally {
    isLoading.value = false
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

const getStatusBadge = (status: string) => {
  switch (status) {
    case 'Paid':
    case 'PaymentConfirmed':
      return { text: 'پرداخت شده', class: 'bg-emerald-50 text-emerald-700 border-emerald-200' }
    case 'Processing':
      return { text: 'در حال پردازش', class: 'bg-blue-50 text-blue-700 border-blue-200' }
    case 'Shipped':
      return { text: 'ارسال شده', class: 'bg-purple-50 text-purple-700 border-purple-200' }
    case 'Delivered':
      return { text: 'تحویل داده شده', class: 'bg-emerald-50 text-emerald-700 border-emerald-200' }
    case 'Cancelled':
      return { text: 'لغو شده', class: 'bg-red-50 text-red-700 border-red-200' }
    case 'Refunded':
      return { text: 'مسترد شده', class: 'bg-slate-100 text-slate-700 border-slate-300' }
    case 'PendingPayment':
    default:
      return { text: 'در انتظار پرداخت', class: 'bg-amber-50 text-amber-700 border-amber-200' }
  }
}
</script>

<template>
  <div class="max-w-4xl mx-auto px-4 py-8 space-y-6">
    <div class="flex items-center justify-between">
      <h1 class="text-2xl font-black text-slate-800">تاریخچه سفارش‌ها</h1>
      <NuxtLink to="/profile" class="text-xs font-bold text-blue-600 hover:underline">
        بازگشت به حساب کاربری
      </NuxtLink>
    </div>

    <div v-if="isLoading" class="py-16">
      <LoadingSpinner />
    </div>

    <!-- Error State -->
    <div
      v-else-if="loadError"
      class="text-center py-16 bg-white rounded-3xl border border-red-100 shadow-sm p-8 space-y-4"
    >
      <div class="w-16 h-16 bg-red-50 text-red-500 rounded-3xl flex items-center justify-center mx-auto">
        <svg class="w-8 h-8" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
        </svg>
      </div>
      <p class="text-sm font-bold text-slate-800">{{ loadError }}</p>
      <button
        type="button"
        @click="loadOrders"
        class="inline-block py-2.5 px-6 bg-red-600 hover:bg-red-700 text-white font-bold text-xs rounded-xl shadow-md transition"
      >
        تلاش مجدد
      </button>
    </div>

    <!-- Empty State -->
    <div
      v-else-if="!orders || orders.items.length === 0"
      class="text-center py-20 bg-white rounded-3xl border border-slate-100 shadow-sm p-8"
    >
      <div class="w-20 h-20 bg-blue-50 text-blue-600 rounded-3xl flex items-center justify-center mx-auto mb-4">
        <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z" />
        </svg>
      </div>
      <h2 class="text-lg font-bold text-slate-800 mb-2">هنوز سفارشی ثبت نکرده‌اید!</h2>
      <p class="text-xs text-slate-500 mb-6">شما می‌توانید با ثبت سفارش از امکانات و تخفیف‌های ویژه ما بهره‌مند شوید.</p>
      <NuxtLink
        to="/products"
        class="inline-block py-3 px-8 bg-blue-600 hover:bg-blue-700 text-white font-bold text-sm rounded-xl shadow-lg shadow-blue-500/20 transition"
      >
        شروع خرید آنلاین
      </NuxtLink>
    </div>

    <!-- Orders List -->
    <div v-else class="space-y-4">
      <div
        v-for="order in orders.items"
        :key="order.id"
        class="bg-white p-6 rounded-3xl border border-slate-100 shadow-sm flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4"
      >
        <div class="space-y-1.5">
          <div class="flex items-center gap-3">
            <span class="text-sm font-black text-slate-900 font-mono">{{ order.orderNumber }}</span>
            <span
              class="px-2.5 py-0.5 rounded-full text-[10px] font-bold border"
              :class="getStatusBadge(order.status).class"
            >
              {{ getStatusBadge(order.status).text }}
            </span>
          </div>

          <div class="flex items-center gap-4 text-xs text-slate-400">
            <span>تاریخ ثبت: {{ formatDate(order.createdAtUtc) }}</span>
            <span>•</span>
            <span>تعداد اقلام: {{ order.itemsCount }} قلم</span>
          </div>
        </div>

        <div class="flex items-center justify-between sm:justify-end gap-6 w-full sm:w-auto pt-3 sm:pt-0 border-t sm:border-t-0 border-slate-50">
          <div class="text-left">
            <span class="text-base font-black text-slate-900 block">{{ formatPrice(order.totalAmount) }}</span>
            <span class="text-[10px] text-slate-400">{{ order.currency === 'IRR' ? 'ریال' : (order.currency === 'TOMAN' ? 'تومان' : currencyUnit) }}</span>
          </div>

          <NuxtLink
            :to="`/profile/orders/${order.id}`"
            class="py-2.5 px-4 bg-slate-100 hover:bg-blue-50 text-slate-700 hover:text-blue-600 text-xs font-bold rounded-xl transition"
          >
            مشاهده جزییات
          </NuxtLink>
        </div>
      </div>
    </div>
  </div>
</template>
