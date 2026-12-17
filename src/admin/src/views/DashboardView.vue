<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'

const storeSettingsStore = useStoreSettingsStore()
import PriceDisplay from '@/components/common/PriceDisplay.vue'
import EmptyState from '@/components/common/EmptyState.vue'

interface RecentOrder {
  id: string
  orderNumber: string
  customerName: string
  totalAmount: number
  currency: string
  status: string
  paymentStatus: string
  createdAtUtc: string
}

interface DashboardStats {
  totalSales: number
  ordersCount: number
  pendingOrdersCount: number
  customersCount: number
  productsCount: number
  lowStockCount: number
  recentOrders: RecentOrder[]
}

const stats = ref<DashboardStats | null>(null)
const isLoading = ref(true)
const setupStatusInfo = ref<{ setupStatus: number; setupStatusDescription: string; missingRequirements: string[] } | null>(null)

const formatPersianNumber = (val: number) => new Intl.NumberFormat('fa-IR').format(val)

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR', {
      month: 'short',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    })
  } catch {
    return iso
  }
}

const getStatusBadge = (st: string) => {
  switch (st) {
    case 'Paid':
    case 'PaymentConfirmed': return { label: 'پرداخت شده', class: 'fm-badge-published' }
    case 'Delivered': return { label: 'تحویل شده', class: 'fm-badge-published' }
    case 'Processing': return { label: 'در حال پردازش', class: 'fm-badge-in-stock' }
    case 'Shipped': return { label: 'ارسال شده', class: 'fm-badge-in-stock' }
    case 'Cancelled': return { label: 'لغو شده', class: 'fm-badge-archived' }
    case 'Refunded': return { label: 'مسترد شده', class: 'fm-badge-archived' }
    default: return { label: 'در انتظار پرداخت', class: 'fm-badge-draft' }
  }
}

onMounted(async () => {
  try {
    const [data, setup] = await Promise.all([
      api.get<DashboardStats>('/api/v1/admin/dashboard/stats'),
      api.get<{ setupStatus: number; setupStatusDescription: string; missingRequirements: string[] }>('/api/v1/admin/store-setup/status').catch(() => null)
    ])
    stats.value = data
    setupStatusInfo.value = setup
  } catch {
    stats.value = {
      totalSales: 0,
      ordersCount: 0,
      pendingOrdersCount: 0,
      customersCount: 0,
      productsCount: 0,
      lowStockCount: 0,
      recentOrders: []
    }
  } finally {
    isLoading.value = false
  }
})
</script>

