<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, resolveAssetUrl } from '@/services/api'

interface CategoryItem {
  id: string
  name: string
  slug: string
  imageUrl?: string
  iconUrl?: string
}

interface FeaturedCategoriesConfig {
  columns?: number
  selectedCategoryIds?: string[]
  displayMode?: 'all' | 'custom'
  aspectRatio?: 'square' | 'rounded' | 'circle'
  showViewAll?: boolean
  viewAllUrl?: string
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const allCategories = ref<CategoryItem[]>([])
const isLoadingCategories = ref(false)

const columns = ref(7)
const displayMode = ref<'all' | 'custom'>('custom')
const selectedCategoryIds = ref<string[]>([])
const aspectRatio = ref<'square' | 'rounded' | 'circle'>('square')
const showViewAll = ref(true)
const viewAllUrl = ref('/products')

const parseConfig = () => {
  try {
    const parsed: FeaturedCategoriesConfig = JSON.parse(props.configJson || '{}')
    columns.value = parsed.columns || 7
    displayMode.value = parsed.displayMode || 'custom'
    selectedCategoryIds.value = parsed.selectedCategoryIds || []
    aspectRatio.value = parsed.aspectRatio || 'square'
    showViewAll.value = parsed.showViewAll ?? true
    viewAllUrl.value = parsed.viewAllUrl || '/products'
  } catch {
    // defaults
  }
}

const loadCatalogCategories = async () => {
  isLoadingCategories.value = true
  try {
    const res = await api.get<any[]>('/api/v1/storefront/catalog/categories')
    if (res) {
      allCategories.value = res.map(c => ({
        id: c.id,
        name: c.name,
        slug: c.slug,
        imageUrl: c.imageUrl,
        iconUrl: c.iconUrl
      }))

      // If no category was selected initially, prefill with first 7
      if (selectedCategoryIds.value.length === 0 && allCategories.value.length > 0) {
        selectedCategoryIds.value = allCategories.value.slice(0, 7).map(c => c.id)
        updateConfig()
      }
    }
  } catch {
    allCategories.value = []
  } finally {
    isLoadingCategories.value = false
  }
}

onMounted(() => {
  parseConfig()
  loadCatalogCategories()
})

const updateConfig = () => {
  const config: FeaturedCategoriesConfig = {
    columns: columns.value,
    displayMode: displayMode.value,
    selectedCategoryIds: selectedCategoryIds.value,
    aspectRatio: aspectRatio.value,
    showViewAll: showViewAll.value,
    viewAllUrl: viewAllUrl.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch([columns, displayMode, selectedCategoryIds, aspectRatio, showViewAll, viewAllUrl], updateConfig)

const toggleCategory = (id: string) => {
  const idx = selectedCategoryIds.value.indexOf(id)
  if (idx > -1) {
    selectedCategoryIds.value.splice(idx, 1)
  } else {
    selectedCategoryIds.value.push(id)
  }
  updateConfig()
}
</script>

<template>
  <div class="featured-categories-editor space-y-6" dir="rtl">
    <!-- Grid & Display Layout -->
    <v-card class="rounded-2xl border p-4 bg-slate-50">
      <div class="text-subtitle-2 font-weight-bold text-slate-800 mb-3">تنظیمات چیدمان و تعداد ستون‌ها</div>
      <v-row>
        <v-col cols="12" md="4">
          <v-select
            v-model="columns"
            :items="[
              { title: '۷ ستونه (استاندارد دسکتاپ)', value: 7 },
              { title: '۶ ستونه', value: 6 },
              { title: '۴ ستونه', value: 4 },
              { title: '۳ ستونه', value: 3 }
            ]"
            label="تعداد ستون‌های نمایش در دسکتاپ"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <v-col cols="12" md="4">
          <v-select
            v-model="displayMode"
            :items="[
              { title: 'دسته‌بندی‌های انتخابی دستی (پیشنهادی)', value: 'custom' },
              { title: 'تمام دسته‌بندی‌های والد فعال کاتالوگ', value: 'all' }
            ]"
            label="حالت انتخاب دسته‌ها"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <v-col cols="12" md="4">
          <v-select
            v-model="aspectRatio"
            :items="[
              { title: 'کارت مربعی ۱:۱ (پیشنهادی)', value: 'square' },
              { title: 'کارت گوشه‌گرد نرم', value: 'rounded' },
              { title: 'کارت گرد (آیکون دایره‌ای)', value: 'circle' }
            ]"
            label="قالب بصری کارت دسته"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <v-col cols="12" md="6">
          <v-switch
            v-model="showViewAll"
            color="primary"
            label="نمایش لینک «مشاهده همه دسته‌ها»"
            density="compact"
            hide-details
          ></v-switch>
        </v-col>

        <v-col cols="12" md="6">
          <v-text-field
            v-model="viewAllUrl"
            label="آدرس مقصد «مشاهده همه»"
            density="compact"
            variant="outlined"
            dir="ltr"
            :disabled="!showViewAll"
          ></v-text-field>
        </v-col>
      </v-row>
    </v-card>

    <!-- Category Selector from Catalog Records -->
    <div>
      <div class="d-flex align-center justify-between mb-3">
        <div>
          <h3 class="text-subtitle-1 font-weight-bold text-slate-900">
            انتخاب دسته‌بندی‌های شاخص از کاتالوگ ({{ selectedCategoryIds.length }} دسته انتخاب شده)
          </h3>
          <p class="text-caption text-slate-500">
            دسته‌های مورد نظر را کلیک کنید تا در صفحه اول فروشگاه نمایش داده شوند. داده‌ها مستقیماً از دسته‌های واقعی کاتالوگ خوانده می‌شوند.
          </p>
        </div>
        <v-progress-circular v-if="isLoadingCategories" indeterminate size="20" color="primary"></v-progress-circular>
      </div>

      <div class="grid-cat-selector">
        <div
          v-for="cat in allCategories"
          :key="cat.id"
          class="cat-card-option"
          :class="{ 'cat-card-option--selected': selectedCategoryIds.includes(cat.id) }"
          @click="toggleCategory(cat.id)"
        >
          <div class="cat-thumb">
            <img
              v-if="cat.imageUrl || cat.iconUrl"
              :src="resolveAssetUrl(cat.imageUrl || cat.iconUrl)"
              :alt="cat.name"
              class="w-full h-full object-cover"
            />
            <v-icon v-else size="24" color="slate-400">mdi-shape</v-icon>

            <div v-if="selectedCategoryIds.includes(cat.id)" class="check-badge">
              <v-icon color="white" size="14">mdi-check</v-icon>
            </div>
          </div>
          <div class="cat-name text-truncate">{{ cat.name }}</div>
          <div class="text-[10px] text-slate-400 font-mono" dir="ltr">/c/{{ cat.slug }}</div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.grid-cat-selector {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
  gap: 12px;
}

.cat-card-option {
  border: 2px solid var(--fm-color-slate-200);
  border-radius: 16px;
  padding: 10px;
  background: white;
  cursor: pointer;
  text-align: center;
  transition: all 0.2s ease;
  display: flex;
  flex-direction: column;
  align-items: center;
}

.cat-card-option:hover {
  border-color: var(--fm-color-primary-light);
  transform: translateY(-2px);
}

.cat-card-option--selected {
  border-color: var(--fm-color-primary) !important;
  background: var(--fm-color-primary-50) !important;
}

.cat-thumb {
  width: 56px;
  height: 56px;
  border-radius: 12px;
  overflow: hidden;
  background: var(--fm-color-slate-100);
  display: flex;
  align-items: center;
  justify-content: center;
  position: relative;
  margin-bottom: 6px;
}

.check-badge {
  position: absolute;
  top: 2px;
  right: 2px;
  width: 18px;
  height: 18px;
  border-radius: 50%;
  background: var(--fm-color-primary);
  display: flex;
  align-items: center;
  justify-content: center;
}

.cat-name {
  font-size: 11px;
  font-weight: 700;
  color: var(--fm-color-slate-800);
}
</style>
