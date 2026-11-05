<script setup lang="ts">
import type { ProductDetailDto, ProductVariantDto } from '~/types/api'

const route = useRoute()
const slug = computed(() => route.params.slug as string)
const api = useApi()
const cartStore = useCartStore()
const config = useRuntimeConfig()
const { setPageSeo } = useSeo()

// Fetch product details via SSR
const { data: product, pending, error } = await useAsyncData(`product-${slug.value}`, async () => {
  try {
    return await api.get<ProductDetailDto>(`/api/v1/storefront/catalog/products/${slug.value}`)
  } catch (err: any) {
    throw createError({ statusCode: 404, statusMessage: 'کالای مورد نظر یافت نشد یا حذف شده است.' })
  }
})

// Active variant & image state
const selectedVariant = ref<ProductVariantDto | null>(null)
const activeImageUrl = ref<string>('')
const quantity = ref(1)
const isAddingToCart = ref(false)
const addSuccessMessage = ref(false)

if (product.value) {
  const p = product.value
  selectedVariant.value = p.variants?.find((v) => v.isAvailable) || p.variants?.[0] || null
  const mainImg = p.images?.find((img) => img.isMain)?.imageUrl || p.images?.[0]?.imageUrl
  activeImageUrl.value = mainImg ? (mainImg.startsWith('http') ? mainImg : `${config.public.apiBaseUrl}${mainImg}`) : '/images/placeholder.svg'

  // Set Rich SEO with Product Schema & Breadcrumbs
  const primaryCat = p.categories?.find((c) => c.isPrimary) || p.categories?.[0]
  setPageSeo({
    title: p.metaTitle || p.name,
    description: p.metaDescription || p.shortDescription || p.name,
    canonicalPath: `/p/${p.slug}`,
    image: mainImg,
    type: 'product',
    product: p,
    breadcrumbs: [
      { name: 'محصولات', path: '/products' },
      ...(primaryCat ? [{ name: primaryCat.name, path: `/c/${primaryCat.slug}` }] : []),
      { name: p.name, path: `/p/${p.slug}` }
    ]
  })
}

// Current price depending on variant selection
const currentPrice = computed(() => selectedVariant.value?.price ?? product.value?.price ?? 0)
const comparePrice = computed(() => selectedVariant.value?.compareAtPrice ?? product.value?.compareAtPrice)

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)

const handleAddToCart = async () => {
  if (!selectedVariant.value) return
  isAddingToCart.value = true
  try {
    await cartStore.addItem(selectedVariant.value.id, quantity.value)
    addSuccessMessage.value = true
    setTimeout(() => {
      addSuccessMessage.value = false
    }, 4000)
  } catch (err: any) {
    alert(err?.message || 'خطا در افزودن به سبد خرید')
  } finally {
    isAddingToCart.value = false
  }
}
</script>

