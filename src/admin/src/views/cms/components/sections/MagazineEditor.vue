<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'

const storeSettingsStore = useStoreSettingsStore()

interface MagazineConfig {
  mode?: 'latest' | 'category' | 'manual'
  limit?: number
  category?: string
  layout?: 'grid' | 'carousel'
  badgeText?: string
  ctaText?: string
  ctaUrl?: string
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const mode = ref<'latest' | 'category' | 'manual'>('latest')
const limit = ref(4)
const category = ref('')
const layout = ref<'grid' | 'carousel'>('grid')
const badgeText = ref('مجله سبک زندگی و سلامت')
const ctaText = ref(`ورود به مجله ${storeSettingsStore.storeName}`)
const ctaUrl = ref('/blog')

const categories = ref<string[]>([])
const isLoadingCategories = ref(false)

const parseConfig = () => {
  try {
    const parsed: MagazineConfig = JSON.parse(props.configJson || '{}')
    mode.value = parsed.mode || 'latest'
    limit.value = parsed.limit || 4
    category.value = parsed.category || ''
    layout.value = parsed.layout || 'grid'
    badgeText.value = parsed.badgeText || 'مجله سبک زندگی و سلامت'
    ctaText.value = parsed.ctaText || `ورود به مجله ${storeSettingsStore.storeName}`
    ctaUrl.value = parsed.ctaUrl || '/blog'
  } catch {
    // defaults
  }
}

const loadCategories = async () => {
  isLoadingCategories.value = true
  try {
    const res = await api.get<any[]>('/api/v1/storefront/cms/articles/categories', { lang: 'fa' })
    if (res) {
      categories.value = res.map(c => c.name)
    }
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
  const config: MagazineConfig = {
    mode: mode.value,
    limit: limit.value,
    category: category.value,
    layout: layout.value,
    badgeText: badgeText.value,
    ctaText: ctaText.value,
    ctaUrl: ctaUrl.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch([mode, limit, category, layout, badgeText, ctaText, ctaUrl], updateConfig)
</script>

<template>
  <div class="magazine-editor space-y-6" dir="rtl">
    <v-card class="rounded-2xl border p-4 bg-slate-50">
      <div class="text-subtitle-2 font-weight-bold text-slate-800 mb-3">تنظیمات مجله و مقالات در صفحه اصلی</div>
      <v-row>
        <!-- Selection Mode -->
        <v-col cols="12" md="6">
          <v-select
            v-model="mode"
            :items="[
              { title: 'جدیدترین مقالات منتشرشده (پیشنهادی)', value: 'latest' },
              { title: 'فیلتر بر اساس دسته‌بندی موضوعی خاص', value: 'category' }
            ]"
            label="نحوه گزینش مقالات"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <!-- Limit -->
        <v-col cols="12" md="6">
          <v-select
            v-model="limit"
            :items="[
              { title: '۴ مقاله (یک ردیف ۴تایی کامل دسکتاپ)', value: 4 },
              { title: '۸ مقاله (۲ ردیف ۴تایی)', value: 8 },
              { title: '۳ مقاله', value: 3 },
              { title: '۶ مقاله', value: 6 }
            ]"
            label="تعداد مقالات نمایشی"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <!-- Category Dropdown if mode is category -->
        <v-col v-if="mode === 'category'" cols="12" md="6">
          <v-select
            v-model="category"
            :items="categories"
            label="انتخاب دسته‌بندی موضوعی مقالات"
            density="compact"
            variant="outlined"
            placeholder="مثلاً: خواربار و غلات یا تغذیه سالم"
          ></v-select>
        </v-col>

        <!-- Badge Text -->
        <v-col cols="12" :md="mode === 'category' ? 6 : 6">
          <v-text-field
            v-model="badgeText"
            label="متن نشانک بالای تیتر سکشن"
            placeholder="مثلاً: مجله سبک زندگی و سلامت"
            density="compact"
            variant="outlined"
          ></v-text-field>
        </v-col>

        <!-- CTA Text -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="ctaText"
            label="متن دکمه ورود به مجله"
            :placeholder="`ورود به مجله ${storeSettingsStore.storeName}`"
            density="compact"
            variant="outlined"
          ></v-text-field>
        </v-col>

        <!-- CTA URL -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="ctaUrl"
            label="آدرس صفحه کلیک دکمه"
            placeholder="/blog"
            density="compact"
            variant="outlined"
            dir="ltr"
          ></v-text-field>
        </v-col>
      </v-row>
    </v-card>

    <div class="pa-4 bg-primary-50 rounded-2xl border border-primary-200 text-xs text-primary-900 leading-relaxed d-flex align-center gap-2">
      <v-icon color="primary">mdi-newspaper-variant-outline</v-icon>
      <span>
        مقالات این بخش از ماژول وبلاگ و مقالات خوانده شده و با کلیک کاربر، صفحه اختصاصی جزئیات هر مقاله (`/blog/{slug}`) با زمان مطالعه، نام نویسنده و دسته‌بندی باز خواهد شد.
      </span>
    </div>
  </div>
</template>
