<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api } from '@/services/api'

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

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR')
  } catch {
    return iso
  }
}

const getStatusColor = (status: string) => {
  switch (status) {
    case 'Paid':
    case 'Processing':
      return 'info'
    case 'Shipped':
      return 'purple'
    case 'Delivered':
      return 'success'
    case 'Cancelled':
      return 'error'
    default:
      return 'warning'
  }
}

onMounted(async () => {
  try {
    const data = await api.get<DashboardStats>('/api/v1/admin/dashboard/stats')
    stats.value = data
  } catch {
    // Fallback default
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
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-6">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">پیشخوان مدیریت فروشگاه</h1>
        <p class="text-caption text-grey-darken-1">نمای کلی از وضعیت فروش، سفارش‌ها و موجودی انبار</p>
      </div>

      <div class="d-flex gap-2">
        <v-btn color="primary" prepend-icon="mdi-plus" to="/products" rounded="lg">
          ثبت محصول جدید
        </v-btn>
        <v-btn color="secondary" variant="tonal" prepend-icon="mdi-cart" to="/orders" rounded="lg">
          سفارش‌ها
        </v-btn>
      </div>
    </div>

    <!-- Stat Metric Cards -->
    <v-row class="mb-4">
      <v-col cols="12" sm="6" md="4" lg="2">
        <v-card elevation="2" rounded="xl" class="pa-4 bg-blue-lighten-5 border-blue">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption font-weight-bold text-blue-darken-3">کل فروش</span>
            <v-avatar color="blue" size="36">
              <v-icon color="white" icon="mdi-cash-multiple" size="20"></v-icon>
            </v-avatar>
          </div>
          <div class="text-h6 font-weight-black text-blue-darken-4">
            {{ formatPrice(stats?.totalSales || 0) }}
          </div>
          <div class="text-caption text-blue-darken-2">تومان</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="4" lg="2">
        <v-card elevation="2" rounded="xl" class="pa-4 bg-purple-lighten-5">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption font-weight-bold text-purple-darken-3">تعداد کل سفارشات</span>
            <v-avatar color="purple" size="36">
              <v-icon color="white" icon="mdi-shopping" size="20"></v-icon>
            </v-avatar>
          </div>
          <div class="text-h6 font-weight-black text-purple-darken-4">
            {{ stats?.ordersCount || 0 }}
          </div>
          <div class="text-caption text-purple-darken-2">سفارش ثبت‌شده</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="4" lg="2">
        <v-card elevation="2" rounded="xl" class="pa-4 bg-amber-lighten-5">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption font-weight-bold text-amber-darken-3">سفارشات در انتظار</span>
            <v-avatar color="amber-darken-2" size="36">
              <v-icon color="white" icon="mdi-clock-outline" size="20"></v-icon>
            </v-avatar>
          </div>
          <div class="text-h6 font-weight-black text-amber-darken-4">
            {{ stats?.pendingOrdersCount || 0 }}
          </div>
          <div class="text-caption text-amber-darken-2">نیاز به پیگیری</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="4" lg="2">
        <v-card elevation="2" rounded="xl" class="pa-4 bg-emerald-lighten-5">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption font-weight-bold text-green-darken-3">مشتریان ثبت‌نامی</span>
            <v-avatar color="green" size="36">
              <v-icon color="white" icon="mdi-account-group" size="20"></v-icon>
            </v-avatar>
          </div>
          <div class="text-h6 font-weight-black text-green-darken-4">
            {{ stats?.customersCount || 0 }}
          </div>
          <div class="text-caption text-green-darken-2">کاربر فعال</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="4" lg="2">
        <v-card elevation="2" rounded="xl" class="pa-4 bg-indigo-lighten-5">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption font-weight-bold text-indigo-darken-3">تنوع کالاها</span>
            <v-avatar color="indigo" size="36">
              <v-icon color="white" icon="mdi-package-variant" size="20"></v-icon>
            </v-avatar>
          </div>
          <div class="text-h6 font-weight-black text-indigo-darken-4">
            {{ stats?.productsCount || 0 }}
          </div>
          <div class="text-caption text-indigo-darken-2">محصول در کاتالوگ</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="4" lg="2">
        <v-card elevation="2" rounded="xl" class="pa-4 bg-red-lighten-5">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption font-weight-bold text-red-darken-3">هشدار کسری موجودی</span>
            <v-avatar color="red" size="36">
              <v-icon color="white" icon="mdi-alert-circle-outline" size="20"></v-icon>
            </v-avatar>
          </div>
          <div class="text-h6 font-weight-black text-red-darken-4">
            {{ stats?.lowStockCount || 0 }}
          </div>
          <div class="text-caption text-red-darken-2">کمتر از ۵ عدد</div>
        </v-card>
      </v-col>
    </v-row>

    <!-- Recent Orders Table -->
    <v-card elevation="2" rounded="xl" class="pa-4">
      <div class="d-flex align-center justify-space-between mb-4">
        <div class="d-flex align-center gap-2">
          <v-icon icon="mdi-history" color="primary"></v-icon>
          <span class="text-subtitle-1 font-weight-bold">آخرین سفارشات دریافتی</span>
        </div>
        <v-btn variant="text" color="primary" to="/orders" size="small">
          مشاهده همه سفارش‌ها
        </v-btn>
      </div>

      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">شماره سفارش</th>
            <th class="text-right">مشتری</th>
            <th class="text-right">مبلغ کل</th>
            <th class="text-right">وضعیت سفارش</th>
            <th class="text-right">وضعیت پرداخت</th>
            <th class="text-right">تاریخ ثبت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="stats?.recentOrders && stats.recentOrders.length === 0">
            <td colspan="7" class="text-center py-6 text-grey">هنوز سفارشی ثبت نشده است.</td>
          </tr>
          <tr v-for="order in stats?.recentOrders" :key="order.id">
            <td class="font-weight-bold font-mono">{{ order.orderNumber }}</td>
            <td>{{ order.customerName }}</td>
            <td class="font-weight-bold">{{ formatPrice(order.totalAmount) }} ت</td>
            <td>
              <v-chip size="x-small" :color="getStatusColor(order.status)" class="font-weight-bold">
                {{ order.status }}
              </v-chip>
            </td>
            <td>
              <v-chip size="x-small" :color="order.paymentStatus === 'Succeeded' ? 'success' : 'grey'">
                {{ order.paymentStatus }}
              </v-chip>
            </td>
            <td class="text-caption">{{ formatDate(order.createdAtUtc) }}</td>
            <td class="text-center">
              <v-btn icon="mdi-eye" size="small" variant="text" color="primary" to="/orders"></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>
  </div>
</template>
