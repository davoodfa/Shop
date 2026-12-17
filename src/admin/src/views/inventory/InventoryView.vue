<script setup lang="ts">
import { ref, onMounted, computed, watch } from 'vue'
import { api, notify, resolveAssetUrl, type PagedList } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'

interface StockItem {
  id: string
  productVariantId: string
  productId?: string
  productName: string
  variantName?: string
  sku: string
  warehouseName: string
  warehouseId?: string
  mainImageUrl?: string | null
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
  reorderPoint?: number
  allowNegativeStock?: boolean
  stockStatus?: string
}

interface Warehouse {
  id: string
  name: string
  code: string
  isActive: boolean
}

const stockItems = ref<StockItem[]>([])
const warehouses = ref<Warehouse[]>([])
const isLoading = ref(false)
const search = ref('')
const selectedWarehouseId = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(50)
const totalItems = ref(0)
const totalPages = ref(1)

const showAdjustDialog = ref(false)
const selectedItem = ref<StockItem | null>(null)
const isAdjusting = ref(false)

const adjustForm = ref({
  quantityDelta: 10,
  reason: 'شارژ دستی انبار / ورود بار تازه',
  allowNegative: false
})

const breadcrumbs = [
  { title: 'داشبورد', to: '/dashboard' },
  { title: 'انبار و موجودی', disabled: true }
]

let searchTimeout: any = null

const loadData = async () => {
  isLoading.value = true
  try {
    const params: Record<string, any> = {
      pageNumber: page.value,
      pageSize: pageSize.value
    }
    if (search.value.trim()) {
      params.search = search.value.trim()
    }
    if (selectedWarehouseId.value) {
      params.warehouseId = selectedWarehouseId.value
    }

    const [stocks, whs] = await Promise.all([
      api.get<PagedList<StockItem>>('/api/v1/admin/inventory/stocks', params),
      api.get<Warehouse[]>('/api/v1/admin/inventory/warehouses')
    ])

    stockItems.value = stocks.items || []
    totalItems.value = stocks.totalCount ?? (stocks.items?.length || 0)
    totalPages.value = stocks.totalPages || 1
    warehouses.value = whs || []
  } catch (err: any) {
    stockItems.value = []
    warehouses.value = []
    notify(err.message || 'خطا در بارگذاری اطلاعات موجودی انبار', 'error')
  } finally {
    isLoading.value = false
  }
}

watch(search, () => {
  clearTimeout(searchTimeout)
  searchTimeout = setTimeout(() => {
    page.value = 1
    loadData()
  }, 350)
})

watch(selectedWarehouseId, () => {
  page.value = 1
  loadData()
})

onMounted(() => loadData())

const filteredStocks = computed(() => stockItems.value)

const openAdjust = (item: StockItem) => {
  if (!item.id || item.id === '00000000-0000-0000-0000-000000000000' || item.stockStatus === 'NoVariant') {
    notify('این کالا فاقد تنوع ثبت‌شده در سیستم است. لطفاً ابتدا در بخش کاتالوگ برای آن تنوع یا SKU تعریف کنید.', 'warning')
    return
  }
  selectedItem.value = item
  adjustForm.value = { quantityDelta: 5, reason: 'شارژ دستی انبار / ورود محموله جدید', allowNegative: false }
  showAdjustDialog.value = true
}

const previewNewOnHand = computed(() => {
  const current = selectedItem.value?.quantityOnHand || 0
  const delta = adjustForm.value.quantityDelta || 0
  return current + delta
})

const handleAdjust = async () => {
  if (!selectedItem.value) return
  isAdjusting.value = true
  try {
    const delta = adjustForm.value.quantityDelta
    const newQuantity = (selectedItem.value.quantityOnHand || 0) + delta
    await api.post(`/api/v1/admin/inventory/stocks/${selectedItem.value.id}/adjust`, {
      quantityDelta: delta,
      newQuantityOnHand: newQuantity,
      reason: adjustForm.value.reason,
      allowNegative: adjustForm.value.allowNegative
    })
    notify('موجودی انبار با موفقیت اصلاح گردید و سند گردش ثبت شد.', 'success')
    showAdjustDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در اصلاح موجودی کالا', 'error')
  } finally {
    isAdjusting.value = false
  }
}

