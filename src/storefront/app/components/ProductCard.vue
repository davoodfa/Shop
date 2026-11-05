<script setup lang="ts">
import type { ProductSummaryDto } from '~/types/api'

const props = defineProps<{
  product: ProductSummaryDto
}>()

const config = useRuntimeConfig()
const cartStore = useCartStore()
const isAdding = ref(false)
const addedSuccess = ref(false)

const imageUrl = computed(() => {
  if (!props.product.mainImageUrl) {
    return '/images/placeholder.svg'
  }
  return props.product.mainImageUrl.startsWith('http')
    ? props.product.mainImageUrl
    : `${config.public.apiBaseUrl}${props.product.mainImageUrl}`
})

const formatPrice = (val: number) => {
  return new Intl.NumberFormat('fa-IR').format(val)
}

const handleQuickAdd = async () => {
  isAdding.value = true
  try {
    // Note: Quick add adds the default variant if variantId is unknown or redirects to product page
    // Here we navigate to product page if variants exist, or add directly
    await navigateTo(`/p/${props.product.slug}`)
  } finally {
    isAdding.value = false
  }
}
</script>

<template>
  <div class="group bg-white rounded-2xl border border-slate-100 p-4 shadow-sm hover:shadow-xl transition-all duration-300 flex flex-col relative">
    <!-- Discount Badge -->
    <div
      v-if="product.compareAtPrice && product.compareAtPrice > product.price"
      class="absolute top-3 right-3 bg-red-500 text-white text-xs font-bold px-2 py-1 rounded-lg z-10 shadow-sm"
    >
      {{ Math.round(((product.compareAtPrice - product.price) / product.compareAtPrice) * 100) }}٪ تخفیف
    </div>

    <!-- Product Image -->
    <NuxtLink :to="`/p/${product.slug}`" class="block aspect-square w-full rounded-xl overflow-hidden bg-slate-50 relative mb-4">
      <img
        :src="imageUrl"
        :alt="product.name"
        loading="lazy"
        class="w-full h-full object-contain p-2 group-hover:scale-105 transition-transform duration-300"
      />
    </NuxtLink>

    <!-- Meta: Category & Brand -->
    <div class="flex items-center justify-between text-xs text-slate-400 mb-1">
      <span>{{ product.primaryCategoryName || 'کالای دیجیتال' }}</span>
      <span v-if="product.brandName" class="font-medium text-slate-500">{{ product.brandName }}</span>
    </div>

    <!-- Product Title -->
    <NuxtLink :to="`/p/${product.slug}`" class="block">
      <h3 class="text-sm font-bold text-slate-800 line-clamp-2 leading-snug group-hover:text-blue-600 transition-colors h-10">
        {{ product.name }}
      </h3>
    </NuxtLink>

    <!-- Price & Action -->
    <div class="mt-auto pt-4 flex items-center justify-between border-t border-slate-50">
      <div>
        <div v-if="product.compareAtPrice && product.compareAtPrice > product.price" class="text-xs text-slate-400 line-through">
          {{ formatPrice(product.compareAtPrice) }}
        </div>
        <div class="text-base font-extrabold text-slate-900 flex items-center gap-1">
          <span>{{ formatPrice(product.price) }}</span>
          <span class="text-xs font-normal text-slate-500">تومان</span>
        </div>
      </div>

      <NuxtLink
        :to="`/p/${product.slug}`"
        class="p-2.5 rounded-xl bg-blue-50 text-blue-600 hover:bg-blue-600 hover:text-white transition-colors"
        aria-label="مشاهده کالا"
      >
        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
        </svg>
      </NuxtLink>
    </div>
  </div>
</template>