<template>
  <div class="dashboard-page">
    <!-- Header -->
    <AdminPageHeader
      :title="`پیشخوان مدیریت ${storeSettingsStore.storeName}`"
      description="خلاصه عملکرد فروش، وضعیت سفارش‌های جاری و سلامت موجودی کالاها"
    >
      <template #actions>
        <v-btn
          color="secondary"
          variant="outlined"
          prepend-icon="mdi-cart-outline"
          to="/orders"
          class="font-weight-medium me-2"
        >
          سفارش‌ها
        </v-btn>

        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-plus"
          to="/products"
          class="font-weight-bold"
        >
          ثبت محصول جدید
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Store Setup Onboarding Reminder -->
    <v-alert
      v-if="setupStatusInfo && setupStatusInfo.setupStatus !== 3"
      type="info"
      variant="tonal"
      border="start"
      class="mb-6 rounded-lg"
    >
      <div class="d-flex align-center justify-space-between flex-wrap gap-3">
        <div>
          <div class="font-weight-bold mb-1">راه‌اندازی فروشگاه شما هنوز نهایی نشده است</div>
          <div class="text-caption">
            {{ setupStatusInfo.setupStatusDescription }}
            <span v-if="setupStatusInfo.missingRequirements?.length">
              ({{ setupStatusInfo.missingRequirements.length }} مورد باقی‌مانده)
            </span>
          </div>
        </div>
        <div class="d-flex gap-2">
          <v-btn size="small" color="primary" variant="flat" to="/store-setup" prepend-icon="mdi-rocket-launch-outline">
            ادامه ویزارد راه‌اندازی
          </v-btn>
          <v-btn size="small" color="secondary" variant="outlined" to="/demo-data" prepend-icon="mdi-database-cog-outline">
            مدیریت دمو
          </v-btn>
        </div>
      </div>
    </v-alert>

    <!-- Key Metrics Cards -->
    <v-row class="mb-6">
      <!-- Total Sales -->
      <v-col cols="12" sm="6" lg="3">
        <div class="metric-card fm-card pa-4">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="metric-label text-caption font-weight-bold text-slate-500">کل درآمد فروشگاه</span>
            <div class="metric-icon-box bg-primary-50 text-primary">
              <v-icon icon="mdi-cash-multiple" size="20"></v-icon>
            </div>
          </div>
          <div class="metric-value font-weight-bold text-h6 text-slate-900 mt-1">
            {{ formatPersianNumber(stats?.totalSales || 0) }}
            <span class="text-caption text-slate-500 font-weight-regular">تومان</span>
          </div>
          <div class="text-caption text-success mt-2 d-flex align-center gap-1 font-weight-medium">
            <v-icon icon="mdi-trending-up" size="14"></v-icon>
            تراکنش‌های موفق نهایی
          </div>
        </div>
      </v-col>

      <!-- Orders Count -->
      <v-col cols="12" sm="6" lg="3">
        <div class="metric-card fm-card pa-4">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="metric-label text-caption font-weight-bold text-slate-500">سفارش‌های ثبت شده</span>
            <div class="metric-icon-box bg-blue-50 text-info">
              <v-icon icon="mdi-cart-check" size="20"></v-icon>
            </div>
          </div>
          <div class="metric-value font-weight-bold text-h6 text-slate-900 mt-1">
            {{ formatPersianNumber(stats?.ordersCount || 0) }}
            <span class="text-caption text-slate-500 font-weight-regular">سفارش</span>
          </div>
          <div class="text-caption text-slate-500 mt-2">
            <strong>{{ formatPersianNumber(stats?.pendingOrdersCount || 0) }}</strong> سفارش در حال پردازش
          </div>
        </div>
      </v-col>

      <!-- Products Count -->
      <v-col cols="12" sm="6" lg="3">
        <div class="metric-card fm-card pa-4">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="metric-label text-caption font-weight-bold text-slate-500">کالاهای فعال کاتالوگ</span>
            <div class="metric-icon-box bg-emerald-50 text-success">
              <v-icon icon="mdi-package-variant-closed" size="20"></v-icon>
            </div>
          </div>
          <div class="metric-value font-weight-bold text-h6 text-slate-900 mt-1">
            {{ formatPersianNumber(stats?.productsCount || 0) }}
            <span class="text-caption text-slate-500 font-weight-regular">قلم کالا</span>
          </div>
          <router-link to="/products" class="text-caption text-primary mt-2 d-block text-decoration-none font-weight-medium">
            مشاهده و مدیریت کاتالوگ ←
          </router-link>
        </div>
      </v-col>

      <!-- Low Stock Alert -->
      <v-col cols="12" sm="6" lg="3">
        <div class="metric-card fm-card pa-4">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="metric-label text-caption font-weight-bold text-slate-500">کالاهای در آستانه اتمام</span>
            <div class="metric-icon-box bg-amber-50 text-warning">
              <v-icon icon="mdi-alert-box-outline" size="20"></v-icon>
            </div>
          </div>
          <div class="metric-value font-weight-bold text-h6 text-slate-900 mt-1">
            {{ formatPersianNumber(stats?.lowStockCount || 0) }}
            <span class="text-caption text-slate-500 font-weight-regular">کالا</span>
          </div>
          <router-link to="/inventory" class="text-caption text-warning mt-2 d-block text-decoration-none font-weight-medium">
            بررسی انبار و تأمین موجودی ←
          </router-link>
        </div>
      </v-col>
    </v-row>

    <!-- Recent Orders Section -->
    <div class="fm-card pa-5">
      <div class="d-flex align-center justify-space-between mb-4 border-b pb-3">
        <div class="d-flex align-center gap-2">
          <v-icon icon="mdi-clock-time-four-outline" color="primary" size="22"></v-icon>
          <div>
            <h3 class="text-subtitle-1 font-weight-bold text-slate-800 ma-0">آخرین سفارش‌های دریافتی</h3>
            <span class="text-caption text-slate-500">سفارش‌های لحظه‌ای ثبت شده توسط خریداران</span>
          </div>
        </div>

        <v-btn variant="text" color="primary" size="small" to="/orders" append-icon="mdi-arrow-left">
          مشاهده همه سفارش‌ها
        </v-btn>
      </div>

      <div class="fm-table-wrapper border">
        <table class="fm-table">
          <thead>
            <tr>
              <th class="text-right" style="width: 150px;">شماره سفارش</th>
              <th class="text-right">نام مشتری</th>
              <th class="text-right" style="width: 160px;">زمان ثبت</th>
              <th class="text-right" style="width: 150px;">مبلغ پرداختی</th>
              <th class="text-center" style="width: 140px;">وضعیت</th>
              <th class="text-center" style="width: 100px;">مشاهده</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="isLoading">
              <td colspan="6" class="text-center py-6 text-slate-400">در حال بارگذاری اطلاعات...</td>
            </tr>
            <tr v-else-if="!stats?.recentOrders || stats.recentOrders.length === 0">
              <td colspan="6" class="text-center py-8 text-slate-400">هنوز سفارشی در سیستم ثبت نشده است.</td>
            </tr>
            <tr v-for="order in stats?.recentOrders" :key="order.id">
              <td>
                <span class="code-ltr font-mono font-weight-bold text-slate-900">#{{ order.orderNumber }}</span>
              </td>
              <td class="font-weight-medium text-slate-800">{{ order.customerName }}</td>
              <td class="text-caption text-slate-500">{{ formatDate(order.createdAtUtc) }}</td>
              <td>
                <PriceDisplay :price="order.totalAmount" />
              </td>
              <td class="text-center">
                <span class="fm-badge" :class="getStatusBadge(order.status).class">
                  <span class="fm-badge-dot"></span>
                  <span>{{ getStatusBadge(order.status).label }}</span>
                </span>
              </td>
              <td class="text-center">
                <v-btn
                  icon="mdi-eye-outline"
                  size="small"
                  variant="text"
                  color="primary"
                  to="/orders"
                  title="مشاهده سفارش"
                ></v-btn>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

<style scoped>
.dashboard-page {
  animation: fadeIn 0.2s ease-in-out;
}

.border-b {
  border-bottom: 1px solid var(--fm-border-color);
}

.metric-card {
  transition: transform 0.2s ease, box-shadow 0.2s ease;
}

.metric-card:hover {
  transform: translateY(-2px);
  box-shadow: var(--fm-shadow-md);
}

.metric-icon-box {
  width: 38px;
  height: 38px;
  border-radius: var(--fm-radius-md);
  display: flex;
  align-items: center;
  justify-content: center;
}

.bg-primary-50 {
  background-color: var(--fm-color-primary-50);
}

.bg-blue-50 {
  background-color: #f0f9ff;
}

.bg-emerald-50 {
  background-color: #ecfdf5;
}

.bg-amber-50 {
  background-color: #fffbeb;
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
