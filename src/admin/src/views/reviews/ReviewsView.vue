<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface ReviewItem {
  id: string
  productId: string
  productName: string
  customerName: string
  rating: number
  title: string
  comment: string
  status: string
  rejectionReason?: string
  isVerifiedPurchase: boolean
  moderatedBy?: string
  createdAtUtc: string
}

const reviews = ref<ReviewItem[]>([])
const isLoading = ref(false)
const selectedStatus = ref<string>('All')
const pageNumber = ref(1)
const pageSize = ref(15)
const totalCount = ref(0)

// Rejection dialog
const isRejectDialogOpen = ref(false)
const activeReview = ref<ReviewItem | null>(null)
const rejectionReason = ref('')
const isSubmitting = ref(false)

const loadData = async () => {
  isLoading.value = true
  try {
    const params = new URLSearchParams()
    params.append('pageNumber', pageNumber.value.toString())
    params.append('pageSize', pageSize.value.toString())
    if (selectedStatus.value !== 'All') {
      params.append('status', selectedStatus.value)
    }

    const res = await api.get<PagedList<ReviewItem>>(`/api/v1/admin/reviews?${params.toString()}`)
    reviews.value = res.items || []
    totalCount.value = res.totalCount || 0
  } catch {
    reviews.value = []
    totalCount.value = 0
  } finally {
    isLoading.value = false
  }
}

watch([selectedStatus, pageNumber], () => {
  loadData()
})

onMounted(() => loadData())

const approveReview = async (item: ReviewItem) => {
  try {
    await api.put(`/api/v1/admin/reviews/${item.id}/status`, { status: 'Approved' })
    notify('نظر خریدار با موفقیت تأیید و منتشر گردید.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در تأیید نظر', 'error')
  }
}

const openRejectDialog = (item: ReviewItem) => {
  activeReview.value = item
  rejectionReason.value = item.rejectionReason || ''
  isRejectDialogOpen.value = true
}

const confirmReject = async () => {
  if (!activeReview.value) return
  isSubmitting.value = true
  try {
    await api.put(`/api/v1/admin/reviews/${activeReview.value.id}/status`, {
      status: 'Rejected',
      rejectionReason: rejectionReason.value.trim() || 'عدم رعایت قوانین و مقررات ثبت نظر'
    })
    notify('نظر خریدار رد گردید.', 'info')
    isRejectDialogOpen.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت عدم تأیید نظر', 'error')
  } finally {
    isSubmitting.value = false
  }
}

const deleteReview = async (item: ReviewItem) => {
  if (!confirm(`آیا از حذف کامل این دیدگاه اطمینان دارید؟`)) return
  try {
    await api.delete(`/api/v1/admin/reviews/${item.id}`)
    notify('دیدگاه حذف گردید.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف دیدگاه', 'error')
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
        <p class="text-caption text-grey">بررسی، بازبینی، تأیید، رد و مدیریت نظرات مشتریان پیرامون محصولات</p>
      </div>

      <v-btn-toggle v-model="selectedStatus" color="primary" mandatory density="compact" rounded="xl">
        <v-btn value="All">همه</v-btn>
        <v-btn value="Pending">در انتظار بررسی</v-btn>
        <v-btn value="Approved">تأیید شده</v-btn>
        <v-btn value="Rejected">رد شده</v-btn>
      </v-btn-toggle>
    </div>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">محصول</th>
            <th class="text-right">خریدار</th>
            <th class="text-right">امتیاز</th>
            <th class="text-right">عنوان و متن نظر</th>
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
            <td colspan="7" class="text-center py-6 text-grey">نظری برای این فیلتر یافت نشد.</td>
          </tr>
          <tr v-for="r in reviews" :key="r.id">
            <td>
              <div class="font-weight-bold">{{ r.productName }}</div>
              <div class="text-caption text-grey">شناسه: {{ r.productId.substring(0, 8) }}...</div>
            </td>
            <td>
              <div class="font-weight-medium">{{ r.customerName }}</div>
              <v-chip v-if="r.isVerifiedPurchase" size="x-small" color="primary" variant="flat" class="mt-1">
                <v-icon start icon="mdi-check-decagram" size="12"></v-icon>
                خریدار واقعی
              </v-chip>
            </td>
            <td>
              <div class="d-flex align-center gap-1">
                <v-rating :model-value="r.rating" color="amber-darken-2" density="compact" size="small" readonly></v-rating>
                <span class="text-caption font-weight-bold">({{ r.rating }})</span>
              </div>
            </td>
            <td>
              <div v-if="r.title" class="font-weight-bold text-caption text-slate-800">{{ r.title }}</div>
              <div class="text-caption text-slate-600 line-clamp-2 max-w-sm">{{ r.comment }}</div>
              <div v-if="r.rejectionReason" class="text-caption text-error font-italic mt-1">
                علت رد: {{ r.rejectionReason }}
              </div>
            </td>
            <td>
              <v-chip size="small" :color="r.status === 'Approved' ? 'success' : (r.status === 'Pending' ? 'warning' : 'error')" variant="tonal">
                {{ r.status === 'Approved' ? 'تأیید شده' : (r.status === 'Pending' ? 'در انتظار بررسی' : 'رد شده') }}
              </v-chip>
            </td>
            <td class="text-caption">{{ formatDate(r.createdAtUtc) }}</td>
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn
                  v-if="r.status !== 'Approved'"
                  icon="mdi-check"
                  size="small"
                  variant="text"
                  color="success"
                  @click="approveReview(r)"
                  title="تأیید و انتشار نظر"
                ></v-btn>
                <v-btn
                  v-if="r.status !== 'Rejected'"
                  icon="mdi-close"
                  size="small"
                  variant="text"
                  color="warning"
                  @click="openRejectDialog(r)"
                  title="رد نظر"
                ></v-btn>
                <v-btn
                  icon="mdi-delete-outline"
                  size="small"
                  variant="text"
                  color="error"
                  @click="deleteReview(r)"
                  title="حذف دیدگاه"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </v-table>

      <!-- Pagination -->
      <div v-if="totalCount > pageSize" class="pa-4 d-flex justify-center border-t">
        <v-pagination
          v-model="pageNumber"
          :length="Math.ceil(totalCount / pageSize)"
          total-visible="5"
          density="compact"
          rounded="circle"
        ></v-pagination>
      </div>
    </v-card>

    <!-- Reject Reason Dialog -->
    <v-dialog v-model="isRejectDialogOpen" max-width="500">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">علت رد نظر مشتری</v-card-title>
        <v-card-text>
          <p class="text-caption text-grey mb-3">
            لطفاً دلیل عدم تأیید نظر را وارد کنید تا در صورت نیاز به مشتری اطلاع‌رسانی شود.
          </p>
          <v-textarea
            v-model="rejectionReason"
            label="علت رد نظر *"
            variant="outlined"
            density="compact"
            rows="3"
            placeholder="مثال: استفاده از ادبیات نامناسب، درج شماره تماس یا اطلاعات غیرمرتبط با محصول"
          ></v-textarea>
        </v-card-text>
        <v-card-actions class="justify-end">
          <v-btn variant="text" @click="isRejectDialogOpen = false">انصراف</v-btn>
          <v-btn color="error" :loading="isSubmitting" @click="confirmReject">ثبت عدم تأیید</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
