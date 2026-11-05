<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface StockItem {
  id: string
  productVariantId: string
  productName: string
  sku: string
  warehouseName: string
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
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
const showAdjustDialog = ref(false)
const selectedItem = ref<StockItem | null>(null)

const adjustForm = ref({
  quantityDelta: 10,
  reason: 'رسید ورود کالا از تأمین‌کننده',
  allowNegative: false
})

const loadData = async () => {
  isLoading.value = true
  try {
    const [stocks, whs] = await Promise.all([
      api.get<PagedList<StockItem>>('/api/v1/admin/inventory/stocks', { pageSize: 50 }),
      api.get<Warehouse[]>('/api/v1/admin/inventory/warehouses')
    ])
    stockItems.value = stocks.items || []
    warehouses.value = whs || []
  } catch {
    stockItems.value = []
    warehouses.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const openAdjust = (item: StockItem) => {
  selectedItem.value = item
  adjustForm.value = { quantityDelta: 5, reason: 'شارژ دستی انبار', allowNegative: false }
  showAdjustDialog.value = true
}

const handleAdjust = async () => {
  if (!selectedItem.value) return
  try {
    await api.post(`/api/v1/admin/inventory/stocks/${selectedItem.value.id}/adjust`, {
      quantityDelta: adjustForm.value.quantityDelta,
      reason: adjustForm.value.reason,
      allowNegative: adjustForm.value.allowNegative
    })
    notify('موجودی انبار با موفقیت اصلاح گردید و سند گردش ثبت شد.', 'success')
    showAdjustDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در اصلاح موجودی', 'error')
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت انبار و گردش موجودی</h1>
        <p class="text-caption text-grey">پایش موجودی فیزیکی، رزرو شده و قابل فروش کالاها</p>
      </div>

      <v-chip color="primary" class="font-weight-bold">
        {{ warehouses.length }} انبار فعال
      </v-chip>
    </div>

    <!-- Stock Table -->
    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">کد SKU</th>
            <th class="text-right">نام کالا</th>
            <th class="text-right">انبار</th>
            <th class="text-right">موجودی فیزیکی</th>
            <th class="text-right">رزرو شده</th>
            <th class="text-right">قابل فروش</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="7" class="text-center py-6">در حال بارگذاری...</td>
          </tr>
          <tr v-else-if="stockItems.length === 0">
            <td colspan="7" class="text-center py-6 text-grey">رکوردی در انبار یافت نشد.</td>
          </tr>
          <tr v-for="item in stockItems" :key="item.id">
            <td class="font-mono text-caption font-weight-bold">{{ item.sku }}</td>
            <td class="font-weight-bold">{{ item.productName }}</td>
            <td class="text-caption">{{ item.warehouseName }}</td>
            <td>{{ item.quantityOnHand }}</td>
            <td class="text-amber-darken-2 font-weight-bold">{{ item.quantityReserved }}</td>
            <td>
              <v-chip
                size="x-small"
                :color="item.quantityAvailable > 5 ? 'success' : (item.quantityAvailable > 0 ? 'warning' : 'error')"
                class="font-weight-bold"
              >
                {{ item.quantityAvailable }} عدد
              </v-chip>
            </td>
            <td class="text-center">
              <v-btn
                prepend-icon="mdi-swap-vertical"
                size="small"
                variant="tonal"
                color="primary"
                @click="openAdjust(item)"
              >
                اصلاح موجودی
              </v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Stock Adjustment Dialog -->
    <v-dialog v-model="showAdjustDialog" max-width="480">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">
          اصلاح موجودی: {{ selectedItem?.sku }}
        </v-card-title>
        <v-card-text>
          <div class="mb-4 text-caption text-grey">
            موجودی فعلی: <strong>{{ selectedItem?.quantityOnHand }}</strong> عدد | قابل فروش: <strong>{{ selectedItem?.quantityAvailable }}</strong> عدد
          </div>

          <v-text-field
            v-model.number="adjustForm.quantityDelta"
            label="میزان تغییر موجودی (مثبت برای افزایش، منفی برای کاهش) *"
            type="number"
            variant="outlined"
            density="compact"
            class="mb-3"
            required
          ></v-text-field>

          <v-textarea
            v-model="adjustForm.reason"
            label="علت تغییر موجودی (ثبت در سند حسابداری انبار) *"
            rows="2"
            variant="outlined"
            density="compact"
            required
          ></v-textarea>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showAdjustDialog = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleAdjust">ثبت اصلاحیه</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
