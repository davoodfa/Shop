<script setup lang="ts">
import { ref } from 'vue'

const selectedPeriod = ref('month')

const reportStats = ref({
  totalSales: 458900000,
  ordersCount: 142,
  averageOrderValue: 3231690,
  topSellingCategories: [
    { name: 'کالای دیجیتال و موبایل', sales: 280000000, share: 61 },
    { name: 'لوازم جانبی و کامپیوتر', sales: 98000000, share: 21 },
    { name: 'لوازم خانگی', sales: 80900000, share: 18 }
  ]
})

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">گزارش‌های جامع مالی و فروش</h1>
        <p class="text-caption text-grey">تحلیل شاخص‌های کلیدی عملکرد (KPIs) و روند درآمدی فروشگاه</p>
      </div>

      <v-btn-toggle v-model="selectedPeriod" color="primary" mandatory density="compact">
        <v-btn value="week">هفتگی</v-btn>
        <v-btn value="month">ماهانه</v-btn>
        <v-btn value="year">سالانه</v-btn>
      </v-btn-toggle>
    </div>

    <v-row class="mb-4">
      <v-col cols="12" md="4">
        <v-card elevation="2" rounded="xl" class="pa-5 bg-blue-lighten-5">
          <div class="text-caption text-blue-darken-3 font-weight-bold">مجموع درآمد حاصل از فروش</div>
          <div class="text-h5 font-weight-black text-blue-darken-4 mt-2">
            {{ formatPrice(reportStats.totalSales) }} تومان
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" md="4">
        <v-card elevation="2" rounded="xl" class="pa-5 bg-purple-lighten-5">
          <div class="text-caption text-purple-darken-3 font-weight-bold">تعداد کل سفارش‌های تکمیل‌شده</div>
          <div class="text-h5 font-weight-black text-purple-darken-4 mt-2">
            {{ reportStats.ordersCount }} سفارش
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" md="4">
        <v-card elevation="2" rounded="xl" class="pa-5 bg-emerald-lighten-5">
          <div class="text-caption text-green-darken-3 font-weight-bold">میانگین مبلغ هر فاکتور (AOV)</div>
          <div class="text-h5 font-weight-black text-green-darken-4 mt-2">
            {{ formatPrice(reportStats.averageOrderValue) }} تومان
          </div>
        </v-card>
      </v-col>
    </v-row>

    <!-- Top Categories -->
    <v-card elevation="2" rounded="xl" class="pa-6">
      <h3 class="text-subtitle-1 font-weight-bold mb-4">سهم فروش دسته‌بندی‌های برتر</h3>
      <div v-for="cat in reportStats.topSellingCategories" :key="cat.name" class="mb-4">
        <div class="d-flex justify-space-between text-caption font-weight-bold mb-1">
          <span>{{ cat.name }}</span>
          <span>{{ formatPrice(cat.sales) }} ت ({{ cat.share }}٪)</span>
        </div>
        <v-progress-linear :model-value="cat.share" color="primary" height="10" rounded></v-progress-linear>
      </div>
    </v-card>
  </div>
</template>
