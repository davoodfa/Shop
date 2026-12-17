<script setup lang="ts">
import { ref, computed } from 'vue'

interface CategoryLookup {
  id: string
  name: string
}

interface BrandLookup {
  id: string
  name: string
}

const props = defineProps<{
  search: string
  categoryId: string | null
  brandId: string | null
  status: number | null
  inStock: boolean | null
  sortBy: string
  categories: CategoryLookup[]
  brands: BrandLookup[]
  loading?: boolean
}>()

const emit = defineEmits<{
  (e: 'update:search', val: string): void
  (e: 'update:categoryId', val: string | null): void
  (e: 'update:brandId', val: string | null): void
  (e: 'update:status', val: number | null): void
  (e: 'update:inStock', val: boolean | null): void
  (e: 'update:sortBy', val: string): void
  (e: 'apply'): void
  (e: 'reset'): void
}>()

const isExpanded = ref(false)

const statusOptions = [
  { title: 'همه وضعیت‌های انتشار', value: null },
  { title: 'منتشر شده', value: 1 },
  { title: 'پیش‌نویس', value: 0 },
  { title: 'بایگانی شده', value: 2 }
]

const stockOptions = [
  { title: 'همه موجودی‌ها', value: null },
  { title: 'موجود در انبار', value: true },
  { title: 'ناموجود', value: false }
]

const sortOptions = [
  { title: 'جدیدترین‌ها', value: 'newest' },
  { title: 'قدیمی‌ترین‌ها', value: 'oldest' },
  { title: 'ارزان‌ترین', value: 'price_asc' },
  { title: 'گران‌ترین', value: 'price_desc' },
  { title: 'نام کالا (الفبا)', value: 'name' }
]

const categoryOptions = computed(() => [
  { title: 'همه دسته‌بندی‌ها', value: null },
  ...props.categories.map((c) => ({ title: c.name, value: c.id }))
])

const brandOptions = computed(() => [
  { title: 'همه برندها', value: null },
  ...props.brands.map((b) => ({ title: b.name, value: b.id }))
])

const activeFiltersCount = computed(() => {
  let count = 0
  if (props.categoryId) count++
  if (props.brandId) count++
  if (props.status !== null) count++
  if (props.inStock !== null) count++
  if (props.sortBy && props.sortBy !== 'newest') count++
  return count
})

const handleSearchInput = (val: string) => {
  emit('update:search', val || '')
}

const handleClearSearch = () => {
  emit('update:search', '')
  emit('apply')
}
</script>

