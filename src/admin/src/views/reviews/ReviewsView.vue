<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface ReviewItem {
  id: string
  productName: string
  customerName: string
  rating: number
  comment: string
  status: string
  createdAtUtc: string
}

const reviews = ref<ReviewItem[]>([])
const isLoading = ref(false)

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<ReviewItem>>('/api/v1/admin/reviews')
    reviews.value = res.items || []
  } catch {
    reviews.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const setStatus = async (item: ReviewItem, newStatus: string) => {
  try {
    await api.put(`/api/v1/admin/reviews/${item.id}/status`, { status: newStatus })
    notify(`نظر خریدار به وضعیت ${newStatus === 'Approved' ? 'تأیید شده' : 'رد شده'} تغییر یافت.`, 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت وضعیت نظر', 'error')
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
        <h1 class="text-h5 font-weight-black text-slate-800">نظرات و دیدگاه‌های خریداران</h1>
        <p class="text-caption text-grey">بررسی، بازبینی، تأیید و انتشار نظرات مشتریان پیرامون محصولات</p>
      </div>
    </div>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">محصول</th>
            <th class="text-right">خریدار</th>
            <th class="text-right">امتیاز</th>
            <th class="text-right">متن نظر</th>
            <th class="text-right">وضعیت</th>
            <th class="text-right">تاریخ</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="7" class="text-center py-6">در حال بارگذاری...</td>
          </tr>
          <tr v-else-if="reviews.length === 0">
            <td colspan="7" class="text-center py-6 text-grey">نظری برای بررسی وجود ندارد.</td>
          </tr>
          <tr v-for="r in reviews" :key="r.id">
            <td class="font-weight-bold">{{ r.productName }}</td>
            <td class="text-caption">{{ r.customerName }}</td>
            <td>
              <v-rating :model-value="r.rating" color="amber-darken-2" density="compact" size="small" readonly></v-rating>
            </td>
            <td class="text-caption max-w-xs">{{ r.comment }}</td>
            <td>
              <v-chip size="x-small" :color="r.status === 'Approved' ? 'success' : (r.status === 'Pending' ? 'warning' : 'error')">
                {{ r.status === 'Approved' ? 'تأیید شده' : (r.status === 'Pending' ? 'در انتظار بررسی' : 'رد شده') }}
              </v-chip>
            </td>
            <td class="text-caption">{{ formatDate(r.createdAtUtc) }}</td>
            <td class="text-center">
              <v-btn
                v-if="r.status !== 'Approved'"
                icon="mdi-check"
                size="small"
                variant="text"
                color="success"
                @click="setStatus(r, 'Approved')"
                title="تأیید و انتشار"
              ></v-btn>
              <v-btn
                v-if="r.status !== 'Rejected'"
                icon="mdi-close"
                size="small"
                variant="text"
                color="error"
                @click="setStatus(r, 'Rejected')"
                title="عدم تأیید"
              ></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>
  </div>
</template>
