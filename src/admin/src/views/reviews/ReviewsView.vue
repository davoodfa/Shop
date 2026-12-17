<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify, type PagedList } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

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

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'نظرات مشتریان', to: '/reviews' }
]

// Rejection dialog
const isRejectDialogOpen = ref(false)
const activeReview = ref<ReviewItem | null>(null)
const rejectionReason = ref('')
const isSubmitting = ref(false)

// Delete confirm dialog
const isDeleteDialogOpen = ref(false)
const itemToDelete = ref<ReviewItem | null>(null)
const isDeleting = ref(false)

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
    notify('نظر خریدار با موفقیت تأیید و در فروشگاه منتشر شد.', 'success')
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
      rejectionReason: rejectionReason.value.trim() || 'عدم رعایت قوانین و مقررات ثبت دیدگاه'
    })
    notify('دیدگاه خریدار رد گردید.', 'info')
    isRejectDialogOpen.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت عدم تأیید نظر', 'error')
  } finally {
    isSubmitting.value = false
  }
}

const confirmDeleteReview = (item: ReviewItem) => {
  itemToDelete.value = item
  isDeleteDialogOpen.value = true
}

const executeDelete = async () => {
  if (!itemToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/reviews/${itemToDelete.value.id}`)
    notify('دیدگاه با موفقیت حذف گردید.', 'success')
    isDeleteDialogOpen.value = false
    itemToDelete.value = null
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف دیدگاه', 'error')
  } finally {
    isDeleting.value = false
  }
}

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR', {
      year: 'numeric',
      month: 'short',
      day: 'numeric'
    })
  } catch {
    return iso
  }
}
</script>

<template>
  <div class="reviews-view">
    <!-- Header -->
    <AdminPageHeader
      title="نظرات و دیدگاه‌های خریداران"
      description="بررسی کیفی، بازبینی و مدیریت دیدگاه‌ها و امتیازات کاربران برای محصولات"
      :breadcrumbs="breadcrumbs"
      :count="totalCount"
      count-label="دیدگاه"
    >
      <template #actions>
        <v-btn-toggle
          v-model="selectedStatus"
          color="primary"
          mandatory
          density="compact"
          rounded="lg"
          variant="outlined"
        >
          <v-btn value="All" class="px-3 text-caption font-weight-medium">همه</v-btn>
          <v-btn value="Pending" class="px-3 text-caption font-weight-medium">در انتظار بررسی</v-btn>
          <v-btn value="Approved" class="px-3 text-caption font-weight-medium">تأیید شده</v-btn>
          <v-btn value="Rejected" class="px-3 text-caption font-weight-medium">رد شده</v-btn>
        </v-btn-toggle>
      </template>
    </AdminPageHeader>

    <!-- Table -->
    <div class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">محصول مربوطه</th>
            <th class="text-right">کاربر نظر دهنده</th>
            <th class="text-center">امتیاز</th>
            <th class="text-right">دیدگاه و ارزیابی</th>
            <th class="text-center">وضعیت انتشار</th>
            <th class="text-right">تاریخ ثبت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="5" :cols="7" />
        </tbody>

        <tbody v-else-if="reviews.length === 0">
          <tr>
            <td colspan="7" class="pa-0">
              <EmptyState
                title="نظری یافت نشد"
                description="هیچ دیدگاهی در این وضعیت فیلتر شده وجود ندارد."
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="r in reviews" :key="r.id">
            <!-- Product -->
            <td>
              <div class="d-flex flex-column">
                <span class="font-weight-bold text-slate-800">{{ r.productName }}</span>
                <span class="text-caption font-mono text-slate-400">#{{ r.productId.slice(0, 8) }}</span>
              </div>
            </td>

            <!-- Customer -->
            <td>
              <div class="d-flex align-center gap-2">
                <span class="font-weight-medium text-slate-700">{{ r.customerName }}</span>
                <v-chip v-if="r.isVerifiedPurchase" size="x-small" color="success" variant="tonal">
                  خریدار واقعی
                </v-chip>
              </div>
            </td>

            <!-- Rating -->
            <td class="text-center">
              <div class="d-inline-flex align-center gap-1 font-mono text-amber-darken-3 font-weight-bold text-caption">
                <v-icon icon="mdi-star" size="14" color="amber-darken-3"></v-icon>
                <span>{{ r.rating }}</span>
              </div>
            </td>

            <!-- Comment -->
            <td style="max-width: 380px;">
              <div v-if="r.title" class="font-weight-bold text-caption text-slate-800 mb-1">{{ r.title }}</div>
              <p class="text-caption text-slate-600 mb-0 text-truncate" style="white-space: normal;">
                {{ r.comment }}
              </p>
              <div v-if="r.rejectionReason" class="text-caption text-error font-italic mt-1">
                دلیل رد: {{ r.rejectionReason }}
              </div>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="r.status === 'Approved' ? 'success' : (r.status === 'Pending' ? 'warning' : 'error')"
                class="font-weight-medium"
              >
                {{ r.status === 'Approved' ? 'تأیید و منتشر' : (r.status === 'Pending' ? 'در انتظار بررسی' : 'رد شده') }}
              </v-chip>
            </td>

            <!-- Date -->
            <td>
              <span class="text-caption text-slate-500">{{ formatDate(r.createdAtUtc) }}</span>
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-inline-flex align-center gap-1">
                <v-btn
                  v-if="r.status !== 'Approved'"
                  icon="mdi-check"
                  size="x-small"
                  variant="tonal"
                  color="success"
                  title="تأیید و انتشار"
                  @click="approveReview(r)"
                ></v-btn>
                <v-btn
                  v-if="r.status !== 'Rejected'"
                  icon="mdi-close"
                  size="x-small"
                  variant="tonal"
                  color="warning"
                  title="رد نظر"
                  @click="openRejectDialog(r)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete-outline"
                  size="x-small"
                  variant="text"
                  color="error"
                  title="حذف دیدگاه"
                  @click="confirmDeleteReview(r)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>

      <!-- Pagination -->
      <div v-if="totalCount > pageSize" class="pa-4 d-flex justify-center border-t border-slate-100">
        <v-pagination
          v-model="pageNumber"
          :length="Math.ceil(totalCount / pageSize)"
          total-visible="5"
          density="comfortable"
          rounded="lg"
        ></v-pagination>
      </div>
    </div>

    <!-- Reject Reason Dialog -->
    <v-dialog v-model="isRejectDialogOpen" max-width="500">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>علت عدم تأیید نظر خریدار</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isRejectDialogOpen = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <p class="text-caption text-slate-500 mb-3">
            دلیل عدم تأیید نظر را جهت مستندسازی ثبت نمایید:
          </p>
          <v-textarea
            v-model="rejectionReason"
            label="علت رد نظر *"
            variant="outlined"
            density="comfortable"
            rows="3"
            placeholder="مثال: درج شماره تلفن، ادبیات نامناسب، یا عدم تناسب با محصول"
          ></v-textarea>

          <div class="d-flex align-center justify-end gap-2 mt-4">
            <v-btn variant="text" @click="isRejectDialogOpen = false">انصراف</v-btn>
            <v-btn color="error" :loading="isSubmitting" class="font-weight-bold" @click="confirmReject">
              ثبت عدم تأیید
            </v-btn>
          </div>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Delete Confirm Dialog -->
    <ConfirmDialog
      v-model="isDeleteDialogOpen"
      title="حذف دائمی دیدگاه خریدار"
      :message="`آیا از حذف کامل این دیدگاه از محصول «${itemToDelete?.productName}» اطمینان دارید؟ این عمل غیرقابل بازگشت است.`"
      confirm-text="حذف دیدگاه"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="executeDelete"
    />
  </div>
</template>

<style scoped>
.reviews-view {
  display: flex;
  flex-direction: column;
}
</style>
