<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api } from '@/services/api'

interface ProductCarouselConfig {
  source?: 'newest' | 'discounted' | 'bestselling' | 'category' | 'manual'
  limit?: number
  categorySlug?: string
  categoryId?: string
  productIds?: string[]
  badgeText?: string
  viewAllUrl?: string
  showRating?: boolean
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const source = ref<'newest' | 'discounted' | 'bestselling' | 'category' | 'manual'>('newest')
const limit = ref(8)
const categorySlug = ref('')
const badgeText = ref('')
const viewAllUrl = ref('/products')
const showRating = ref(true)

const categories = ref<any[]>([])
const isLoadingCategories = ref(false)

const parseConfig = () => {
  try {
    const parsed: ProductCarouselConfig = JSON.parse(props.configJson || '{}')
    source.value = parsed.source || 'newest'
    limit.value = parsed.limit || 8
    categorySlug.value = parsed.categorySlug || ''
    badgeText.value = parsed.badgeText || ''
    viewAllUrl.value = parsed.viewAllUrl || '/products'
    showRating.value = parsed.showRating ?? true
  } catch {
    // default
  }
}

const loadCategories = async () => {
  isLoadingCategories.value = true
  try {
    const res = await api.get<any[]>('/api/v1/storefront/catalog/categories')
    if (res) categories.value = res
  } catch {
    categories.value = []
  } finally {
    isLoadingCategories.value = false
  }
}

onMounted(() => {
  parseConfig()
  loadCategories()
})

const updateConfig = () => {
  const config: ProductCarouselConfig = {
    source: source.value,
    limit: limit.value,
    categorySlug: categorySlug.value,
    badgeText: badgeText.value,
    viewAllUrl: viewAllUrl.value,
    showRating: showRating.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch([source, limit, categorySlug, badgeText, viewAllUrl, showRating], updateConfig)
</script>

<template>
  <div class="product-carousel-editor space-y-6" dir="rtl">
    <v-card class="rounded-2xl border p-4 bg-slate-50">
      <div class="text-subtitle-2 font-weight-bold text-slate-800 mb-3">منبع هوشمند واکشی محصولات</div>
      <v-row>
        <!-- Mode -->
        <v-col cols="12" md="6">
          <v-select
            v-model="source"
            :items="[
              { title: 'جدیدترین محصولات روز (Newest Products)', value: 'newest' },
              { title: 'پیشنهادهای شگفت‌انگیز و تخفیف‌دار (Special Discounts)', value: 'discounted' },
              { title: 'پرفروش‌ترین‌های هفته (Best Sellers)', value: 'bestselling' },
              { title: 'فیلتر بر اساس دسته‌بندی خاص (Category Specific)', value: 'category' }
            ]"
            label="شیوه انتخاب محصولات *"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <!-- Count -->
        <v-col cols="12" md="6">
          <v-select
            v-model="limit"
            :items="[
              { title: '۴ محصول (یک ردیف ۴تایی)', value: 4 },
              { title: '۸ محصول (۲ ردیف ۴تایی یا اسلایدر)', value: 8 },
              { title: '۱۲ محصول', value: 12 },
              { title: '۱۶ محصول', value: 16 }
            ]"
            label="حداکثر تعداد محصولات قابل نمایش"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <!-- Category Dropdown if Category mode -->
        <v-col v-if="source === 'category'" cols="12" md="6">
          <v-select
            v-model="categorySlug"
            :items="categories"
            item-title="name"
            item-value="slug"
            label="انتخاب دسته‌بندی منبع *"
            density="compact"
            variant="outlined"
            placeholder="مثلاً: میوه تازه دستچین"
          ></v-select>
        </v-col>

        <!-- Badge Text -->
        <v-col cols="12" :md="source === 'category' ? 6 : 6">
          <v-text-field
            v-model="badgeText"
            label="متن نشانک یا برچسب بالای بخش"
            placeholder="مثلاً: تخفیف داغ یا دستچین باغات"
            density="compact"
            variant="outlined"
          ></v-text-field>
        </v-col>

        <!-- View All Link -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="viewAllUrl"
            label="آدرس مقصد «مشاهده همه»"
            density="compact"
            variant="outlined"
            dir="ltr"
            placeholder="/products یا /c/fresh-fruits"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="6">
          <v-switch
            v-model="showRating"
            color="primary"
            label="نمایش امتیاز و ستاره‌های محصول"
            density="compact"
            hide-details
          ></v-switch>
        </v-col>
      </v-row>
    </v-card>

    <div class="pa-4 bg-emerald-50 rounded-2xl border border-emerald-200 text-xs text-emerald-900 leading-relaxed d-flex align-center gap-2">
      <v-icon color="emerald-700">mdi-check-decagram</v-icon>
      <span>
        محصولات این کاروسل مستقیماً و به صورت خودکار از آخرین داده‌های زنده موجودی و قیمت‌گذاری کاتالوگ فروشگاه واکشی می‌شوند و نیازی به کدنویسی یا ثبت دستی تک‌تک کالاها نیست.
      </span>
    </div>
  </div>
</template>
