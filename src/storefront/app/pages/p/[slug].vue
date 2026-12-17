<script setup lang="ts">
import type { ProductDetailDto, ProductVariantDto } from '~/types/api'

interface ProductReviewItem {
  id: string
  customerName: string
  rating: number
  title: string
  comment: string
  isVerifiedPurchase: boolean
  createdAtUtc: string
}

interface ProductReviewsSummary {
  averageRating: number
  totalReviews: number
  fiveStarCount: number
  fourStarCount: number
  threeStarCount: number
  twoStarCount: number
  oneStarCount: number
  reviews: {
    items: ProductReviewItem[]
    totalCount: number
    pageNumber: number
    pageSize: number
  }
}

const route = useRoute()
const { currencyUnit, storeName, settings } = useStoreSettings()
const slug = computed(() => route.params.slug as string)
const api = useApi()
const cartStore = useCartStore()
const authStore = useAuthStore()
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

const formatImgUrl = (url: string | undefined) => {
  if (!url) return '/images/placeholder.svg'
  let clean = url
  if (clean.endsWith('.svg') && !clean.includes('/brands/')) {
    clean = clean.replace(/\.svg$/, '.webp')
  }
  return clean.startsWith('http') ? clean : `${config.public.apiBaseUrl}${clean}`
}

if (product.value) {
  const p = product.value
  selectedVariant.value = p.variants?.find((v) => v.isAvailable) || p.variants?.[0] || null
  const mainImg = p.images?.find((img) => img.isMain)?.imageUrl || p.images?.[0]?.imageUrl
  activeImageUrl.value = formatImgUrl(mainImg)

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
const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR')
  } catch {
    return iso
  }
}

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

// --- Product Reviews Section ---
const reviewsSummary = ref<ProductReviewsSummary | null>(null)
const isLoadingReviews = ref(false)
const reviewRating = ref(5)
const reviewTitle = ref('')
const reviewComment = ref('')
const isSubmittingReview = ref(false)
const reviewSuccessMsg = ref('')
const reviewErrorMsg = ref('')

const loadReviews = async () => {
  if (!product.value?.id) return
  isLoadingReviews.value = true
  try {
    const res = await api.get<ProductReviewsSummary>(`/api/v1/storefront/catalog/products/${product.value.id}/reviews`)
    reviewsSummary.value = res
  } catch {
    // Graceful fallback
  } finally {
    isLoadingReviews.value = false
  }
}

onMounted(() => {
  loadReviews()
})

