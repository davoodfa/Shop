<script setup lang="ts">
const cartStore = useCartStore()
const { setPageSeo } = useSeo()
const { currencyUnit } = useStoreSettings()
const config = useRuntimeConfig()

setPageSeo({
  title: 'سبد خرید',
  description: 'مشاهده و مدیریت اقلام موجود در سبد خرید',
  noindex: true
})

const couponInput = ref('')
const couponError = ref('')
const couponSuccess = ref('')
const isCouponLoading = ref(false)

onMounted(async () => {
  await cartStore.fetchCart()
})

const formatPrice = (val?: number) => {
  if (val === undefined || val === null || isNaN(val)) return '۰'
  return new Intl.NumberFormat('fa-IR').format(val)
}

const getItemUnitPrice = (item: any) => item.finalUnitPrice ?? item.unitPrice ?? item.salePrice ?? item.basePrice ?? 0
const getItemTotalPrice = (item: any) => item.lineTotal ?? item.totalPrice ?? (getItemUnitPrice(item) * (item.quantity || 1))
const getItemImageUrl = (item: any) => item.mainImageUrl || item.productImageUrl || ''
const getItemStockStatus = (item: any) => ({
  isInStock: item.isInStock ?? true,
  availableStock: item.availableStock ?? 0
})

const handleApplyCoupon = async () => {
  if (!couponInput.value.trim()) return
  couponError.value = ''
  couponSuccess.value = ''
  isCouponLoading.value = true
  try {
    await cartStore.applyCoupon(couponInput.value.trim())
    couponSuccess.value = 'کد تخفیف با موفقیت اعمال گردید.'
    couponInput.value = ''
  } catch (err: any) {
    couponError.value = err?.message || 'کد تخفیف نامعتبر است یا شرایط آن احراز نشده است.'
  } finally {
    isCouponLoading.value = false
  }
}

