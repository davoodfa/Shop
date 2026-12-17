<script setup lang="ts">
import type { ProductSummaryDto } from '~/types/api'

const props = defineProps<{
  product: ProductSummaryDto
}>()

const { currencyUnit, storeName } = useStoreSettings()
const cartStore = useCartStore()

const isUpdating = ref(false)
const actionError = ref('')
let errorTimer: ReturnType<typeof setTimeout> | null = null

const showActionError = (msg: string) => {
  actionError.value = msg
  if (errorTimer) clearTimeout(errorTimer)
  errorTimer = setTimeout(() => {
    actionError.value = ''
  }, 3500)
}

onBeforeUnmount(() => {
  if (errorTimer) clearTimeout(errorTimer)
})

const cartItem = computed(() => cartStore.findCartItem(props.product))

const isAtMaxStock = computed(() => {
  if (!cartItem.value) return false
  if (cartItem.value.availableStock === undefined || cartItem.value.availableStock === null) return false
  return cartItem.value.quantity >= cartItem.value.availableStock
})

const handleAdd = async () => {
  if (!props.product.isAvailable || isUpdating.value) return
  isUpdating.value = true
  actionError.value = ''
  try {
    const variantId = await cartStore.resolveProductVariantId(props.product)
    if (!variantId) {
      showActionError('تنوع فعالی برای این کالا یافت نشد.')
      return
    }
    const updatedCart = await cartStore.addItem(variantId, 1)
    const addedItem = updatedCart?.items?.find((i) => (i.productVariantId || i.variantId) === variantId)
    if (addedItem && addedItem.availableStock !== undefined && addedItem.availableStock <= 0) {
      await cartStore.removeItem(addedItem.id)
      showActionError('موجودی این کالا به اتمام رسیده است.')
    }
  } catch (err: any) {
    showActionError(err?.message || 'خطا در افزودن به سبد خرید')
  } finally {
    isUpdating.value = false
  }
}

const handleIncrement = async () => {
  if (!cartItem.value || isUpdating.value) return
  if (isAtMaxStock.value) {
    showActionError('حداکثر موجودی انبار انتخاب شده است.')
    return
  }
  isUpdating.value = true
  actionError.value = ''
  try {
    await cartStore.updateQuantity(cartItem.value.id, cartItem.value.quantity + 1)
  } catch (err: any) {
    showActionError(err?.message || 'موجودی کالا کافی نیست.')
  } finally {
    isUpdating.value = false
  }
}

const handleDecrement = async () => {
  if (!cartItem.value || isUpdating.value) return
  isUpdating.value = true
  actionError.value = ''
  try {
    if (cartItem.value.quantity <= 1) {
      await cartStore.removeItem(cartItem.value.id)
    } else {
      await cartStore.updateQuantity(cartItem.value.id, cartItem.value.quantity - 1)
    }
  } catch (err: any) {
    showActionError(err?.message || 'خطا در بروزرسانی سبد خرید')
  } finally {
    isUpdating.value = false
  }
}

const { resolveImage } = useMediaUrl()

const imageUrl = computed(() => resolveImage(props.product.mainImageUrl))

const formatPrice = (val: number) => {
  return new Intl.NumberFormat('fa-IR').format(val)
}

const discountPercent = computed(() => {
  if (props.product.discountPercentage && props.product.discountPercentage > 0) {
    return Math.round(props.product.discountPercentage)
  }
  if (props.product.compareAtPrice && props.product.compareAtPrice > props.product.price) {
    return Math.round(((props.product.compareAtPrice - props.product.price) / props.product.compareAtPrice) * 100)
  }
  return null
})
</script>