<template>
  <div v-if="product" class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">
    <!-- Breadcrumbs -->
    <Breadcrumbs
      :items="[
        { name: 'محصولات', path: '/products' },
        ...(product.categories?.[0] ? [{ name: product.categories[0].name, path: `/c/${product.categories[0].slug}` }] : []),
        { name: product.name, path: `/p/${product.slug}` }
      ]"
    />

    <!-- Main Product Section -->
    <div class="bg-white rounded-3xl border border-slate-100 p-6 sm:p-10 shadow-sm grid grid-cols-1 lg:grid-cols-12 gap-10">
      <!-- Image Gallery (Cols 5) -->
      <div class="lg:col-span-5 space-y-4">
        <div class="aspect-square bg-slate-50 rounded-2xl overflow-hidden border border-slate-100 flex items-center justify-center p-4">
          <img
            :src="activeImageUrl"
            :alt="product.name"
            class="w-full h-full object-contain"
          />
        </div>

        <!-- Thumbnails -->
        <div v-if="product.images && product.images.length > 1" class="flex gap-3 overflow-x-auto pb-2">
          <button
            v-for="img in product.images"
            :key="img.id"
            @click="activeImageUrl = img.imageUrl.startsWith('http') ? img.imageUrl : `${config.public.apiBaseUrl}${img.imageUrl}`"
            class="w-16 h-16 rounded-xl border-2 overflow-hidden flex-shrink-0 p-1 bg-slate-50 transition"
            :class="[activeImageUrl.includes(img.imageUrl) ? 'border-blue-600' : 'border-slate-200 hover:border-slate-400']"
          >
            <img :src="img.imageUrl.startsWith('http') ? img.imageUrl : `${config.public.apiBaseUrl}${img.imageUrl}`" :alt="img.altText || product.name" class="w-full h-full object-contain" />
          </button>
        </div>
      </div>

      <!-- Info & Variant Selector (Cols 7) -->
      <div class="lg:col-span-7 flex flex-col justify-between space-y-6">
        <div class="space-y-4">
          <!-- Brand & SKU -->
          <div class="flex items-center justify-between text-xs text-slate-500 pb-2 border-b border-slate-100">
            <span v-if="product.brand" class="font-bold text-blue-600">برند: {{ product.brand.name }}</span>
            <span class="force-ltr font-mono text-slate-400">شناسه کالا: {{ selectedVariant?.sku || product.sku }}</span>
          </div>

          <h1 class="text-xl sm:text-2xl font-black text-slate-900 leading-snug">
            {{ product.name }}
          </h1>

          <p v-if="product.shortDescription" class="text-sm text-slate-600 leading-relaxed">
            {{ product.shortDescription }}
          </p>

          <!-- Variants Selector -->
          <div v-if="product.variants && product.variants.length > 1" class="space-y-3 pt-2">
            <label class="block text-xs font-bold text-slate-700">انتخاب تنوع محصول:</label>
            <div class="flex flex-wrap gap-2.5">
              <button
                v-for="v in product.variants"
                :key="v.id"
                @click="selectedVariant = v"
                class="px-4 py-2.5 rounded-xl text-xs font-bold border transition flex items-center gap-2"
                :class="[
                  selectedVariant?.id === v.id
                    ? 'border-blue-600 bg-blue-50 text-blue-700 shadow-sm'
                    : 'border-slate-200 text-slate-700 hover:border-slate-400 bg-white'
                ]"
              >
                <span>{{ Object.values(v.attributes).join(' / ') || v.sku }}</span>
                <span class="text-[10px] text-slate-400">({{ formatPrice(v.price) }} ت)</span>
              </button>
            </div>
          </div>

          <!-- Stock Status -->
          <div class="flex items-center gap-2 pt-2">
            <span
              class="w-2.5 h-2.5 rounded-full"
              :class="[product.isAvailable ? 'bg-emerald-500' : 'bg-red-500']"
            ></span>
            <span class="text-xs font-medium" :class="[product.isAvailable ? 'text-emerald-700' : 'text-red-700']">
              {{ product.isAvailable ? 'موجود در انبار و آماده ارسال' : 'ناموجود' }}
            </span>
          </div>
        </div>

        <!-- Price & Cart Actions Box -->
        <div class="bg-slate-50 p-6 rounded-2xl border border-slate-100 space-y-4">
          <div class="flex items-baseline justify-between">
            <span class="text-xs text-slate-500">قیمت مصرف‌کننده:</span>
            <div class="text-left">
              <div v-if="comparePrice && comparePrice > currentPrice" class="text-xs text-slate-400 line-through">
                {{ formatPrice(comparePrice) }} تومان
              </div>
              <div class="text-2xl font-black text-slate-900 flex items-center gap-1.5">
                <span>{{ formatPrice(currentPrice) }}</span>
                <span class="text-xs font-normal text-slate-500">تومان</span>
              </div>
            </div>
          </div>

          <!-- Quantity & Add to Cart -->
          <div class="flex items-center gap-4 pt-2">
            <!-- Quantity Controls -->
            <div class="flex items-center border border-slate-200 bg-white rounded-xl overflow-hidden shadow-sm">
              <button
                @click="quantity > 1 ? quantity-- : null"
                class="px-3.5 py-2 text-slate-600 hover:bg-slate-100 transition"
                aria-label="کاهش تعداد"
              >
                -
              </button>
              <span class="px-4 py-2 text-sm font-bold text-slate-800 min-w-[2.5rem] text-center">
                {{ quantity }}
              </span>
              <button
                @click="quantity++"
                class="px-3.5 py-2 text-slate-600 hover:bg-slate-100 transition"
                aria-label="افزایش تعداد"
              >
                +
              </button>
            </div>

            <!-- Add Button -->
            <button
              @click="handleAddToCart"
              :disabled="!product.isAvailable || isAddingToCart"
              class="flex-1 py-3 px-6 bg-blue-600 hover:bg-blue-700 disabled:bg-slate-300 text-white font-extrabold text-sm rounded-xl shadow-lg shadow-blue-500/20 transition flex items-center justify-center gap-2"
            >
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z" />
              </svg>
              <span>{{ isAddingToCart ? 'در حال افزودن...' : 'افزودن به سبد خرید' }}</span>
            </button>
          </div>

          <!-- Success Alert -->
          <div
            v-if="addSuccessMessage"
            class="p-3 bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs rounded-xl flex items-center justify-between"
          >
            <span>کالا با موفقیت به سبد خرید اضافه گردید.</span>
            <NuxtLink to="/cart" class="font-bold underline text-emerald-900">مشاهده سبد خرید</NuxtLink>
          </div>
        </div>
      </div>
    </div>

    <!-- Product Description & Specifications -->
    <div class="bg-white rounded-3xl border border-slate-100 p-6 sm:p-10 shadow-sm space-y-8">
      <!-- Full Description -->
      <div v-if="product.fullDescription">
        <h2 class="text-lg font-extrabold text-slate-800 mb-4 pb-2 border-b border-slate-100">
          نقد و بررسی تخصصی کالا
        </h2>
        <div class="text-sm text-slate-600 leading-relaxed space-y-3 prose max-w-none">
          <p>{{ product.fullDescription }}</p>
        </div>
      </div>

      <!-- Specifications Table -->
      <div v-if="product.specifications && product.specifications.length > 0">
        <h2 class="text-lg font-extrabold text-slate-800 mb-4 pb-2 border-b border-slate-100">
          مشخصات فنی
        </h2>

        <div class="border border-slate-100 rounded-2xl overflow-hidden">
          <table class="w-full text-xs text-right">
            <tbody>
              <tr
                v-for="(spec, index) in product.specifications"
                :key="index"
                class="border-b border-slate-100 last:border-0"
                :class="[index % 2 === 0 ? 'bg-slate-50/50' : 'bg-white']"
              >
                <td class="py-3 px-4 font-bold text-slate-600 w-1/3 sm:w-1/4">
                  {{ spec.key }}
                </td>
                <td class="py-3 px-4 text-slate-800">
                  {{ spec.value }}
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  </div>
</template>
