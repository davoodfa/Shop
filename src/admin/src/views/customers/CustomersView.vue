<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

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
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت مشتریان</h1>
        <p class="text-caption text-grey">مشاهده، مدیریت دسترسی و رفع قفل امنیتی حساب‌های مشتریان</p>
      </div>
    </div>

    <!-- Filter Card -->
    <v-card elevation="2" rounded="xl" class="pa-4 mb-4">
      <v-row align="center">
        <v-col cols="12" md="6">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            label="جستجوی نام یا ایمیل مشتری..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            @keyup.enter="loadData"
            @click:clear="loadData"
          ></v-text-field>
        </v-col>
        <v-col cols="12" md="3">
          <v-btn color="primary" variant="tonal" prepend-icon="mdi-filter" block @click="loadData">
            جستجو
          </v-btn>
        </v-col>
      </v-row>
    </v-card>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">نام مشتری</th>
            <th class="text-right">ایمیل</th>
            <th class="text-right">شماره تماس</th>
            <th class="text-right">وضعیت حساب</th>
            <th class="text-right">قفل امنیتی</th>
            <th class="text-right">تاریخ عضویت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="7" class="text-center py-6">در حال بارگذاری لیست مشتریان...</td>
          </tr>
          <tr v-else-if="customers.length === 0">
            <td colspan="7" class="text-center py-6 text-grey">مشتری‌ای یافت نشد.</td>
          </tr>
          <tr v-for="c in customers" :key="c.id">
            <td class="font-weight-bold">{{ c.firstName }} {{ c.lastName }}</td>
            <td class="font-mono text-caption">{{ c.email }}</td>
            <td class="font-mono text-caption">{{ c.phoneNumber || '-' }}</td>
            <td>
              <v-chip size="x-small" :color="c.isActive ? 'success' : 'error'">
                {{ c.isActive ? 'فعال' : 'مسدود' }}
              </v-chip>
            </td>
            <td>
              <v-chip size="x-small" :color="c.isLockedOut ? 'error' : 'success'">
                {{ c.isLockedOut ? 'قفل شده' : 'عادی' }}
              </v-chip>
            </td>
            <td class="text-caption">{{ formatDate(c.createdAtUtc) }}</td>
            <td class="text-center">
              <v-btn
                v-if="c.isLockedOut"
                size="small"
                variant="tonal"
                color="warning"
                prepend-icon="mdi-lock-open-outline"
                @click="unlockAccount(c)"
                class="me-2"
              >
                رفع قفل
              </v-btn>
              <v-btn
                size="small"
                variant="text"
                :color="c.isActive ? 'error' : 'success'"
                @click="toggleStatus(c)"
              >
                {{ c.isActive ? 'مسدودسازی' : 'فعال‌سازی' }}
              </v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>
  </div>
</template>
