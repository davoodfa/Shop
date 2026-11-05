<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'

interface TopSellingProduct {
  productId: string
  productName: string
  sku: string
  unitsSold: number
  totalRevenue: number
}

interface LowStockItem {
  productVariantId: string
  sku: string
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
}

interface TopCustomer {
  customerId: string
  customerName: string
  email: string
  ordersCount: number
  totalSpent: number
}

interface SalesReport {
  grossRevenue: number
  netRevenue: number
  totalOrders: number
  averageOrderValue: number
  totalDiscounts: number
  totalTax: number
  totalShipping: number
  interval: string
  dataPoints: Array<{ date: string; grossRevenue: number; netRevenue: number; ordersCount: number }>
}

interface FinancialSummary {
  grossSales: number
  totalDiscounts: number
  totalRefunds: number
  netSales: number
  taxCollected: number
  shippingCharged: number
  netOperatingIncome: number
}

interface ProductPerformance {
  topSellingProducts: TopSellingProduct[]
  outOfStockCount: number
  totalActiveProducts: number
}

interface InventoryReport {
  estimatedValuation: number
  totalPhysicalStock: number
  totalReservedStock: number
  totalAvailableStock: number
  lowStockAlertCount: number
  outOfStockCount: number
  lowStockItems: LowStockItem[]
}

interface CustomerReport {
  totalRegisteredCustomers: number
  customersWithOrders: number
  repeatCustomerPercentage: number
  topSpenders: TopCustomer[]
}

const activeTab = ref('sales')
const selectedInterval = ref('day')
const isLoading = ref(false)

// Data state
const salesData = ref<SalesReport | null>(null)
const financialData = ref<FinancialSummary | null>(null)
const productData = ref<ProductPerformance | null>(null)
const inventoryData = ref<InventoryReport | null>(null)
const customerData = ref<CustomerReport | null>(null)

// Export modal
const isExportModalOpen = ref(false)
const exportReportType = ref('Sales')
const exportFormat = ref('Csv')
const isExporting = ref(false)

const loadData = async () => {
  isLoading.value = true
  try {
    if (activeTab.value === 'sales') {
      const [salesRes, finRes] = await Promise.all([
        api.get<SalesReport>(`/api/v1/admin/reports/sales?interval=${selectedInterval.value}`),
        api.get<FinancialSummary>('/api/v1/admin/reports/financial-summary')
      ])
      salesData.value = salesRes
      financialData.value = finRes
    } else if (activeTab.value === 'products') {
      productData.value = await api.get<ProductPerformance>('/api/v1/admin/reports/products?top=15')
    } else if (activeTab.value === 'inventory') {
      inventoryData.value = await api.get<InventoryReport>('/api/v1/admin/reports/inventory')
    } else if (activeTab.value === 'customers') {
      customerData.value = await api.get<CustomerReport>('/api/v1/admin/reports/customers')
    }
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری اطلاعات گزارش', 'error')
  } finally {
    isLoading.value = false
  }
}

watch([activeTab, selectedInterval], () => {
  loadData()
})

onMounted(() => loadData())

const handleExport = async () => {
  isExporting.value = true
  try {
    const res = await api.post<{ jobId: string; message: string }>('/api/v1/admin/reports/export', {
      reportType: exportReportType.value,
      format: exportFormat.value
    })
    notify(res.message || 'درخواست تولید گزارش در پس‌زمینه با موفقیت در صف قرار گرفت.', 'success')
    isExportModalOpen.value = false
  } catch (err: any) {
    notify(err.message || 'خطا در صف‌بندی خروجی گزارش', 'error')
  } finally {
    isExporting.value = false
  }
}