<template>
  <div class="group bg-white rounded-2xl border border-slate-200/80 p-3 sm:p-4 shadow-sm hover:shadow-xl hover:border-primary-300 transition-all duration-300 flex flex-col relative h-full">
    <!-- Discount Badge -->
    <div
      v-if="discountPercent"
      class="absolute top-3 right-3 bg-accent-500 text-white text-xs font-bold px-2 py-0.5 rounded-lg z-10 shadow-sm"
    >
      {{ discountPercent }}٪ تخفیف
    </div>

    <!-- Product Image with 1:1 Aspect Ratio -->
    <NuxtLink
      :to="`/p/${product.slug}`"
      class="block aspect-square w-full rounded-xl overflow-hidden bg-slate-50/80 relative mb-3"
    >
      <img
        :src="imageUrl"
        :alt="product.name"
        width="300"
        height="300"
        loading="lazy"
        decoding="async"
        class="w-full h-full object-contain p-2 group-hover:scale-105 transition-transform duration-300"
      />
    </NuxtLink>

    <!-- Meta: Category & Brand -->
    <div class="flex items-center justify-between text-xs text-slate-400 mb-1.5 gap-2">
      <span class="truncate">{{ product.primaryCategoryName || storeName }}</span>
      <span v-if="product.brandName" class="font-medium text-slate-600 flex-shrink-0">{{ product.brandName }}</span>
    </div>

    <!-- Product Title (Estedad 600, 2 lines) -->
    <NuxtLink :to="`/p/${product.slug}`" class="block mb-2">
      <h3 class="text-sm font-semibold text-slate-800 line-clamp-2 leading-relaxed group-hover:text-primary-600 transition-colors h-11">
        {{ product.name }}
      </h3>
    </NuxtLink>

    <!-- Rating if available -->
    <div v-if="(product.reviewsCount ?? 0) > 0" class="flex items-center gap-1 text-xs text-accent-600 mb-2">
      <svg class="w-3.5 h-3.5 fill-current" viewBox="0 0 20 20">
        <path d="M9.049 2.927c.3-.921 1.603-.921 1.902 0l1.07 3.292a1 1 0 00.95.69h3.462c.969 0 1.371 1.24.588 1.81l-2.8 2.034a1 1 0 00-.364 1.118l1.07 3.292c.3.921-.755 1.688-1.54 1.118l-2.8-2.034a1 1 0 00-1.175 0l-2.8 2.034c-.784.57-1.838-.197-1.539-1.118l1.07-3.292a1 1 0 00-.364-1.118L2.98 8.72c-.783-.57-.38-1.81.588-1.81h3.461a1 1 0 00.951-.69l1.07-3.292z" />
      </svg>
      <span class="font-bold">{{ (product.averageRating || 0).toFixed(1) }}</span>
      <span class="text-slate-400 text-[10px]">({{ product.reviewsCount }})</span>
    </div>

    <!-- Price & Action -->
    <div class="mt-auto pt-3 flex items-center justify-between border-t border-slate-100 gap-2">
      <div class="min-w-0">
        <div v-if="product.compareAtPrice && product.compareAtPrice > product.price" class="text-xs text-slate-400 line-through">
          {{ formatPrice(product.compareAtPrice) }}
        </div>
        <div class="text-sm sm:text-base font-bold text-slate-900 flex items-center gap-1 font-price">
          <span>{{ formatPrice(product.price) }}</span>
          <span class="text-xs font-normal text-slate-500">{{ currencyUnit }}</span>
        </div>
      </div>

      <!-- Inline Quantity Stepper when in Cart -->
      <div
        v-if="cartItem && cartItem.quantity > 0"
        class="inline-flex items-center rounded-xl border border-primary-200 bg-primary-50/70 shadow-sm overflow-hidden flex-shrink-0"
      >
        <button
          type="button"
          :disabled="isUpdating"
          @click="handleDecrement"
          class="w-7 h-8 sm:w-8 sm:h-9 flex items-center justify-center text-primary-700 hover:bg-primary-100 active:bg-primary-200 disabled:opacity-40 transition-colors cursor-pointer"
          :class="cartItem.quantity === 1 ? 'hover:text-rose-600 hover:bg-rose-50' : ''"
          :aria-label="cartItem.quantity === 1 ? 'حذف از سبد خرید' : 'کاهش تعداد'"
          :title="cartItem.quantity === 1 ? 'حذف از سبد خرید' : 'کاهش تعداد'"
        >
          <svg v-if="cartItem.quantity === 1" class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
          </svg>
          <svg v-else class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M20 12H4" />
          </svg>
        </button>

        <span class="min-w-[1.5rem] sm:min-w-[1.75rem] px-1 text-center text-xs sm:text-sm font-bold text-primary-800 select-none font-price">
          <span v-if="isUpdating" class="inline-block w-3 h-3 border-2 border-primary-600 border-t-transparent rounded-full animate-spin align-middle" />
          <template v-else>{{ formatPrice(cartItem.quantity) }}</template>
        </span>

        <button
          type="button"
          :disabled="isUpdating || isAtMaxStock"
          @click="handleIncrement"
          class="w-7 h-8 sm:w-8 sm:h-9 flex items-center justify-center bg-primary-600 text-white hover:bg-primary-700 active:bg-primary-800 disabled:bg-slate-300 disabled:cursor-not-allowed transition-colors cursor-pointer"
          :aria-label="`افزایش تعداد ${product.name}`"
          :title="isAtMaxStock ? 'حداکثر موجودی انبار' : 'افزایش تعداد'"
        >
          <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M12 4v16m8-8H4" />
          </svg>
        </button>
      </div>

      <!-- Add to Cart Button -->
      <button
        v-else
        type="button"
        :disabled="!product.isAvailable || isUpdating"
        @click="handleAdd"
        class="p-2 sm:p-2.5 rounded-xl bg-primary-50 text-primary-600 hover:bg-primary-600 hover:text-white disabled:opacity-40 disabled:cursor-not-allowed transition-colors flex-shrink-0 shadow-sm cursor-pointer"
        :aria-label="product.isAvailable ? `افزودن ${product.name} به سبد خرید` : 'ناموجود'"
        :title="product.isAvailable ? 'افزودن به سبد خرید' : 'ناموجود'"
      >
        <svg v-if="isUpdating" class="w-5 h-5 animate-spin" fill="none" viewBox="0 0 24 24">
          <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="3" />
          <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v3a5 5 0 00-5 5H4z" />
        </svg>
        <svg v-else class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M12 4v16m8-8H4" />
        </svg>
      </button>
    </div>

    <!-- Inline Error Feedback -->
    <p v-if="actionError" class="text-[11px] text-rose-600 mt-1.5 text-center font-medium">
      {{ actionError }}
    </p>
  </div>
</template>
