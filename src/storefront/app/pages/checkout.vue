<script setup lang="ts">
import type { CheckoutEstimateDto, OrderConfirmationDto, ShippingMethodDto } from '~/types/api'

const cartStore = useCartStore()
const authStore = useAuthStore()
const api = useApi()
const router = useRouter()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'تکمیل سفارش و پرداخت',
  description: 'ثبت آدرس و انتخاب روش ارسال جهت نهایی‌سازی سفارش',
  noindex: true
})

// Address Form
const form = reactive({
  firstName: authStore.user?.firstName || '',
  lastName: authStore.user?.lastName || '',
  phoneNumber: authStore.user?.phoneNumber || '',
  country: 'Iran',
  province: 'تهران',
  city: 'تهران',
  postalCode: '1987654321',
  streetAddress: 'خیابان ولیعصر، کوچه بهار، پلاک ۱۰',
  unit: 'واحد ۴',
  customerNotes: ''
})

const shippingMethods = ref<ShippingMethodDto[]>([])
const selectedShippingMethodId = ref<string>('')
const estimate = ref<CheckoutEstimateDto | null>(null)
const isEstimating = ref(false)
const isSubmitting = ref(false)
const submitError = ref('')

onMounted(async () => {
  await cartStore.fetchCart()
  if (!cartStore.cart || cartStore.cart.items.length === 0) {
    router.replace('/cart')
    return
  }

  // Load Shipping Methods
  try {
    const methods = await api.get<ShippingMethodDto[]>('/api/v1/storefront/shipping-methods')
    shippingMethods.value = methods || []
    if (methods?.length > 0) {
      selectedShippingMethodId.value = methods[0].id
    }
  } catch {
    // Fallback if not configured
  }

  await updateEstimate()
})

const updateEstimate = async () => {
  if (!selectedShippingMethodId.value) return
  isEstimating.value = true
  try {
    const data = await api.post<CheckoutEstimateDto>('/api/v1/storefront/checkout/estimate', {
      shippingMethodId: selectedShippingMethodId.value,
      country: form.country,
      province: form.province,
      city: form.city,
      postalCode: form.postalCode
    })
    estimate.value = data
  } catch {
    // Use fallback calculation from cart if estimate fails
  } finally {
    isEstimating.value = false
  }
}

watch(() => selectedShippingMethodId.value, () => {
  updateEstimate()
})

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)

