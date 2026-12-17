<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'

interface CustomerUser {
  id: string
  email: string
  firstName: string
  lastName: string
  phoneNumber?: string
  isActive: boolean
  isLockedOut: boolean
  createdAtUtc: string
}

const customers = ref<CustomerUser[]>([])
const isLoading = ref(false)
const search = ref('')

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'مشتریان', to: '/customers' }
]

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<CustomerUser>>('/api/v1/admin/users', {
      role: 'Customer',
      search: search.value || undefined,
      pageSize: 50
    })
    customers.value = res.items || []
  } catch {
    customers.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const toggleStatus = async (user: CustomerUser) => {
  try {
    await api.put(`/api/v1/admin/users/${user.id}/status`, {
      isActive: !user.isActive
    })
    notify(`وضعیت کاربر با موفقیت به ${!user.isActive ? 'فعال' : 'غیرفعال'} تغییر یافت.`, 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در تغییر وضعیت کاربر', 'error')
  }
}

const unlockAccount = async (user: CustomerUser) => {
  try {
    await api.post(`/api/v1/admin/users/${user.id}/unlock`)
    notify('قفل حساب کاربری با موفقیت باز شد.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در باز کردن قفل حساب', 'error')
  }
}

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR', {
      year: 'numeric',
      month: 'long',
      day: 'numeric'
    })
  } catch {
    return iso
  }
}
</script>

<template>
  <div class="customers-view">
    <!-- Header -->
    <AdminPageHeader
      title="مدیریت مشتریان"
      description="مشاهده حساب‌های کاربری، کنترل وضعیت دسترسی و رفع قفل امنیتی ورود"
      :breadcrumbs="breadcrumbs"
      :count="customers.length"
      count-label="مشتری"
    >
      <template #actions>
        <v-btn
          variant="outlined"
          color="slate-600"
          prepend-icon="mdi-refresh"
          :loading="isLoading"
          @click="loadData"
        >
          تازه‌سازی
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Search Toolbar -->
    <div class="fm-card mb-4 pa-4">
      <v-row dense align="center">
        <v-col cols="12" sm="8" md="6">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            placeholder="جستجوی نام، نام خانوادگی یا ایمیل مشتری..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            @keyup.enter="loadData"
            @click:clear="loadData"
          ></v-text-field>
        </v-col>
        <v-col cols="12" sm="4" md="3">
          <v-btn
            color="primary"
            variant="flat"
            prepend-icon="mdi-filter-outline"
            block
            @click="loadData"
          >
            اعمال فیلتر
          </v-btn>
        </v-col>
      </v-row>
    </div>

    <!-- Table -->
    <div class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">مشتری</th>
            <th class="text-right">ایمیل</th>
            <th class="text-right">شماره تماس</th>
            <th class="text-center">وضعیت حساب</th>
            <th class="text-center">امنیت حساب</th>
            <th class="text-right">تاریخ عضویت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>

        <!-- Loading -->
        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="5" :cols="7" />
        </tbody>

        <!-- Empty -->
        <tbody v-else-if="customers.length === 0">
          <tr>
            <td colspan="7" class="pa-0">
              <EmptyState
                title="مشتری‌ای یافت نشد"
                description="عبارت دیگری را جستجو کنید یا فیلترها را پاکسازی نمایید."
              />
            </td>
          </tr>
        </tbody>

        <!-- Rows -->
        <tbody v-else>
          <tr v-for="c in customers" :key="c.id">
            <!-- Customer -->
            <td>
              <div class="d-flex align-center gap-3">
                <v-avatar color="primary-lighten-5" size="38" class="text-primary font-weight-bold">
                  {{ (c.firstName?.[0] || 'م') }}
                </v-avatar>
                <div class="d-flex flex-column">
                  <span class="font-weight-bold text-slate-800">{{ c.firstName }} {{ c.lastName }}</span>
                  <span class="text-caption text-slate-400">شناسه: {{ c.id.slice(0, 8) }}</span>
                </div>
              </div>
            </td>

            <!-- Email -->
            <td>
              <span class="font-mono text-caption text-slate-700 force-ltr">{{ c.email }}</span>
            </td>

            <!-- Phone -->
            <td>
              <span v-if="c.phoneNumber" class="font-mono text-caption text-slate-700 force-ltr">
                {{ c.phoneNumber }}
              </span>
              <span v-else class="text-slate-400 text-caption">—</span>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="c.isActive ? 'success' : 'error'"
                class="font-weight-medium"
              >
                {{ c.isActive ? 'فعال' : 'مسدود شده' }}
              </v-chip>
            </td>

            <!-- Security / Lock -->
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="c.isLockedOut ? 'error' : 'slate-500'"
                class="font-weight-medium"
              >
                {{ c.isLockedOut ? 'قفل شده' : 'عادی' }}
              </v-chip>
            </td>

            <!-- Join Date -->
            <td>
              <span class="text-caption text-slate-600">{{ formatDate(c.createdAtUtc) }}</span>
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-inline-flex align-center gap-1">
                <v-btn
                  v-if="c.isLockedOut"
                  size="small"
                  variant="tonal"
                  color="warning"
                  prepend-icon="mdi-lock-open-outline"
                  class="font-weight-medium"
                  @click="unlockAccount(c)"
                >
                  رفع قفل
                </v-btn>
                <v-btn
                  size="small"
                  variant="outlined"
                  :color="c.isActive ? 'error' : 'success'"
                  class="font-weight-medium"
                  @click="toggleStatus(c)"
                >
                  {{ c.isActive ? 'مسدودسازی' : 'فعال‌سازی' }}
                </v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<style scoped>
.customers-view {
  display: flex;
  flex-direction: column;
}
</style>
