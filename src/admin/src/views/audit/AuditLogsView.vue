<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, type PagedList } from '@/services/api'

interface AuditLog {
  id: string
  module: string
  description: string
  performedBy: string
  timestamp: string
}

const logs = ref<AuditLog[]>([])
const selectedModule = ref('')
const isLoading = ref(false)

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<AuditLog>>('/api/v1/admin/audit-logs', {
      module: selectedModule.value || undefined,
      pageSize: 50
    })
    logs.value = res.items || []
  } catch {
    logs.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleString('fa-IR')
  } catch {
    return iso
  }
}

const getModuleColor = (mod: string) => {
  switch (mod) {
    case 'Orders':
      return 'primary'
    case 'Inventory':
      return 'warning'
    case 'Promotions':
      return 'purple'
    default:
      return 'blue-grey'
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">سوابق امنیتی و لاگ سیستم (Audit Logs)</h1>
        <p class="text-caption text-grey">ردگیری غیرقابل دستکاری کلیه رخدادهای حساس انبار، سفارش‌ها و احراز هویت</p>
      </div>
    </div>

    <!-- Filter -->
    <v-card elevation="2" rounded="xl" class="pa-4 mb-4">
      <v-row align="center">
        <v-col cols="12" sm="6" md="4">
          <v-select
            v-model="selectedModule"
            :items="[
              { title: 'همه ماژول‌ها', value: '' },
              { title: 'سفارش‌ها (Orders)', value: 'Orders' },
              { title: 'انبار و کالا (Inventory)', value: 'Inventory' },
              { title: 'تخفیف و کوپن (Promotions)', value: 'Promotions' }
            ]"
            item-title="title"
            item-value="value"
            label="فیلتر ماژول"
            variant="outlined"
            density="compact"
            hide-details
            @update:model-value="loadData"
          ></v-select>
        </v-col>
      </v-row>
    </v-card>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">زمان وقوع</th>
            <th class="text-right">ماژول</th>
            <th class="text-right">شرح عملیات</th>
            <th class="text-right">کاربر / عامل</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="4" class="text-center py-6">در حال بارگذاری لاگ‌ها...</td>
          </tr>
          <tr v-else-if="logs.length === 0">
            <td colspan="4" class="text-center py-6 text-grey">هیچ رکوردی در لاگ امنیتی ثبت نشده است.</td>
          </tr>
          <tr v-for="l in logs" :key="l.id">
            <td class="font-mono text-caption">{{ formatDate(l.timestamp) }}</td>
            <td>
              <v-chip size="x-small" :color="getModuleColor(l.module)" class="font-weight-bold">
                {{ l.module }}
              </v-chip>
            </td>
            <td class="text-caption font-weight-medium">{{ l.description }}</td>
            <td class="font-mono text-caption text-grey-darken-1">{{ l.performedBy }}</td>
          </tr>
        </tbody>
      </v-table>
    </v-card>
  </div>
</template>