const handlePlaceOrder = async () => {
  if (!selectedShippingMethodId.value) {
    submitError.value = 'لطفاً روش ارسال را انتخاب نمایید.'
    return
  }

  isSubmitting.value = true
  submitError.value = ''

  try {
    const idempotencyKey = `ord-${Date.now()}-${Math.random().toString(36).substring(2, 9)}`

    // 1. Create order from cart
    const orderConfirmation = await api.post<OrderConfirmationDto>('/api/v1/storefront/checkout/order', {
      shippingMethodId: selectedShippingMethodId.value,
      shippingAddress: {
        firstName: form.firstName,
        lastName: form.lastName,
        phoneNumber: form.phoneNumber,
        country: form.country,
        province: form.province,
        city: form.city,
        postalCode: form.postalCode,
        streetAddress: form.streetAddress,
        unit: form.unit
      },
      customerNotes: form.customerNotes,
      idempotencyKey
    })

    // 2. Initiate Payment (Fake sandbox provider)
    const initRes = await api.post<{ paymentId: string; authority: string; paymentUrl: string }>(
      `/api/v1/storefront/payments/orders/${orderConfirmation.orderId}/initiate`,
      { providerName: 'Fake' }
    )

    // 3. Clear cart store locally and redirect to fake gateway / callback simulator
    cartStore.clearCart()

    // Redirect to callback directly to simulate successful payment
    router.push({
      path: '/checkout/callback',
      query: {
        authority: initRes.authority,
        status: 'OK',
        orderId: orderConfirmation.orderId,
        orderNumber: orderConfirmation.orderNumber
      }
    })
  } catch (err: any) {
    submitError.value = err?.message || 'خطا در ثبت سفارش. لطفاً موجودی و اطلاعات وارد شده را بررسی کنید.'
  } finally {
    isSubmitting.value = false
  }
}
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <h1 class="text-2xl font-black text-slate-800">تکمیل اطلاعات ارسال و پرداخت</h1>

    <div class="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
      <!-- Address & Shipping Form (Cols 8) -->
      <div class="lg:col-span-8 space-y-6">
        <!-- Address Card -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-6">
          <h2 class="text-base font-extrabold text-slate-800 pb-3 border-b border-slate-100 flex items-center gap-2">
            <svg class="w-5 h-5 text-blue-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
            </svg>
            <span>آدرس تحویل سفارش</span>
          </h2>

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">نام تحویل‌گیرنده:</label>
              <input
                v-model="form.firstName"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">نام خانوادگی:</label>
              <input
                v-model="form.lastName"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">شماره تماس همراه:</label>
              <input
                v-model="form.phoneNumber"
                type="text"
                required
                placeholder="09123456789"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">کد پستی (۱۰ رقمی):</label>
              <input
                v-model="form.postalCode"
                type="text"
                required
                @blur="updateEstimate"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">استان:</label>
              <input
                v-model="form.province"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">شهر:</label>
              <input
                v-model="form.city"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div class="sm:col-span-2">
              <label class="block text-xs font-bold text-slate-700 mb-1">آدرس کامل پستی:</label>
              <textarea
                v-model="form.streetAddress"
                rows="2"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              ></textarea>
            </div>
            <div class="sm:col-span-2">
              <label class="block text-xs font-bold text-slate-700 mb-1">یادداشت برای سفارش (اختیاری):</label>
              <input
                v-model="form.customerNotes"
                type="text"
                placeholder="مثلاً: تحویل به لابی من یا زنگ شماره ۳"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
          </div>
        </div>

        <!-- Shipping Methods Card -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-4">
          <h2 class="text-base font-extrabold text-slate-800 pb-3 border-b border-slate-100 flex items-center gap-2">
            <svg class="w-5 h-5 text-blue-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M13 16V6a1 1 0 00-1-1H4a1 1 0 00-1 1v10a1 1 0 001 1h1m8-1a1 1 0 01-1 1H9m4-1V8a1 1 0 011-1h2.586a1 1 0 01.707.293l3.414 3.414a1 1 0 01.293.707V16a1 1 0 01-1 1h-1m-6-1a1 1 0 001 1h1M5 17a2 2 0 104 0m-4 0a2 2 0 114 0m6 0a2 2 0 104 0m-4 0a2 2 0 114 0" />
            </svg>
            <span>روش ارسال سفارش</span>
          </h2>

          <div class="space-y-3">
            <label
              v-for="method in shippingMethods"
              :key="method.id"
              class="flex items-center justify-between p-4 rounded-2xl border cursor-pointer transition"
              :class="[
                selectedShippingMethodId === method.id
                  ? 'border-blue-600 bg-blue-50/50 shadow-sm'
                  : 'border-slate-200 hover:border-slate-300 bg-white'
              ]"
            >
              <div class="flex items-center gap-3">
                <input
                  type="radio"
                  :value="method.id"
                  v-model="selectedShippingMethodId"
                  class="text-blue-600 focus:ring-blue-500"
                />
                <div>
                  <h4 class="text-sm font-bold text-slate-800">{{ method.name }}</h4>
                  <p v-if="method.description" class="text-xs text-slate-500 mt-0.5">{{ method.description }}</p>
                </div>
              </div>
              <div class="text-xs font-bold text-slate-700">
                <span v-if="method.cost === 0">رایگان</span>
                <span v-else>{{ formatPrice(method.cost) }} تومان</span>
              </div>
            </label>
          </div>
        </div>
      </div>

      <!-- Financial Breakdown Sidebar (Cols 4) -->
      <div class="lg:col-span-4 bg-white p-6 rounded-3xl border border-slate-100 shadow-sm space-y-4">
        <h3 class="text-base font-extrabold text-slate-800 pb-3 border-b border-slate-100">
          صورتحساب سفارش
        </h3>

        <div class="space-y-3 text-xs text-slate-600">
          <div class="flex justify-between">
            <span>مبلغ کالاها:</span>
            <span class="font-bold text-slate-800">{{ formatPrice(estimate?.subtotal || cartStore.cart?.subtotal || 0) }} تومان</span>
          </div>

          <div v-if="(estimate?.discountAmount || cartStore.cart?.discountAmount || 0) > 0" class="flex justify-between text-red-600">
            <span>تخفیف:</span>
            <span class="font-bold">- {{ formatPrice(estimate?.discountAmount || cartStore.cart?.discountAmount || 0) }} تومان</span>
          </div>

          <div class="flex justify-between">
            <span>هزینه ارسال:</span>
            <span class="font-bold text-slate-800">
              <span v-if="estimate?.isFreeShipping" class="text-emerald-600">رایگان</span>
              <span v-else>{{ formatPrice(estimate?.shippingFee || 0) }} تومان</span>
            </span>
          </div>

          <div v-if="(estimate?.taxAmount || 0) > 0" class="flex justify-between">
            <span>مالیات و عوارض:</span>
            <span class="font-bold text-slate-800">{{ formatPrice(estimate?.taxAmount || 0) }} تومان</span>
          </div>

          <div class="pt-3 border-t border-slate-100 flex justify-between items-baseline text-sm">
            <span class="font-extrabold text-slate-800">مبلغ نهایی:</span>
            <div class="text-left">
              <span class="text-xl font-black text-blue-600">{{ formatPrice(estimate?.totalAmount || cartStore.cart?.finalTotal || 0) }}</span>
              <span class="text-xs text-slate-500 mr-1">تومان</span>
            </div>
          </div>
        </div>

        <!-- Error Message -->
        <p v-if="submitError" class="p-3 bg-red-50 border border-red-200 text-red-700 text-xs rounded-xl">
          {{ submitError }}
        </p>

        <!-- Place Order Button -->
        <button
          @click="handlePlaceOrder"
          :disabled="isSubmitting || !selectedShippingMethodId"
          class="w-full py-4 px-6 bg-emerald-600 hover:bg-emerald-700 disabled:bg-slate-300 text-white font-extrabold text-sm rounded-2xl shadow-lg shadow-emerald-600/20 transition flex items-center justify-center gap-2"
        >
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
          </svg>
          <span>{{ isSubmitting ? 'در حال ثبت سفارش...' : 'تأیید و پرداخت اینترنتی' }}</span>
        </button>

        <p class="text-[11px] text-slate-400 text-center leading-normal">
          با کلیک بر روی پرداخت، به درگاه امن بانکی شاپرک هدایت خواهید شد.
        </p>
      </div>
    </div>
  </div>
</template>
