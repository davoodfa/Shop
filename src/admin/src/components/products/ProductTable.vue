<script setup lang="ts">
import { computed } from 'vue'
import { resolveAssetUrl } from '@/services/api'
import StatusBadge from '@/components/common/StatusBadge.vue'
import PriceDisplay from '@/components/common/PriceDisplay.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'
import EmptyState from '@/components/common/EmptyState.vue'

export interface ProductItem {
  id: string
  name: string
  slug: string
  sku?: string
  price: number
  compareAtPrice?: number | null
  basePrice?: number
  isAvailable: boolean
  status: string | number
  primaryCategoryName?: string
  brandName?: string
  mainImageUrl?: string
  createdAtUtc: string
}

const props = defineProps<{
  products: ProductItem[]
  loading: boolean
  totalItems: number
  page: number
  pageSize: number
}>()

const emit = defineEmits<{
  (e: 'update:page', val: number): void
  (e: 'update:pageSize', val: number): void
  (e: 'edit', item: ProductItem): void
  (e: 'delete', item: ProductItem): void
  (e: 'togglePublish', item: ProductItem): void
  (e: 'create'): void
}>()

const totalPages = computed(() => {
  return Math.ceil(props.totalItems / props.pageSize) || 1
})

const pageSizes = [10, 20, 50]