const formatPrice = (val?: number) => new Intl.NumberFormat('fa-IR').format(val || 0)
const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR')
  } catch {
    return iso
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">سامانه جامع آمار و گزارش‌های مدیریتی</h1>
        <p class="text-caption text-grey">تحلیل دقیق شاخص‌های مالی، عملکرد محصولات، وضعیت انبار و رفتار مشتریان</p>
      </div>

      <div class="d-flex align-center gap-2">
        <v-btn
          color="primary"
          variant="elevated"
          prepend-icon="mdi-file-export-outline"
          rounded="xl"
          @click="isExportModalOpen = true"
        >
          خروجی اکسل / CSV (Background Job)
        </v-btn>
      </div>
    </div>

    <!-- Navigation Tabs -->
    <v-tabs v-model="activeTab" color="primary" class="border-b">
      <v-tab value="sales" prepend-icon="mdi-chart-line">فروش و شاخص‌های مالی</v-tab>
      <v-tab value="products" prepend-icon="mdi-package-variant">عملکرد محصولات</v-tab>
      <v-tab value="inventory" prepend-icon="mdi-warehouse">موجودی و هشدار کسری انبار</v-tab>
      <v-tab value="customers" prepend-icon="mdi-account-star">مشتریان و خریداران برتر</v-tab>
    </v-tabs>

    <div v-if="isLoading" class="text-center py-12">
      <v-progress-circular indeterminate color="primary" size="48"></v-progress-circular>
      <div class="text-caption text-grey mt-2">در حال پردازش داده‌های گزارش...</div>
    </div>

    <!-- 1. TAB: Sales & Financial -->
    <div v-else-if="activeTab === 'sales'" class="space-y-6 mt-4">
      <!-- Interval selector -->
      <div class="d-flex justify-end mb-2">
        <v-btn-toggle v-model="selectedInterval" color="primary" mandatory density="compact" rounded="xl">
          <v-btn value="day">تفکیک روزانه</v-btn>
          <v-btn value="week">تفکیک هفتگی</v-btn>
          <v-btn value="month">تفکیک ماهانه</v-btn>
        </v-btn-toggle>
      </div>

      <v-row>
        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-blue-lighten-5">
            <div class="text-caption text-blue-darken-3 font-weight-bold">درآمد ناخالص (Gross Sales)</div>
            <div class="text-h6 font-weight-black text-blue-darken-4 mt-2">
              {{ formatPrice(salesData?.grossRevenue) }} تومان
            </div>
            <div class="text-caption text-blue-darken-2 mt-1">{{ salesData?.totalOrders || 0 }} سفارش ثبت‌شده</div>
          </v-card>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-emerald-lighten-5">
            <div class="text-caption text-emerald-darken-3 font-weight-bold">درآمد خالص عملیاتی (Net Sales)</div>
            <div class="text-h6 font-weight-black text-emerald-darken-4 mt-2">
              {{ formatPrice(salesData?.netRevenue) }} تومان
            </div>
            <div class="text-caption text-emerald-darken-2 mt-1">پس از کسر تخفیف و استرداد</div>
          </v-card>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-purple-lighten-5">
            <div class="text-caption text-purple-darken-3 font-weight-bold">میانگین مبلغ هر فاکتور (AOV)</div>
            <div class="text-h6 font-weight-black text-purple-darken-4 mt-2">
              {{ formatPrice(salesData?.averageOrderValue) }} تومان
            </div>
            <div class="text-caption text-purple-darken-2 mt-1">میانگین خرید هر مشتری</div>
          </v-card>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-amber-lighten-5">
            <div class="text-caption text-amber-darken-4 font-weight-bold">مجموع تخفیف‌های اعمال شده</div>
            <div class="text-h6 font-weight-black text-amber-darken-4 mt-2">
              {{ formatPrice(salesData?.totalDiscounts) }} تومان
            </div>
            <div class="text-caption text-amber-darken-3 mt-1">کوپن‌ها و پروموشن‌ها</div>
          </v-card>
        </v-col>
      </v-row>

      <!-- Financial Breakdown Card -->
      <v-card elevation="2" rounded="xl" class="pa-6">
        <h3 class="text-subtitle-1 font-weight-bold text-slate-800 mb-4">خلاصه صورت حساب مالی و مالیاتی</h3>
        <v-row>
          <v-col cols="12" sm="6" md="4">
            <div class="text-caption text-grey">مالیات بر ارزش افزوده وصول شده (9%)</div>
            <div class="text-subtitle-1 font-weight-bold text-slate-800">{{ formatPrice(financialData?.taxCollected) }} تومان</div>
          </v-col>
          <v-col cols="12" sm="6" md="4">
            <div class="text-caption text-grey">هزینه کل حمل و نقل وصول شده</div>
            <div class="text-subtitle-1 font-weight-bold text-slate-800">{{ formatPrice(financialData?.shippingCharged) }} تومان</div>
          </v-col>
          <v-col cols="12" sm="6" md="4">
            <div class="text-caption text-grey">سود عملیاتی خالص تخمینی</div>
            <div class="text-subtitle-1 font-weight-bold text-success">{{ formatPrice(financialData?.netOperatingIncome) }} تومان</div>
          </v-col>
        </v-row>
      </v-card>

      <!-- Time Interval Table -->
      <v-card elevation="2" rounded="xl" class="mt-4">
        <v-card-title class="font-weight-bold text-subtitle-1 pa-4 border-b">
          روند فروش در بازه‌های زمانی اخیر
        </v-card-title>
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">بازه تاریخی</th>
              <th class="text-right">تعداد سفارش</th>
              <th class="text-right">فروش ناخالص</th>
              <th class="text-right">فروش خالص</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="!salesData?.dataPoints || salesData.dataPoints.length === 0">
              <td colspan="4" class="text-center py-6 text-grey">داده‌ای برای این بازه ثبت نشده است.</td>
            </tr>
            <tr v-for="(dp, index) in salesData?.dataPoints" :key="index">
              <td class="font-weight-bold">{{ dp.date }}</td>
              <td>{{ dp.ordersCount }}</td>
              <td>{{ formatPrice(dp.grossRevenue) }} تومان</td>
              <td class="text-success font-weight-bold">{{ formatPrice(dp.netRevenue) }} تومان</td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- 2. TAB: Product Performance -->
    <div v-else-if="activeTab === 'products'" class="space-y-6 mt-4">
      <v-row>
        <v-col cols="12" sm="6">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-blue-lighten-5">
            <div class="text-caption text-blue-darken-3 font-weight-bold">تعداد کل محصولات فعال و منتشر شده</div>
            <div class="text-h5 font-weight-black text-blue-darken-4 mt-2">
              {{ productData?.totalActiveProducts || 0 }} کالا
            </div>
          </v-card>
        </v-col>
        <v-col cols="12" sm="6">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-rose-lighten-5">
            <div class="text-caption text-rose-darken-3 font-weight-bold">تعداد کالاهای ناموجود (Out of Stock)</div>
            <div class="text-h5 font-weight-black text-rose-darken-4 mt-2">
              {{ productData?.outOfStockCount || 0 }} واریانت
            </div>
          </v-card>
        </v-col>
      </v-row>

      <v-card elevation="2" rounded="xl">
        <v-card-title class="font-weight-bold text-subtitle-1 pa-4 border-b">
          پرفروش‌ترین کالاها (بر اساس تعداد و ارزش فروش)
        </v-card-title>
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">نام کالا</th>
              <th class="text-right">شناسه فنی (SKU)</th>
              <th class="text-right">تعداد فروخته شده</th>
              <th class="text-right">مجموع ارزش ریالی</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="!productData?.topSellingProducts || productData.topSellingProducts.length === 0">
              <td colspan="4" class="text-center py-6 text-grey">هنوز سفارشی برای محصولات نهایی نشده است.</td>
            </tr>
            <tr v-for="p in productData?.topSellingProducts" :key="p.sku">
              <td class="font-weight-bold">{{ p.productName }}</td>
              <td><v-chip size="x-small" label>{{ p.sku }}</v-chip></td>
              <td class="font-weight-bold text-primary">{{ p.unitsSold }} عدد</td>
              <td class="text-success font-weight-bold">{{ formatPrice(p.totalRevenue) }} تومان</td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- 3. TAB: Inventory Reports -->
    <div v-else-if="activeTab === 'inventory'" class="space-y-6 mt-4">
      <v-row>
        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-indigo-lighten-5">
            <div class="text-caption text-indigo-darken-3 font-weight-bold">ارزش تخمینی کل انبار</div>
            <div class="text-h6 font-weight-black text-indigo-darken-4 mt-2">
              {{ formatPrice(inventoryData?.estimatedValuation) }} تومان
            </div>
          </v-card>
        </v-col>
        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-teal-lighten-5">
            <div class="text-caption text-teal-darken-3 font-weight-bold">موجودی فیزیکی کل (On Hand)</div>
            <div class="text-h6 font-weight-black text-teal-darken-4 mt-2">
              {{ inventoryData?.totalPhysicalStock || 0 }} عدد
            </div>
          </v-card>
        </v-col>
        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-amber-lighten-5">
            <div class="text-caption text-amber-darken-4 font-weight-bold">موجودی رزرو شده در سبدها</div>
            <div class="text-h6 font-weight-black text-amber-darken-4 mt-2">
              {{ inventoryData?.totalReservedStock || 0 }} عدد
            </div>
          </v-card>
        </v-col>
        <v-col cols="12" sm="6" md="3">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-green-lighten-5">
            <div class="text-caption text-green-darken-3 font-weight-bold">موجودی قابل فروش (Available)</div>
            <div class="text-h6 font-weight-black text-green-darken-4 mt-2">
              {{ inventoryData?.totalAvailableStock || 0 }} عدد
            </div>
          </v-card>
        </v-col>
      </v-row>

      <v-card elevation="2" rounded="xl">
        <v-card-title class="font-weight-bold text-subtitle-1 pa-4 border-b d-flex justify-space-between align-center">
          <span>هشدارهای کسری موجودی (کمتر از ۵ عدد)</span>
          <v-chip color="error" size="small">{{ inventoryData?.lowStockAlertCount || 0 }} هشدار</v-chip>
        </v-card-title>
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">شناسه واریانت</th>
              <th class="text-right">کد انبار (SKU)</th>
              <th class="text-right">فیزیکی</th>
              <th class="text-right">رزرو شده</th>
              <th class="text-right">قابل فروش</th>
              <th class="text-right">وضعیت</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="!inventoryData?.lowStockItems || inventoryData.lowStockItems.length === 0">
              <td colspan="6" class="text-center py-6 text-grey">هیچ کالایی در وضعیت بحرانی یا رو به اتمام نیست.</td>
            </tr>
            <tr v-for="item in inventoryData?.lowStockItems" :key="item.sku">
              <td class="text-caption text-grey">{{ item.productVariantId.substring(0, 8) }}...</td>
              <td class="font-weight-bold">{{ item.sku }}</td>
              <td>{{ item.quantityOnHand }}</td>
              <td>{{ item.quantityReserved }}</td>
              <td class="font-weight-bold text-error">{{ item.quantityAvailable }}</td>
              <td>
                <v-chip size="x-small" color="error" variant="flat">نیازمند شارژ سریع</v-chip>
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- 4. TAB: Customer Insights -->
    <div v-else-if="activeTab === 'customers'" class="space-y-6 mt-4">
      <v-row>
        <v-col cols="12" sm="4">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-blue-lighten-5">
            <div class="text-caption text-blue-darken-3 font-weight-bold">کل مشتریان ثبت‌نام‌شده</div>
            <div class="text-h5 font-weight-black text-blue-darken-4 mt-2">
              {{ customerData?.totalRegisteredCustomers || 0 }} کاربر
            </div>
          </v-card>
        </v-col>
        <v-col cols="12" sm="4">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-teal-lighten-5">
            <div class="text-caption text-teal-darken-3 font-weight-bold">مشتریان دارای سفارش موفق</div>
            <div class="text-h5 font-weight-black text-teal-darken-4 mt-2">
              {{ customerData?.customersWithOrders || 0 }} مشتری
            </div>
          </v-card>
        </v-col>
        <v-col cols="12" sm="4">
          <v-card elevation="2" rounded="xl" class="pa-5 bg-purple-lighten-5">
            <div class="text-caption text-purple-darken-3 font-weight-bold">نرخ تکرار خرید (Repeat Purchase Rate)</div>
            <div class="text-h5 font-weight-black text-purple-darken-4 mt-2">
              {{ customerData?.repeatCustomerPercentage || 0 }}٪
            </div>
          </v-card>
        </v-col>
      </v-row>

      <v-card elevation="2" rounded="xl">
        <v-card-title class="font-weight-bold text-subtitle-1 pa-4 border-b">
          مشتریان برتر بر اساس ارزش مجموع خرید (Top Spenders)
        </v-card-title>
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">نام مشتری</th>
              <th class="text-right">ایمیل</th>
              <th class="text-right">تعداد سفارش‌ها</th>
              <th class="text-right">مجموع خرید</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="!customerData?.topSpenders || customerData.topSpenders.length === 0">
              <td colspan="4" class="text-center py-6 text-grey">اطلاعاتی برای نمایش وجود ندارد.</td>
            </tr>
            <tr v-for="c in customerData?.topSpenders" :key="c.customerId">
              <td class="font-weight-bold">{{ c.customerName }}</td>
              <td class="text-caption">{{ c.email }}</td>
              <td><v-chip size="x-small" color="primary">{{ c.ordersCount }} خرید</v-chip></td>
              <td class="font-weight-bold text-success">{{ formatPrice(c.totalSpent) }} تومان</td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Export Modal -->
    <v-dialog v-model="isExportModalOpen" max-width="480">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">درخواست خروجی گزارش (Background Job)</v-card-title>
        <v-card-text class="space-y-4">
          <p class="text-caption text-grey">
            فرایند ساخت فایل به عنوان یک تسک ناهمگام در صف پس‌زمینه قرار گرفته و پس از تولید آماده دانلود خواهد بود.
          </p>

          <v-select
            v-model="exportReportType"
            :items="[
              { title: 'گزارش فروش و شاخص‌های مالی', value: 'Sales' },
              { title: 'گزارش انبار و موجودی کالا', value: 'Inventory' },
              { title: 'گزارش تفصیلی سفارش‌ها', value: 'Orders' },
              { title: 'گزارش اطلاعات و خرید مشتریان', value: 'Customers' }
            ]"
            item-title="title"
            item-value="value"
            label="نوع گزارش *"
            variant="outlined"
            density="compact"
          ></v-select>

          <v-select
            v-model="exportFormat"
            :items="[
              { title: 'فرمت CSV (استاندارد)', value: 'Csv' },
              { title: 'فرمت اکسل (Excel XLSX)', value: 'Excel' }
            ]"
            item-title="title"
            item-value="value"
            label="فرمت فایل *"
            variant="outlined"
            density="compact"
          ></v-select>
        </v-card-text>
        <v-card-actions class="justify-end">
          <v-btn variant="text" @click="isExportModalOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isExporting" @click="handleExport">ارسال به صف پس‌زمینه</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