const handleSubmitReview = async () => {
  if (!authStore.isAuthenticated) {
    reviewErrorMsg.value = 'برای ثبت نظر ابتدا باید وارد حساب کاربری خود شوید.'
    return
  }
  if (!reviewComment.value.trim()) {
    reviewErrorMsg.value = 'لطفاً نظر خود را بنویسید.'
    return
  }

  isSubmittingReview.value = true
  reviewErrorMsg.value = ''
  reviewSuccessMsg.value = ''

  try {
    await api.post(`/api/v1/storefront/catalog/products/${product.value!.id}/reviews`, {
      rating: reviewRating.value,
      title: reviewTitle.value.trim(),
      comment: reviewComment.value.trim()
    })
    reviewSuccessMsg.value = 'دیدگاه شما با موفقیت ثبت شد و پس از بررسی تیم نظارت منتشر خواهد شد.'
    reviewTitle.value = ''
    reviewComment.value = ''
    reviewRating.value = 5
  } catch (err: any) {
    reviewErrorMsg.value = err?.message || 'خطا در ارسال نظر. ممکن است قبلاً برای این محصول دیدگاه ثبت کرده باشید.'
  } finally {
    isSubmittingReview.value = false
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
            @click="activeImageUrl = formatImgUrl(img.imageUrl)"
            class="w-16 h-16 rounded-xl border border-slate-200 overflow-hidden flex-shrink-0 p-1 hover:border-emerald-500 transition"
          >
            <img :src="formatImgUrl(img.imageUrl)" :alt="product.name" class="w-full h-full object-contain" />
          </button>
        </div>
      </div>

      <!-- Info & Purchase (Cols 7) -->
      <div class="lg:col-span-7 flex flex-col justify-between space-y-6">
        <div class="space-y-4">
          <!-- Brand & Badges -->
          <div class="flex items-center justify-between">
            <span v-if="product.brandName" class="text-xs font-bold text-primary-700 bg-primary-50 px-3 py-1 rounded-full">
              {{ product.brandName }}
            </span>
            <span v-if="product.isFeatured" class="text-xs font-bold text-accent-700 bg-accent-50 px-3 py-1 rounded-full">
              پیشنهاد شگفت‌انگیز {{ storeName }}
            </span>
          </div>

          <!-- Product Title -->
          <h1 class="text-xl sm:text-2xl font-bold text-slate-900 leading-snug">
            {{ product.name }}
          </h1>

          <!-- Short Description -->
          <p v-if="product.shortDescription" class="text-sm text-slate-600 leading-relaxed font-normal">
            {{ product.shortDescription }}
          </p>

          <!-- Grocery Delivery Highlight -->
          <div class="flex items-center gap-2 p-3 bg-primary-50/70 border border-primary-200/60 rounded-2xl text-xs text-primary-900 font-medium">
            <svg class="w-5 h-5 text-primary-600 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M13 10V3L4 14h7v7l9-11h-7z" />
            </svg>
            <span>{{ settings.productDeliveryText || 'ارسال اکسپرس زیر ۲ ساعت با حفظ کامل زنجیره سرمایش و تازگی کالا' }}</span>
          </div>

          <!-- Variants Selection -->
          <div v-if="product.variants && product.variants.length > 1" class="space-y-3 pt-4 border-t border-slate-100">
            <label class="text-xs font-medium text-slate-700">انتخاب تنوع محصول:</label>
            <div class="flex flex-wrap gap-2">
              <button
                v-for="variant in product.variants"
                :key="variant.id"
                @click="selectedVariant = variant"
                :class="[
                  selectedVariant?.id === variant.id
                    ? 'border-primary-600 bg-primary-50 text-primary-700 font-bold'
                    : 'border-slate-200 text-slate-700 hover:border-slate-300',
                  !variant.isAvailable ? 'opacity-40 line-through' : ''
                ]"
                class="px-4 py-2 border rounded-xl text-xs transition"
              >
                {{ variant.name || variant.sku }}
              </button>
            </div>
          </div>
        </div>

        <!-- Pricing & Add to Cart -->
        <div class="p-5 bg-slate-50/80 rounded-2xl border border-slate-200/80 space-y-4 mt-6">
          <div class="flex items-baseline justify-between">
            <div class="space-y-1">
              <div v-if="comparePrice && comparePrice > currentPrice" class="text-xs text-slate-400 line-through">
                {{ formatPrice(comparePrice) }} {{ currencyUnit }}
              </div>
              <div class="text-xl sm:text-2xl font-bold text-slate-900 font-price">
                {{ formatPrice(currentPrice) }} <span class="text-xs font-normal text-slate-500">{{ currencyUnit }}</span>
              </div>
            </div>

            <!-- Stock status -->
            <div>
              <span v-if="product.isAvailable" class="text-xs font-bold text-emerald-700 bg-emerald-100 px-3 py-1 rounded-full">
                ✓ موجود در انبار مرکزی
              </span>
              <span v-else class="text-xs font-bold text-rose-700 bg-rose-100 px-3 py-1 rounded-full">
                ناموجود
              </span>
            </div>
          </div>

          <!-- Quantity & Action -->
          <div class="flex items-center gap-3 pt-2">
            <!-- Counter -->
            <div class="flex items-center border border-slate-200 rounded-xl bg-white overflow-hidden shadow-sm">
              <button
                @click="quantity > 1 ? quantity-- : null"
                class="px-3.5 py-2 text-slate-600 hover:bg-slate-100 transition font-bold"
                aria-label="کاهش تعداد"
              >
                -
              </button>
              <span class="px-3 py-2 text-xs font-bold text-slate-800">{{ quantity }}</span>
              <button
                @click="quantity++"
                class="px-3.5 py-2 text-slate-600 hover:bg-slate-100 transition font-bold"
                aria-label="افزایش تعداد"
              >
                +
              </button>
            </div>

            <!-- Add Button -->
            <button
              @click="handleAddToCart"
              :disabled="!product.isAvailable || isAddingToCart"
              class="flex-1 py-3 px-6 bg-primary-600 hover:bg-primary-500 disabled:bg-slate-300 text-white font-semibold text-sm rounded-xl shadow-lg shadow-primary-600/20 transition flex items-center justify-center gap-2"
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
        <h2 class="text-lg font-bold text-slate-800 mb-4 pb-2 border-b border-slate-100">
          نقد و بررسی تخصصی کالا
        </h2>
        <div class="text-sm text-slate-600 leading-relaxed space-y-3 prose max-w-none">
          <p>{{ product.fullDescription }}</p>
        </div>
      </div>

      <!-- Specifications Table -->
      <div v-if="product.specifications && product.specifications.length > 0">
        <h2 class="text-lg font-bold text-slate-800 mb-4 pb-2 border-b border-slate-100">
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

    <!-- 3. Reviews & Ratings Section -->
    <div class="bg-white rounded-3xl border border-slate-100 p-6 sm:p-10 shadow-sm space-y-8">
      <div class="flex items-center justify-between pb-4 border-b border-slate-100">
        <div>
          <h2 class="text-lg font-bold text-slate-800">دیدگاه‌ها و امتیاز کاربران</h2>
          <p class="text-xs text-slate-400 mt-1 font-normal">نظرات خریداران واقعی کالا را بخوانید و تجربه خرید خود را به اشتراک بگذارید.</p>
        </div>
        <div v-if="reviewsSummary" class="text-left">
          <div class="text-2xl font-black text-amber-500 flex items-center gap-1 justify-end">
            <span>★</span>
            <span>{{ reviewsSummary.averageRating }}</span>
            <span class="text-xs text-slate-400 font-normal">/ ۵</span>
          </div>
          <div class="text-xs text-slate-400 font-medium">از مجموع {{ reviewsSummary.totalReviews }} دیدگاه</div>
        </div>
      </div>

      <!-- Reviews Content Grid -->
      <div class="grid grid-cols-1 lg:grid-cols-12 gap-8">
        <!-- Review Submission Form (Cols 5) -->
        <div class="lg:col-span-5 bg-slate-50 p-6 rounded-2xl border border-slate-100 space-y-4">
          <h3 class="text-sm font-extrabold text-slate-800">ثبت نظر جدید درباره این محصول</h3>

          <div v-if="!authStore.isAuthenticated" class="text-center py-6 space-y-3">
            <p class="text-xs text-slate-500">برای ثبت امتیاز و نظر باید وارد حساب کاربری خود شوید.</p>
            <NuxtLink
              :to="`/login?redirect=/p/${product.slug}`"
              class="inline-block px-4 py-2 bg-blue-600 text-white rounded-xl text-xs font-bold hover:bg-blue-700 transition"
            >
              ورود به حساب کاربری
            </NuxtLink>
          </div>

          <form v-else @submit.prevent="handleSubmitReview" class="space-y-4">
            <!-- Star Rating Input -->
            <div class="space-y-1">
              <label class="text-xs font-bold text-slate-700">امتیاز شما:</label>
              <div class="flex items-center gap-2">
                <button
                  type="button"
                  v-for="s in [1, 2, 3, 4, 5]"
                  :key="s"
                  @click="reviewRating = s"
                  class="text-xl transition focus:outline-none"
                  :class="s <= reviewRating ? 'text-amber-400' : 'text-slate-300'"
                >
                  ★
                </button>
                <span class="text-xs text-slate-500 ms-2 font-bold">{{ reviewRating }} از ۵ ستاره</span>
              </div>
            </div>

            <!-- Title -->
            <div class="space-y-1">
              <label class="text-xs font-bold text-slate-700">عنوان دیدگاه (اختیاری):</label>
              <input
                v-model="reviewTitle"
                type="text"
                placeholder="خلاصه تجربه شما در یک عبارت کوتاه"
                class="w-full px-3 py-2 bg-white border border-slate-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-blue-500"
              />
            </div>

            <!-- Comment -->
            <div class="space-y-1">
              <label class="text-xs font-bold text-slate-700">متن دیدگاه شما *:</label>
              <textarea
                v-model="reviewComment"
                rows="4"
                required
                placeholder="نقاط قوت، نقاط ضعف و تجربه کاربری خود با این محصول را بنویسید..."
                class="w-full px-3 py-2 bg-white border border-slate-200 rounded-xl text-xs text-slate-800 focus:outline-none focus:border-blue-500"
              ></textarea>
            </div>

            <div v-if="reviewErrorMsg" class="p-3 bg-rose-50 border border-rose-200 text-rose-700 text-xs rounded-xl">
              {{ reviewErrorMsg }}
            </div>

            <div v-if="reviewSuccessMsg" class="p-3 bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs rounded-xl">
              {{ reviewSuccessMsg }}
            </div>

            <button
              type="submit"
              :disabled="isSubmittingReview"
              class="w-full py-2.5 px-4 bg-slate-900 hover:bg-slate-800 disabled:bg-slate-400 text-white text-xs font-bold rounded-xl transition"
            >
              {{ isSubmittingReview ? 'در حال ارسال...' : 'ارسال نظر جهت بررسی' }}
            </button>
          </form>
        </div>

        <!-- Reviews List (Cols 7) -->
        <div class="lg:col-span-7 space-y-4">
          <div v-if="isLoadingReviews" class="text-center py-10 text-xs text-slate-400">
            در حال بارگذاری دیدگاه‌ها...
          </div>

          <div
            v-else-if="!reviewsSummary?.reviews?.items || reviewsSummary.reviews.items.length === 0"
            class="text-center py-12 bg-slate-50 rounded-2xl border border-dashed border-slate-200"
          >
            <svg class="w-10 h-10 mx-auto text-slate-300 mb-2" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M8 12h.01M12 12h.01M16 12h.01M21 12c0 4.418-4.03 8-9 8a9.863 9.863 0 01-4.255-.949L3 20l1.395-3.72C3.512 15.042 3 13.574 3 12c0-4.418 4.03-8 9-8s9 3.582 9 8z" />
            </svg>
            <p class="text-xs text-slate-500 font-bold">هنوز هیچ دیدگاهی برای این کالا ثبت نشده است.</p>
            <p class="text-xs text-slate-400 mt-1">اولین نفری باشید که نظر خود را به اشتراک می‌گذارد!</p>
          </div>

          <div
            v-for="rev in reviewsSummary?.reviews?.items"
            :key="rev.id"
            class="p-4 rounded-2xl border border-slate-100 hover:border-slate-200 transition space-y-2 bg-white"
          >
            <div class="flex items-center justify-between">
              <div class="flex items-center gap-2">
                <span class="text-xs font-bold text-slate-800">{{ rev.customerName }}</span>
                <span
                  v-if="rev.isVerifiedPurchase"
                  class="text-[10px] bg-emerald-50 text-emerald-700 px-2 py-0.5 rounded-full font-bold flex items-center gap-1"
                >
                  ✓ خریدار این کالا
                </span>
              </div>
              <span class="text-[10px] text-slate-400">{{ formatDate(rev.createdAtUtc) }}</span>
            </div>

            <!-- Rating Stars -->
            <div class="flex items-center gap-1 text-amber-400 text-xs">
              <span v-for="star in 5" :key="star" :class="star <= rev.rating ? 'text-amber-400' : 'text-slate-200'">
                ★
              </span>
            </div>

            <!-- Title & Body -->
            <h4 v-if="rev.title" class="text-xs font-bold text-slate-800">{{ rev.title }}</h4>
            <p class="text-xs text-slate-600 leading-relaxed">{{ rev.comment }}</p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