<template>
  <div class="fm-toolbar fm-card pa-4 mb-4">
    <!-- Primary Search & Action Row -->
    <v-row align="center" dense>
      <!-- Search Field -->
      <v-col cols="12" sm="6" lg="5">
        <v-text-field
          :model-value="search"
          prepend-inner-icon="mdi-magnify"
          placeholder="جستجوی نام کالا یا کد SKU..."
          variant="outlined"
          density="comfortable"
          hide-details
          clearable
          rounded="lg"
          class="fm-search-input"
          @update:model-value="handleSearchInput"
          @keyup.enter="$emit('apply')"
          @click:clear="handleClearSearch"
        >
          <template #append-inner v-if="loading">
            <v-progress-circular indeterminate size="18" width="2" color="primary"></v-progress-circular>
          </template>
        </v-text-field>
      </v-col>

      <!-- Category Filter (Visible on Tablet/Desktop) -->
      <v-col cols="12" sm="6" lg="3" class="d-none d-sm-block">
        <v-select
          :model-value="categoryId"
          :items="categoryOptions"
          item-title="title"
          item-value="value"
          label="دسته‌بندی"
          variant="outlined"
          density="comfortable"
          hide-details
          rounded="lg"
          @update:model-value="$emit('update:categoryId', $event); $emit('apply')"
        ></v-select>
      </v-col>

      <!-- Sort Selection (Desktop) -->
      <v-col cols="12" lg="2" class="d-none d-lg-block">
        <v-select
          :model-value="sortBy"
          :items="sortOptions"
          item-title="title"
          item-value="value"
          label="مرتب‌سازی"
          variant="outlined"
          density="comfortable"
          hide-details
          rounded="lg"
          @update:model-value="$emit('update:sortBy', $event); $emit('apply')"
        ></v-select>
      </v-col>

      <!-- Filter Toggle & Search Action -->
      <v-col cols="12" sm="12" lg="2" class="d-flex align-center justify-end gap-2">
        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-magnify"
          class="font-weight-bold flex-grow-1 flex-lg-grow-0"
          :loading="loading"
          @click="$emit('apply')"
        >
          جستجو
        </v-btn>

        <v-btn
          variant="outlined"
          color="secondary"
          class="font-weight-medium position-relative"
          :prepend-icon="isExpanded ? 'mdi-filter-minus-outline' : 'mdi-filter-outline'"
          @click="isExpanded = !isExpanded"
        >
          فیلترها
          <span v-if="activeFiltersCount > 0" class="active-badge ms-1">
            {{ activeFiltersCount }}
          </span>
        </v-btn>
      </v-col>
    </v-row>

    <!-- Expandable Advanced Filters -->
    <v-expand-transition>
      <div v-show="isExpanded" class="advanced-filters mt-4 pt-4 border-t">
        <v-row dense align="center">
          <!-- Category Filter for Mobile (shown only if hidden above) -->
          <v-col cols="12" sm="6" md="3" class="d-sm-none">
            <v-select
              :model-value="categoryId"
              :items="categoryOptions"
              item-title="title"
              item-value="value"
              label="دسته‌بندی"
              variant="outlined"
              density="compact"
              hide-details
              rounded="lg"
              @update:model-value="$emit('update:categoryId', $event)"
            ></v-select>
          </v-col>

          <!-- Brand Filter -->
          <v-col cols="12" sm="6" md="3">
            <v-select
              :model-value="brandId"
              :items="brandOptions"
              item-title="title"
              item-value="value"
              label="برند کالا"
              variant="outlined"
              density="compact"
              hide-details
              rounded="lg"
              @update:model-value="$emit('update:brandId', $event)"
            ></v-select>
          </v-col>

          <!-- Publication Status -->
          <v-col cols="12" sm="6" md="3">
            <v-select
              :model-value="status"
              :items="statusOptions"
              item-title="title"
              item-value="value"
              label="وضعیت انتشار"
              variant="outlined"
              density="compact"
              hide-details
              rounded="lg"
              @update:model-value="$emit('update:status', $event)"
            ></v-select>
          </v-col>

          <!-- Inventory Status -->
          <v-col cols="12" sm="6" md="3">
            <v-select
              :model-value="inStock"
              :items="stockOptions"
              item-title="title"
              item-value="value"
              label="وضعیت موجودی"
              variant="outlined"
              density="compact"
              hide-details
              rounded="lg"
              @update:model-value="$emit('update:inStock', $event)"
            ></v-select>
          </v-col>

          <!-- Sort on Mobile & Tablet -->
          <v-col cols="12" sm="6" md="3" class="d-lg-none">
            <v-select
              :model-value="sortBy"
              :items="sortOptions"
              item-title="title"
              item-value="value"
              label="مرتب‌سازی"
              variant="outlined"
              density="compact"
              hide-details
              rounded="lg"
              @update:model-value="$emit('update:sortBy', $event)"
            ></v-select>
          </v-col>

          <!-- Actions -->
          <v-col cols="12" class="d-flex align-center justify-space-between mt-3">
            <div class="text-caption text-slate-500">
              <span v-if="activeFiltersCount > 0">
                {{ activeFiltersCount }} فیلتر فعال است.
              </span>
              <span v-else>فیلتری اعمال نشده است.</span>
            </div>

            <div class="d-flex align-center gap-2">
              <v-btn
                v-if="activeFiltersCount > 0 || search"
                variant="text"
                color="secondary"
                size="small"
                prepend-icon="mdi-close"
                @click="$emit('reset')"
              >
                پاک کردن همه فیلترها
              </v-btn>

              <v-btn
                color="primary"
                variant="tonal"
                size="small"
                class="font-weight-bold"
                prepend-icon="mdi-check"
                @click="$emit('apply')"
              >
                اعمال فیلترها
              </v-btn>
            </div>
          </v-col>
        </v-row>
      </div>
    </v-expand-transition>
  </div>
</template>

<style scoped>
.fm-toolbar {
  border-radius: var(--fm-radius-xl);
}

.border-t {
  border-top: 1px dashed var(--fm-border-color);
}

.active-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 18px;
  height: 18px;
  background-color: var(--fm-color-primary);
  color: white;
  border-radius: 50%;
  font-size: 0.7rem;
  font-weight: 700;
}
</style>