const formatPersianNumber = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="inventory-page">
    <!-- Header -->
    <AdminPageHeader
      title="مدیریت انبار و گردش موجودی"
      description="پایش موجودی فیزیکی، رزرو شده در سبدهای خرید و قابل فروش کالاها"
      :breadcrumbs="breadcrumbs"
      :badge-text="totalItems"
    >
      <template #actions>
        <v-btn
          variant="outlined"
          color="secondary"
          prepend-icon="mdi-refresh"
          :loading="isLoading"
          class="font-weight-medium me-2"
          @click="loadData"
        >
          تازه‌سازی
        </v-btn>

        <v-chip color="primary" variant="tonal" class="font-weight-bold">
          <v-icon icon="mdi-warehouse" size="16" class="me-1"></v-icon>
          {{ formatPersianNumber(warehouses.length) }} انبار فعال
        </v-chip>
      </template>
    </AdminPageHeader>

    <!-- Filter & Search Toolbar -->
    <div class="fm-card pa-4 mb-4">
      <v-row align="center" dense>
        <v-col cols="12" sm="6" md="4">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            placeholder="جستجوی کد SKU یا نام کالا در انبار..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            rounded="lg"
          ></v-text-field>
        </v-col>

        <v-col cols="12" sm="6" md="4" v-if="warehouses.length > 1">
          <v-select
            v-model="selectedWarehouseId"
            :items="[{ title: 'همه انبارها', value: null }, ...warehouses.map(w => ({ title: w.name, value: w.id }))]"
            item-title="title"
            item-value="value"
            label="تفکیک بر اساس انبار"
            variant="outlined"
            density="compact"
            hide-details
            rounded="lg"
          ></v-select>
        </v-col>

        <v-col cols="12" sm="12" :md="warehouses.length > 1 ? 4 : 8" class="text-start text-sm-end text-caption text-slate-500">
          نمایش <strong>{{ formatPersianNumber(filteredStocks.length) }}</strong> از <strong>{{ formatPersianNumber(totalItems) }}</strong> رکورد موجودی
        </v-col>
      </v-row>
    </div>

    <!-- Data Table -->
    <div class="fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-center" style="width: 70px;">تصویر</th>
            <th class="text-right">نام کالا</th>
            <th class="text-right" style="width: 140px;">تنوع محصول</th>
            <th class="text-right" style="width: 140px;">کد یکتا SKU</th>
            <th class="text-right" style="width: 180px;">انبار مقصد</th>
            <th class="text-center" style="width: 120px;">موجودی فیزیکی</th>
            <th class="text-center" style="width: 110px;">رزرو شده</th>
            <th class="text-center" style="width: 120px;">قابل فروش</th>
            <th class="text-center" style="width: 130px;">وضعیت موجودی</th>
            <th class="text-center" style="width: 130px;">عملیات</th>
          </tr>
        </thead>

        <!-- Loading -->
        <tbody v-if="isLoading">
          <tr>
            <td colspan="10" class="pa-0">
              <LoadingSkeleton :rows="6" />
            </td>
          </tr>
        </tbody>

        <!-- Empty -->
        <tbody v-else-if="filteredStocks.length === 0">
          <tr>
            <td colspan="10" class="pa-0">
              <EmptyState
                title="رکوردی در انبار یافت نشد"
                description="می‌توانید فیلترهای جستجو را پاک کرده یا موجودی جدید ثبت نمایید."
              />
            </td>
          </tr>
        </tbody>

        <!-- Rows -->
        <tbody v-else>
          <tr v-for="item in filteredStocks" :key="item.id || item.sku + item.productName">
            <!-- Product Image -->
            <td class="text-center pa-2">
              <div class="inventory-thumbnail">
                <img
                  v-if="item.mainImageUrl"
                  :src="resolveAssetUrl(item.mainImageUrl)"
                  :alt="item.productName"
                  class="rounded-lg object-cover"
                  loading="lazy"
                  style="width: 44px; height: 44px; border-radius: 8px; object-fit: cover; display: inline-block;"
                />
                <div v-else class="inventory-thumbnail-placeholder d-flex align-center justify-center bg-slate-100 rounded-lg mx-auto" style="width: 44px; height: 44px; border-radius: 8px;">
                  <v-icon icon="mdi-package-variant-closed" size="20" color="slate-400"></v-icon>
                </div>
              </div>
            </td>

            <!-- Product Name -->
            <td>
              <span class="font-weight-bold text-slate-800">{{ item.productName }}</span>
            </td>

            <!-- Variant Name -->
            <td>
              <span class="text-caption font-weight-medium text-slate-700 bg-slate-100 px-2 py-1 rounded">
                {{ item.variantName || 'تک‌محصول (اصلی)' }}
              </span>
            </td>

            <!-- SKU -->
            <td>
              <span class="sku-badge">{{ item.sku }}</span>
            </td>

            <!-- Warehouse -->
            <td>
              <span class="text-caption text-slate-600 d-flex align-center gap-1">
                <v-icon icon="mdi-store-outline" size="14" color="primary"></v-icon>
                {{ item.warehouseName }}
              </span>
            </td>

            <!-- On Hand -->
            <td class="text-center font-weight-bold text-slate-800">
              {{ formatPersianNumber(item.quantityOnHand) }} عدد
            </td>

            <!-- Reserved -->
            <td class="text-center">
              <v-chip
                size="small"
                :color="item.quantityReserved > 0 ? 'warning' : 'slate-400'"
                variant="tonal"
                class="font-weight-bold"
              >
                {{ formatPersianNumber(item.quantityReserved) }} عدد
              </v-chip>
            </td>

            <!-- Available -->
            <td class="text-center">
              <span
                class="fm-badge"
                :class="item.quantityAvailable > 5 ? 'fm-badge-in-stock' : (item.quantityAvailable > 0 ? 'fm-badge-draft' : 'fm-badge-out-of-stock')"
              >
                <v-icon
                  :icon="item.quantityAvailable > 0 ? 'mdi-check-circle-outline' : 'mdi-alert-circle-outline'"
                  size="12"
                ></v-icon>
                {{ formatPersianNumber(item.quantityAvailable) }} عدد
              </span>
            </td>

            <!-- Stock Status Badge -->
            <td class="text-center">
              <v-chip
                v-if="item.stockStatus === 'NoVariant'"
                color="secondary"
                size="small"
                variant="tonal"
                class="font-weight-bold"
              >
                <v-icon icon="mdi-help-circle-outline" size="14" class="me-1"></v-icon>
                فاقد تنوع
              </v-chip>
              <v-chip
                v-else-if="item.quantityAvailable > 5"
                color="success"
                size="small"
                variant="tonal"
                class="font-weight-bold"
              >
                <v-icon icon="mdi-check-circle" size="14" class="me-1"></v-icon>
                موجود
              </v-chip>
              <v-chip
                v-else-if="item.quantityAvailable > 0"
                color="warning"
                size="small"
                variant="tonal"
                class="font-weight-bold"
              >
                <v-icon icon="mdi-alert-circle" size="14" class="me-1"></v-icon>
                موجودی کم
              </v-chip>
              <v-chip
                v-else
                color="error"
                size="small"
                variant="tonal"
                class="font-weight-bold"
              >
                <v-icon icon="mdi-close-circle" size="14" class="me-1"></v-icon>
                ناموجود
              </v-chip>
            </td>

            <!-- Action -->
            <td class="text-center">
              <v-btn
                v-if="item.stockStatus !== 'NoVariant'"
                prepend-icon="mdi-swap-vertical"
                size="small"
                variant="tonal"
                color="primary"
                class="font-weight-bold"
                @click="openAdjust(item)"
              >
                اصلاح موجودی
              </v-btn>
              <span v-else class="text-caption text-slate-400">
                نیازمند تنوع
              </span>
            </td>
          </tr>
        </tbody>
      </table>

      <!-- Pagination Footer -->
      <div v-if="totalPages > 1" class="pa-4 d-flex align-center justify-space-between flex-wrap gap-4 border-t bg-slate-50">
        <div class="text-caption text-slate-600">
          صفحه <strong>{{ formatPersianNumber(page) }}</strong> از <strong>{{ formatPersianNumber(totalPages) }}</strong>
          (کل موجودی‌ها: {{ formatPersianNumber(totalItems) }})
        </div>
        <div class="d-flex align-center gap-2">
          <v-btn
            size="small"
            variant="outlined"
            :disabled="page <= 1"
            prepend-icon="mdi-chevron-right"
            @click="page--; loadData()"
          >
            صفحه قبلی
          </v-btn>
          <v-btn
            size="small"
            variant="outlined"
            :disabled="page >= totalPages"
            append-icon="mdi-chevron-left"
            @click="page++; loadData()"
          >
            صفحه بعدی
          </v-btn>
        </div>
      </div>
    </div>

    <!-- Stock Adjustment Dialog -->
    <v-dialog v-model="showAdjustDialog" max-width="520">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-3 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <div class="d-flex align-center gap-2">
            <v-icon icon="mdi-swap-vertical" color="primary"></v-icon>
            <span>اصلاح موجودی: {{ selectedItem?.productName }}</span>
          </div>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showAdjustDialog = false"></v-btn>
        </v-card-title>

        <div class="text-caption text-slate-500 mb-3">
          کد SKU: <strong class="text-slate-700">{{ selectedItem?.sku }}</strong> |
          تنوع: <strong class="text-slate-700">{{ selectedItem?.variantName || 'اصلی' }}</strong> |
          انبار: <strong class="text-slate-700">{{ selectedItem?.warehouseName }}</strong>
        </div>

        <v-card-text class="pa-0">
          <div class="fm-card-subtle pa-3 mb-4 d-flex align-center justify-space-around text-center">
            <div>
              <div class="text-caption text-slate-500">موجودی فعلی:</div>
              <div class="font-weight-bold text-slate-800">{{ formatPersianNumber(selectedItem?.quantityOnHand || 0) }}</div>
            </div>
            <v-divider vertical></v-divider>
            <div>
              <div class="text-caption text-slate-500">رزرو در سبد:</div>
              <div class="font-weight-bold text-warning">{{ formatPersianNumber(selectedItem?.quantityReserved || 0) }}</div>
            </div>
            <v-divider vertical></v-divider>
            <div>
              <div class="text-caption text-slate-500">موجودی جدید نهایی:</div>
              <div
                class="font-weight-bold"
                :class="previewNewOnHand < 0 ? 'text-error' : 'text-success'"
              >
                {{ formatPersianNumber(previewNewOnHand) }}
              </div>
            </div>
          </div>

          <v-form @submit.prevent="handleAdjust">
            <v-text-field
              v-model.number="adjustForm.quantityDelta"
              label="میزان تغییر موجودی (مثبت = افزایش / منفی = کاهش) *"
              type="number"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              hint="برای ورود کالا عدد مثبت (مثلاً ۱۰) و برای ثبت کسری یا ضایعات عدد منفی (مثلاً -۵) وارد کنید"
              persistent-hint
              required
            ></v-text-field>

            <v-textarea
              v-model="adjustForm.reason"
              label="علت ثبت سند اصلاح موجودی *"
              placeholder="مثال: ورود محموله جدید، شمارش دوره‌ای انبار، ضایعات..."
              rows="2"
              variant="outlined"
              density="comfortable"
              class="mb-2"
              required
            ></v-textarea>
          </v-form>
        </v-card-text>

        <v-card-actions class="pa-0 mt-6 d-flex align-center justify-end gap-2">
          <v-btn variant="text" color="secondary" @click="showAdjustDialog = false">انصراف</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isAdjusting"
            class="font-weight-bold px-6"
            @click="handleAdjust"
          >
            ثبت سند انبار
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.inventory-page {
  animation: fadeIn 0.2s ease-in-out;
}

.inventory-thumbnail {
  display: inline-flex;
  align-items: center;
  justify-content: center;
}

@keyframes fadeIn {
  from {
    opacity: 0;
    transform: translateY(4px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
</style>