const handleRemoveCoupon = async () => {
  couponError.value = ''
  couponSuccess.value = ''
  try {
    await cartStore.removeCoupon()
  } catch (err: any) {
    couponError.value = err?.message || 'خطا در حذف کوپن'
  }
}
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <h1 class="text-2xl font-bold text-slate-800">سبد خرید شما</h1>

    <div v-if="cartStore.isLoading && !cartStore.cart" class="py-16">
      <LoadingSpinner />
    </div>

    <!-- Empty State -->
    <div
      v-else-if="!cartStore.cart || cartStore.cart.items.length === 0"
      class="text-center py-20 bg-white rounded-3xl border border-slate-100 shadow-sm p-8 max-w-lg mx-auto"
    >
      <div class="w-20 h-20 bg-primary-50 text-primary-600 rounded-3xl flex items-center justify-center mx-auto mb-4">
        <svg class="w-10 h-10" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 3h2l.4 2M7 13h10l4-8H5.4M7 13L5.4 5M7 13l-2.293 2.293c-.63.63-.184 1.707.707 1.707H17m0 0a2 2 0 100 4 2 2 0 000-4zm-8 2a2 2 0 11-4 0 2 2 0 014 0z" />
        </svg>
      </div>
      <h2 class="text-lg font-bold text-slate-800 mb-2">سبد خرید شما خالی است!</h2>
      <p class="text-xs text-slate-500 mb-6">می‌توانید برای مشاهده محصولات به صفحه اصلی یا آرشیو کالاها مراجعه کنید.</p>
      <NuxtLink
        to="/products"
        class="inline-block py-3 px-8 bg-primary-600 hover:bg-primary-500 text-white font-bold text-sm rounded-2xl shadow-lg shadow-primary-600/20 transition"
      >
        مشاهده محصولات فروشگاه
      </NuxtLink>
    </div>

    <!-- Cart Layout -->
    <div v-else class="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
      <!-- Items List (Cols 8) -->
      <div class="lg:col-span-8 bg-white rounded-3xl border border-slate-100 shadow-sm overflow-hidden divide-y divide-slate-100">
        <div
          v-for="item in cartStore.cart.items"
          :key="item.id"
          class="p-4 sm:p-6 flex flex-col sm:flex-row items-center justify-between gap-4"
        >
          <!-- Product Info -->
          <div class="flex items-center gap-4 w-full sm:w-auto">
            <div class="w-20 h-20 rounded-2xl bg-slate-50 border border-slate-100 p-2 flex-shrink-0 flex items-center justify-center">
              <img
                :src="getItemImageUrl(item)?.startsWith('http') ? getItemImageUrl(item).replace(/\.svg$/, '.webp') : (getItemImageUrl(item) ? `${config.public.apiBaseUrl}${getItemImageUrl(item).replace(/\.svg$/, '.webp')}` : '/images/placeholder.svg')"
                :alt="item.productName"
                class="w-full h-full object-contain"
              />
            </div>
            <div>
              <NuxtLink :to="item.productSlug ? `/p/${item.productSlug}` : '/products'" class="text-sm font-bold text-slate-800 hover:text-blue-600 transition">
                {{ item.productName }}
              </NuxtLink>
              <div class="text-xs text-slate-400 mt-1 font-mono">
                SKU: {{ item.sku }}
              </div>
              <div class="text-xs text-slate-500 mt-1">
                قیمت واحد: {{ formatPrice(getItemUnitPrice(item)) }} {{ currencyUnit }}
              </div>
              <!-- Stock Status -->
              <div class="mt-1.5 flex items-center gap-2">
                <span 
                  class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-bold"
                  :class="getItemStockStatus(item).isInStock ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-700'"
                >
                  <span class="w-1.5 h-1.5 rounded-full" :class="getItemStockStatus(item).isInStock ? 'bg-emerald-500' : 'bg-red-500'"></span>
                  {{ getItemStockStatus(item).isInStock ? `موجود (${getItemStockStatus(item).availableStock} عدد)` : 'ناموجود' }}
                </span>
              </div>
            </div>
          </div>

          <!-- Quantity & Total -->
          <div class="flex items-center justify-between sm:justify-end gap-6 w-full sm:w-auto pt-2 sm:pt-0 border-t sm:border-t-0 border-slate-50">
            <!-- Quantity buttons -->
            <div class="flex items-center border border-slate-200 rounded-xl overflow-hidden bg-white shadow-sm">
              <button
                @click="item.quantity > 1 ? cartStore.updateQuantity(item.id, item.quantity - 1) : cartStore.removeItem(item.id)"
                class="px-3 py-1.5 text-slate-600 hover:bg-slate-100 transition text-sm"
                aria-label="کاهش"
              >
                -
              </button>
              <span class="px-3 py-1.5 text-xs font-bold text-slate-800 min-w-[2rem] text-center">
                {{ item.quantity }}
              </span>
              <button
                @click="getItemStockStatus(item).isInStock && getItemStockStatus(item).availableStock > item.quantity ? cartStore.updateQuantity(item.id, item.quantity + 1) : null"
                :disabled="!getItemStockStatus(item).isInStock || getItemStockStatus(item).availableStock <= item.quantity"
                :class="getItemStockStatus(item).isInStock && getItemStockStatus(item).availableStock > item.quantity 
                  ? 'px-3 py-1.5 text-slate-600 hover:bg-slate-100 transition text-sm' 
                  : 'px-3 py-1.5 text-slate-300 cursor-not-allowed text-sm'"
                aria-label="افزایش"
                title="موجودی کافی برای افزایش تعداد وجود ندارد"
              >
                +
              </button>
            </div>

            <!-- Total Price -->
            <div class="text-left min-w-[6rem]">
              <span class="text-sm font-black text-slate-900 block">{{ formatPrice(getItemTotalPrice(item)) }}</span>
              <span class="text-[10px] text-slate-400">{{ currencyUnit }}</span>
            </div>

            <!-- Remove Button -->
            <button
              @click="cartStore.removeItem(item.id)"
              class="text-slate-400 hover:text-red-600 transition p-1.5"
              aria-label="حذف از سبد"
            >
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
              </svg>
            </button>
          </div>
        </div>
      </div>

      <!-- Summary & Coupon Sidebar (Cols 4) -->
      <div class="lg:col-span-4 space-y-4">
        <!-- Coupon Form -->
        <div class="bg-white p-6 rounded-3xl border border-slate-100 shadow-sm space-y-3">
          <label class="block text-xs font-bold text-slate-700">کد تخفیف:</label>
          <div v-if="cartStore.cart.couponCode" class="flex items-center justify-between p-3 bg-blue-50 border border-blue-200 rounded-xl text-xs text-blue-800">
            <span>کد اعمال شده: <strong>{{ cartStore.cart.couponCode }}</strong></span>
            <button @click="handleRemoveCoupon" class="text-red-600 hover:underline font-bold">حذف</button>
          </div>
          <form v-else @submit.prevent="handleApplyCoupon" class="flex gap-2">
            <input
              v-model="couponInput"
              type="text"
              placeholder="کد تخفیف خود را وارد کنید"
              class="flex-1 bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 uppercase"
            />
            <button
              type="submit"
              :disabled="isCouponLoading"
              class="px-4 py-2 bg-slate-800 hover:bg-slate-900 disabled:bg-slate-400 text-white font-bold text-xs rounded-xl transition"
            >
              اعمال
            </button>
          </form>
          <p v-if="couponSuccess" class="text-xs text-emerald-600">{{ couponSuccess }}</p>
          <p v-if="couponError" class="text-xs text-red-600">{{ couponError }}</p>
        </div>

        <!-- Order Summary Box -->
        <div class="bg-white p-6 rounded-3xl border border-slate-100 shadow-sm space-y-4">
          <h3 class="text-base font-extrabold text-slate-800 pb-3 border-b border-slate-100">
            خلاصه سبد خرید
          </h3>

          <div class="space-y-3 text-xs text-slate-600">
            <div class="flex justify-between">
              <span>جمع اقلام:</span>
              <span class="font-bold text-slate-800">{{ formatPrice(cartStore.cart.subtotal) }} {{ currencyUnit }}</span>
            </div>

            <div v-if="cartStore.cart.discountAmount > 0" class="flex justify-between text-red-600">
              <span>تخفیف کالاها:</span>
              <span class="font-bold">- {{ formatPrice(cartStore.cart.discountAmount) }} {{ currencyUnit }}</span>
            </div>

            <div class="flex justify-between text-slate-500">
              <span>هزینه ارسال:</span>
              <span>محاسبه در مرحله بعد</span>
            </div>

            <div class="pt-3 border-t border-slate-100 flex justify-between items-baseline text-sm">
              <span class="font-extrabold text-slate-800">مبلغ قابل پرداخت:</span>
              <div class="text-left">
                <span class="text-xl font-black text-slate-900 font-price">{{ formatPrice(cartStore.cart.finalTotal) }}</span>
                <span class="text-xs text-slate-500 mr-1">{{ currencyUnit }}</span>
              </div>
            </div>
          </div>

          <NuxtLink
            to="/checkout"
            class="block w-full py-3.5 px-6 bg-primary-600 hover:bg-primary-500 text-white font-black text-center text-sm rounded-2xl shadow-lg shadow-primary-600/20 transition"
          >
            ادامه فرآیند خرید سوپرمارکتی
          </NuxtLink>
        </div>
      </div>
    </div>
  </div>
</template>