const formatPersianNumber = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="fm-table-wrapper">
    <!-- Desktop & Tablet Table -->
    <div class="table-responsive">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right" style="width: 70px;">تصویر</th>
            <th class="text-right">نام کالا و برند</th>
            <th class="text-right" style="width: 140px; min-width: 130px; white-space: nowrap;">کد یکتا SKU</th>
            <th class="text-right" style="width: 140px;">دسته‌بندی</th>
            <th class="text-right" style="width: 140px;">قیمت پایه</th>
            <th class="text-center" style="width: 110px;">موجودی</th>
            <th class="text-center" style="width: 120px;">وضعیت</th>
            <th class="text-center" style="width: 130px;">عملیات</th>
          </tr>
        </thead>

        <!-- Loading Skeleton -->
        <tbody v-if="loading">
          <tr>
            <td colspan="8" class="pa-0">
              <LoadingSkeleton :rows="pageSize > 10 ? 10 : pageSize" />
            </td>
          </tr>
        </tbody>

        <!-- Empty State -->
        <tbody v-else-if="products.length === 0">
          <tr>
            <td colspan="8" class="pa-0">
              <EmptyState
                title="هیچ محصولی یافت نشد"
                description="می‌توانید فیلترهای جستجو را پاک کنید یا محصول جدیدی تعریف نمایید."
                action-text="تعریف اولین محصول"
                @action="$emit('create')"
              />
            </td>
          </tr>
        </tbody>

        <!-- Products Rows -->
        <tbody v-else>
          <tr v-for="item in products" :key="item.id" class="product-row">
            <!-- Product Thumbnail -->
            <td>
              <div class="fm-thumbnail">
                <img
                  v-if="item.mainImageUrl"
                  :src="resolveAssetUrl(item.mainImageUrl)"
                  :alt="item.name"
                  loading="lazy"
                  @error="(e) => ((e.target as HTMLImageElement).src = '/images/placeholder-product.svg')"
                />
                <v-icon v-else icon="mdi-image-off-outline" size="22" color="slate-400"></v-icon>
              </div>
            </td>

            <!-- Product Name & Brand -->
            <td>
              <div class="d-flex flex-column">
                <span class="product-name text-truncate" :title="item.name">
                  {{ item.name }}
                </span>
                <div class="d-flex align-center gap-2 mt-1">
                  <span v-if="item.brandName" class="product-brand text-caption text-slate-500">
                    <v-icon icon="mdi-tag-outline" size="12" class="me-1"></v-icon>
                    {{ item.brandName }}
                  </span>
                  <span class="product-slug text-caption font-mono text-slate-400 dir-ltr" :title="item.slug">
                    /{{ item.slug }}
                  </span>
                </div>
              </div>
            </td>

            <!-- SKU Code -->
            <td>
              <span v-if="item.sku" class="sku-badge">
                {{ item.sku }}
              </span>
              <span v-else class="text-slate-400 text-caption">—</span>
            </td>

            <!-- Category -->
            <td>
              <v-chip size="small" variant="tonal" color="slate-700" class="category-chip">
                {{ item.primaryCategoryName || 'عمومی' }}
              </v-chip>
            </td>

            <!-- Price -->
            <td>
              <PriceDisplay :price="item.price" :compare-at-price="item.compareAtPrice" />
            </td>

            <!-- Stock Status -->
            <td class="text-center">
              <StatusBadge type="stock" :is-available="item.isAvailable" size="small" />
            </td>

            <!-- Publication Status -->
            <td class="text-center">
              <StatusBadge type="publication" :status="item.status" size="small" />
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <!-- Edit Action -->
                <v-btn
                  icon="mdi-pencil-outline"
                  size="small"
                  variant="text"
                  color="primary"
                  title="ویرایش کالا"
                  @click="$emit('edit', item)"
                ></v-btn>

                <!-- Toggle Publish Action -->
                <v-btn
                  :icon="item.status === 'Published' || item.status === 1 ? 'mdi-eye-off-outline' : 'mdi-eye-outline'"
                  size="small"
                  variant="text"
                  :color="item.status === 'Published' || item.status === 1 ? 'warning' : 'success'"
                  :title="item.status === 'Published' || item.status === 1 ? 'تغییر به پیش‌نویس' : 'انتشار محصول'"
                  @click="$emit('togglePublish', item)"
                ></v-btn>

                <!-- Delete Action -->
                <v-btn
                  icon="mdi-delete-outline"
                  size="small"
                  variant="text"
                  color="error"
                  title="حذف کالا"
                  @click="$emit('delete', item)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Table Footer / Pagination -->
    <div class="fm-table-footer d-flex flex-column flex-sm-row align-center justify-space-between pa-4 border-t gap-3">
      <!-- Total count and page size selector -->
      <div class="d-flex align-center gap-3 text-caption text-slate-600">
        <span>
          نمایش
          <strong>{{ formatPersianNumber(products.length) }}</strong>
          از
          <strong>{{ formatPersianNumber(totalItems) }}</strong>
          کالا
        </span>

        <div class="d-flex align-center gap-2">
          <span>تعداد در صفحه:</span>
          <select
            :value="pageSize"
            class="fm-page-size-select"
            @change="$emit('update:pageSize', Number(($event.target as HTMLSelectElement).value))"
          >
            <option v-for="size in pageSizes" :key="size" :value="size">
              {{ formatPersianNumber(size) }}
            </option>
          </select>
        </div>
      </div>

      <!-- Pagination Buttons -->
      <div v-if="totalPages > 1" class="d-flex align-center gap-1">
        <v-btn
          icon="mdi-chevron-right"
          size="small"
          variant="outlined"
          color="secondary"
          :disabled="page <= 1 || loading"
          title="صفحه قبل"
          @click="$emit('update:page', page - 1)"
        ></v-btn>

        <span class="px-3 text-caption font-weight-bold text-slate-700">
          صفحه {{ formatPersianNumber(page) }} از {{ formatPersianNumber(totalPages) }}
        </span>

        <v-btn
          icon="mdi-chevron-left"
          size="small"
          variant="outlined"
          color="secondary"
          :disabled="page >= totalPages || loading"
          title="صفحه بعد"
          @click="$emit('update:page', page + 1)"
        ></v-btn>
      </div>
    </div>
  </div>
</template>

<style scoped>
.table-responsive {
  width: 100%;
  overflow-x: auto;
}

.product-row {
  height: 64px;
}

.product-name {
  font-weight: var(--fm-weight-product-name);
  color: var(--fm-color-slate-900);
  font-size: 0.9375rem;
  max-width: 280px;
}

.product-brand {
  font-weight: 500;
}

.product-slug {
  max-width: 180px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.dir-ltr {
  direction: ltr !important;
  text-align: left !important;
}

.category-chip {
  font-weight: 500;
  font-size: 0.75rem;
}

.fm-table-footer {
  background-color: #fafbfc;
}

.border-t {
  border-top: 1px solid var(--fm-border-color);
}

.fm-page-size-select {
  padding: 3px 8px;
  border-radius: var(--fm-radius-sm);
  border: 1px solid var(--fm-border-color);
  background-color: white;
  font-size: 0.8125rem;
  color: var(--fm-color-slate-700);
  outline: none;
  cursor: pointer;
}

.fm-page-size-select:focus {
  border-color: var(--fm-color-primary);
}
</style>
