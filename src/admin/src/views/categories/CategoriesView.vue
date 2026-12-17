<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { api, notify, resolveAssetUrl } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'

const storeSettingsStore = useStoreSettingsStore()
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'
import MediaPickerModal from '@/views/cms/components/MediaPickerModal.vue'

interface CategoryItem {
  id: string
  name: string
  slug: string
  description?: string
  imageUrl?: string
  parentCategoryId?: string | null
  displayOrder: number
  isActive?: boolean
  productsCount?: number
}

const categories = ref<CategoryItem[]>([])
const isLoading = ref(false)
const search = ref('')
const showDialog = ref(false)
const showDeleteConfirm = ref(false)
const selectedCategory = ref<CategoryItem | null>(null)
const isSaving = ref(false)
const isDeleting = ref(false)

// Image upload and media library states
const isMediaPickerOpen = ref(false)
const isUploadingImage = ref(false)
const fileInputRef = ref<HTMLInputElement | null>(null)

// Preview modal state
const showImagePreviewModal = ref(false)
const previewCategory = ref<CategoryItem | null>(null)

const form = ref({
  id: '',
  name: '',
  slug: '',
  description: '',
  imageUrl: '',
  parentCategoryId: null as string | null,
  displayOrder: 1,
  isActive: true
})

const breadcrumbs = [
  { title: 'داشبورد', to: '/dashboard' },
  { title: 'دسته‌بندی‌ها', disabled: true }
]

const loadData = async () => {
  isLoading.value = true
  try {
    const data = await api.get<CategoryItem[]>('/api/v1/admin/categories?includeInactive=true')
    categories.value = data || []
  } catch (err: any) {
    categories.value = []
    notify(err.message || 'خطا در بارگذاری دسته‌بندی‌ها', 'error')
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadData()
})

const filteredCategories = computed(() => {
  if (!search.value.trim()) return categories.value
  const q = search.value.trim().toLowerCase()
  return categories.value.filter(
    (c) => c.name.toLowerCase().includes(q) || c.slug.toLowerCase().includes(q)
  )
})

const generateSlug = () => {
  if (!form.value.name) return
  form.value.slug = form.value.name
    .trim()
    .toLowerCase()
    .replace(/[\s\u200c]+/g, '-')
    .replace(/[^a-z0-9\-]/g, '')
    .replace(/-+/g, '-')
    .replace(/^-|-$/g, '') || `cat-${Date.now().toString().slice(-4)}`
}

const onNameBlur = () => {
  if (!form.value.slug) {
    generateSlug()
  }
}

const openCreateDialog = () => {
  form.value = {
    id: '',
    name: '',
    slug: '',
    description: '',
    imageUrl: '',
    parentCategoryId: null,
    displayOrder: categories.value.length + 1,
    isActive: true
  }
  showDialog.value = true
}

const openEditDialog = (item: CategoryItem) => {
  form.value = {
    id: item.id,
    name: item.name,
    slug: item.slug,
    description: item.description || '',
    imageUrl: item.imageUrl || '',
    parentCategoryId: item.parentCategoryId || null,
    displayOrder: item.displayOrder,
    isActive: item.isActive !== false
  }
  showDialog.value = true
}

const triggerUpload = () => {
  fileInputRef.value?.click()
}

const onFileChange = async (event: Event) => {
  const target = event.target as HTMLInputElement
  if (!target.files || target.files.length === 0) return
  const file = target.files[0]

  isUploadingImage.value = true
  try {
    const formData = new FormData()
    formData.append('file', file)

    let uploadedUrl = ''
    if (form.value.id) {
      // Direct update for existing category
      const res = await api.post<any>(
        `/api/v1/admin/categories/${form.value.id}/image`,
        formData
      )
      uploadedUrl = res?.imageUrl || res?.data?.imageUrl || ''
    } else {
      // Standalone upload for new category
      const res = await api.post<{ url?: string; imageUrl?: string }>(
        '/api/v1/admin/categories/upload-image',
        formData
      )
      uploadedUrl = res?.url || res?.imageUrl || ''
    }

    if (uploadedUrl) {
      form.value.imageUrl = uploadedUrl
      notify('تصویر با موفقیت بارگذاری شد.', 'success')
    }
  } catch (err: any) {
    notify(err?.message || 'خطا در بارگذاری تصویر', 'error')
  } finally {
    isUploadingImage.value = false
    if (target) target.value = ''
  }
}

const onMediaSelected = (item: { url: string }) => {
  form.value.imageUrl = item.url
  notify('تصویر از کتابخانه رسانه انتخاب شد.', 'success')
}

const removeImage = async () => {
  const previousUrl = form.value.imageUrl
  form.value.imageUrl = ''

  if (form.value.id && previousUrl) {
    try {
      await api.delete(`/api/v1/admin/categories/${form.value.id}/image`)
      notify('تصویر دسته‌بندی حذف شد.', 'info')
    } catch {
      // Will be saved on dialog submit
    }
  }
}

const openImagePreview = (cat: CategoryItem) => {
  if (!cat.imageUrl) return
  previewCategory.value = cat
  showImagePreviewModal.value = true
}

const handleSave = async () => {
  if (!form.value.name.trim()) {
    notify('نام دسته‌بندی الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name: form.value.name.trim(),
      slug: (form.value.slug || form.value.name).trim().toLowerCase().replace(/[\s\u200c]+/g, '-'),
      description: form.value.description?.trim() || null,
      imageUrl: form.value.imageUrl?.trim() || null,
      parentCategoryId: form.value.parentCategoryId || null,
      displayOrder: form.value.displayOrder || 0,
      isActive: form.value.isActive
    }

    if (!form.value.id) {
      await api.post('/api/v1/admin/categories', payload)
      notify('دسته‌بندی با موفقیت ایجاد شد.', 'success')
    } else {
      await api.put(`/api/v1/admin/categories/${form.value.id}`, payload)
      notify('دسته‌بندی با موفقیت به‌روزرسانی شد.', 'success')
    }
    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره دسته‌بندی', 'error')
  } finally {
    isSaving.value = false
  }
}

const confirmDelete = (item: CategoryItem) => {
  selectedCategory.value = item
  showDeleteConfirm.value = true
}

const handleDelete = async () => {
  if (!selectedCategory.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/categories/${selectedCategory.value.id}`)
    notify('دسته‌بندی با موفقیت حذف گردید.', 'success')
    showDeleteConfirm.value = false
    selectedCategory.value = null
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف دسته‌بندی', 'error')
  } finally {
    isDeleting.value = false
  }
}

const formatPersianNumber = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="categories-page">
    <!-- Hidden File Input for Image Upload -->
    <input
      ref="fileInputRef"
      type="file"
      accept="image/png,image/jpeg,image/webp,image/svg+xml"
      class="d-none"
      @change="onFileChange"
    />

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر دسته‌بندی از کتابخانه رسانه"
      @select="onMediaSelected"
    />

    <!-- Header -->
    <AdminPageHeader
      title="دسته‌بندی‌های کاتالوگ"
      :description="`مدیریت ساختار درختی، تصاویر شاخص و دسته‌های محصولات ${storeSettingsStore.storeName}`"
      :breadcrumbs="breadcrumbs"
      :badge-text="categories.length"
    >
      <template #actions>
        <v-btn
          variant="outlined"
          color="secondary"
          prepend-icon="mdi-refresh"
          :loading="isLoading"
          class="font-weight-medium me-2"
          @click="loadData"
        >
          تازه‌سازی
        </v-btn>

        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-plus"
          class="font-weight-bold"
          @click="openCreateDialog"
        >
          افزودن دسته‌بندی جدید
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Search Toolbar -->
    <div class="fm-card pa-4 mb-4">
      <v-row align="center" dense>
        <v-col cols="12" sm="6" md="4">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            placeholder="جستجوی عنوان یا اسلاگ دسته‌بندی..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            rounded="lg"
          ></v-text-field>
        </v-col>
        <v-col cols="12" sm="6" md="8" class="text-start text-sm-end text-caption text-slate-500">
          نمایش <strong>{{ formatPersianNumber(filteredCategories.length) }}</strong> دسته‌بندی
        </v-col>
      </v-row>
    </div>

    <!-- Data Table -->
    <div class="fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th style="width: 70px;" class="text-center">تصویر</th>
            <th class="text-right">عنوان دسته‌بندی</th>
            <th class="text-right" style="width: 180px;">اسلاگ URL</th>
            <th class="text-right" style="width: 170px;">دسته‌بندی والد</th>
            <th class="text-center" style="width: 90px;">وضعیت</th>
            <th class="text-center" style="width: 100px;">ترتیب</th>
            <th class="text-center" style="width: 120px;">عملیات</th>
          </tr>
        </thead>

        <!-- Loading -->
        <tbody v-if="isLoading">
          <tr>
            <td colspan="7" class="pa-0">
              <LoadingSkeleton :rows="5" />
            </td>
          </tr>
        </tbody>

        <!-- Empty -->
        <tbody v-else-if="filteredCategories.length === 0">
          <tr>
            <td colspan="7" class="pa-0">
              <EmptyState
                title="دسته‌بندی‌ای یافت نشد"
                description="می‌توانید عنوان جستجو را تغییر دهید یا دسته‌بندی جدیدی اضافه کنید."
                action-text="تعریف اولین دسته‌بندی"
                @action="openCreateDialog"
              />
            </td>
          </tr>
        </tbody>

        <!-- Rows -->
        <tbody v-else>
          <tr v-for="cat in filteredCategories" :key="cat.id">
            <!-- Icon/Image -->
            <td class="text-center">
              <div
                class="category-table-thumb"
                :class="{ 'cursor-pointer hover-scale': !!cat.imageUrl }"
                :title="cat.imageUrl ? 'کلیک جهت مشاهده پیش‌نمایش تصویر' : 'بدون تصویر'"
                @click="openImagePreview(cat)"
              >
                <img
                  v-if="cat.imageUrl"
                  :src="resolveAssetUrl(cat.imageUrl)"
                  :alt="cat.name"
                  loading="lazy"
                  @error="(e) => ((e.target as HTMLImageElement).style.display = 'none')"
                />
                <v-icon v-else icon="mdi-shape-outline" size="20" color="primary"></v-icon>
              </div>
            </td>

            <!-- Name -->
            <td>
              <div class="d-flex flex-column">
                <span class="font-weight-bold text-slate-800">{{ cat.name }}</span>
                <span v-if="cat.description" class="text-caption text-slate-500 text-truncate" style="max-width: 320px;">
                  {{ cat.description }}
                </span>
              </div>
            </td>

            <!-- Slug -->
            <td>
              <span class="code-ltr text-caption font-mono text-slate-500">
                /{{ cat.slug }}
              </span>
            </td>

            <!-- Parent -->
            <td>
              <v-chip size="small" variant="tonal" color="slate-600">
                {{ categories.find(c => c.id === cat.parentCategoryId)?.name || 'ریشه اصلی' }}
              </v-chip>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip
                size="x-small"
                variant="flat"
                :color="cat.isActive !== false ? 'success' : 'grey'"
                class="font-weight-medium"
              >
                {{ cat.isActive !== false ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>

            <!-- Display Order -->
            <td class="text-center font-weight-bold text-slate-700">
              {{ formatPersianNumber(cat.displayOrder) }}
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn
                  icon="mdi-pencil-outline"
                  size="small"
                  variant="text"
                  color="primary"
                  title="ویرایش دسته‌بندی و تصویر"
                  @click="openEditDialog(cat)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete-outline"
                  size="small"
                  variant="text"
                  color="error"
                  title="حذف"
                  @click="confirmDelete(cat)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Create/Edit Modal -->
    <v-dialog v-model="showDialog" max-width="620">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>{{ form.id ? 'ویرایش دسته‌بندی و تصویر' : 'تعریف دسته‌بندی جدید' }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSave">
            <v-row dense>
              <v-col cols="12" sm="8">
                <v-text-field
                  v-model="form.name"
                  label="عنوان دسته‌بندی *"
                  placeholder="مثال: میوه و سبزیجات تازه"
                  variant="outlined"
                  density="comfortable"
                  required
                  @blur="onNameBlur"
                ></v-text-field>
              </v-col>

              <v-col cols="12" sm="4">
                <v-text-field
                  v-model.number="form.displayOrder"
                  label="ترتیب نمایش"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                ></v-text-field>
              </v-col>
            </v-row>

            <v-text-field
              v-model="form.slug"
              label="اسلاگ اینترنتی (Slug) *"
              placeholder="fresh-fruits"
              variant="outlined"
              density="comfortable"
              class="force-ltr my-1"
              required
            >
              <template #append-inner>
                <v-btn icon="mdi-auto-fix" variant="text" size="small" title="تولید خودکار" @click="generateSlug"></v-btn>
              </template>
            </v-text-field>

            <v-select
              v-model="form.parentCategoryId"
              :items="categories.filter(c => c.id !== form.id)"
              item-title="name"
              item-value="id"
              label="دسته‌بندی والد (اختیاری)"
              variant="outlined"
              density="comfortable"
              clearable
              placeholder="دسته ریشه"
              class="my-1"
            ></v-select>

            <!-- Image Management Section -->
            <div class="category-image-card my-3 pa-4 rounded-xl border bg-slate-50">
              <div class="d-flex align-center justify-space-between mb-3">
                <span class="text-subtitle-2 font-weight-bold text-slate-800 d-flex align-center gap-1">
                  <v-icon size="18" color="primary">mdi-image-outline</v-icon>
                  تصویر شاخص دسته‌بندی
                </span>

                <div class="d-flex gap-2">
                  <v-btn
                    size="small"
                    variant="tonal"
                    color="secondary"
                    prepend-icon="mdi-image-multiple-outline"
                    @click="isMediaPickerOpen = true"
                  >
                    کتابخانه رسانه
                  </v-btn>
                  <v-btn
                    size="small"
                    variant="flat"
                    color="primary"
                    prepend-icon="mdi-cloud-upload-outline"
                    :loading="isUploadingImage"
                    @click="triggerUpload"
                  >
                    آپلود تصویر
                  </v-btn>
                </div>
              </div>

              <!-- When Image Exists -->
              <div v-if="form.imageUrl" class="image-preview-container d-flex align-center gap-3 bg-white pa-3 rounded-lg border">
                <div class="preview-box">
                  <img
                    :src="resolveAssetUrl(form.imageUrl)"
                    alt="پیش‌نمایش تصویر دسته‌بندی"
                    class="preview-img"
                    @error="(e) => ((e.target as HTMLImageElement).src = '')"
                  />
                </div>
                <div class="flex-grow-1 overflow-hidden">
                  <div class="text-caption font-mono text-slate-700 text-truncate dir-ltr" :title="form.imageUrl">
                    {{ form.imageUrl }}
                  </div>
                  <div class="text-caption text-slate-400 mt-1">
                    تصویر شاخص برای نمایش در منوی اصلی، هدر و دسته‌بندی‌های صفحه نخست
                  </div>
                </div>
                <v-btn
                  icon="mdi-delete-outline"
                  size="small"
                  color="error"
                  variant="text"
                  title="حذف تصویر"
                  @click="removeImage"
                ></v-btn>
              </div>

              <!-- When No Image is Selected -->
              <div
                v-else
                class="category-dropzone text-center pa-4 rounded-lg border border-dashed bg-white cursor-pointer"
                @click="triggerUpload"
              >
                <v-icon size="32" color="slate-400" class="mb-1">mdi-image-plus-outline</v-icon>
                <div class="text-caption font-weight-bold text-slate-700">کلیک برای انتخاب و بارگذاری مستقیم تصویر</div>
                <div class="text-caption text-slate-400 mt-1">یا از دکمه «کتابخانه رسانه» تصویری از قبل بارگذاری‌شده را برگزینید.</div>
              </div>

              <!-- Manual URL Input -->
              <div class="mt-3">
                <v-text-field
                  v-model="form.imageUrl"
                  density="compact"
                  variant="outlined"
                  label="آدرس تصویر (URL)"
                  placeholder="/uploads/categories/fresh-fruits.webp"
                  dir="ltr"
                  hide-details
                  class="force-ltr text-caption bg-white"
                  clearable
                >
                  <template #prepend-inner>
                    <v-icon size="16" color="slate-400">mdi-link-variant</v-icon>
                  </template>
                </v-text-field>
              </div>
            </div>

            <v-textarea
              v-model="form.description"
              label="توضیح دسته‌بندی"
              placeholder="توضیح کوتاه درباره اقلام این دسته..."
              rows="2"
              variant="outlined"
              density="comfortable"
              class="my-1"
            ></v-textarea>

            <v-switch
              v-model="form.isActive"
              color="primary"
              label="دسته‌بندی در فروشگاه فعال و قابل مشاهده باشد"
              density="compact"
              hide-details
              class="mt-2"
            ></v-switch>
          </v-form>
        </v-card-text>

        <v-card-actions class="pa-0 mt-6 d-flex align-center justify-end gap-2">
          <v-btn variant="text" color="secondary" @click="showDialog = false">انصراف</v-btn>
          <v-btn color="primary" variant="flat" :loading="isSaving" class="font-weight-bold px-6" @click="handleSave">
            ذخیره اطلاعات
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Large Image Preview Modal -->
    <v-dialog v-model="showImagePreviewModal" max-width="440">
      <v-card v-if="previewCategory" class="fm-card border-0 pa-5 text-center">
        <div class="d-flex justify-space-between align-center mb-3">
          <span class="font-weight-bold text-subtitle-1 text-slate-800">{{ previewCategory.name }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showImagePreviewModal = false"></v-btn>
        </div>
        <div class="category-modal-image-wrap rounded-xl overflow-hidden pa-2 bg-slate-50 border mb-4">
          <img
            :src="resolveAssetUrl(previewCategory.imageUrl)"
            :alt="previewCategory.name"
            class="w-100 rounded-lg object-contain"
            style="max-height: 260px;"
          />
        </div>
        <div class="d-flex justify-space-between align-center">
          <span class="text-caption font-mono text-slate-500 dir-ltr text-truncate" style="max-width: 220px;">
            {{ previewCategory.imageUrl }}
          </span>
          <v-btn
            size="small"
            variant="tonal"
            color="primary"
            prepend-icon="mdi-pencil"
            @click="openEditDialog(previewCategory); showImagePreviewModal = false"
          >
            ویرایش
          </v-btn>
        </div>
      </v-card>
    </v-dialog>

    <!-- Delete Confirm -->
    <ConfirmDialog
      v-model="showDeleteConfirm"
      title="حذف دسته‌بندی کاتالوگ"
      :message="selectedCategory ? `آیا از حذف دسته‌بندی «${selectedCategory.name}» اطمینان دارید؟` : ''"
      sub-message="در صورت حذف، کالاهای این دسته در وضعیت عمومی بدون دسته قرار خواهند گرفت."
      confirm-text="بله، حذف شود"
      cancel-text="انصراف"
      :danger="true"
      :loading="isDeleting"
      @confirm="handleDelete"
    />
  </div>
</template>

<style scoped>
.categories-page {
  animation: fadeIn 0.2s ease-in-out;
}

.category-table-thumb {
  width: 44px;
  height: 44px;
  border-radius: 10px;
  background: var(--fm-color-slate-100, #f1f5f9);
  border: 1px solid var(--fm-color-slate-200, #e2e8f0);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  margin: 0 auto;
  transition: transform 0.15s ease, box-shadow 0.15s ease;
}

.category-table-thumb img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.category-table-thumb.hover-scale:hover {
  transform: scale(1.1);
  box-shadow: 0 4px 10px rgba(0, 0, 0, 0.12);
}

.preview-box {
  width: 60px;
  height: 60px;
  border-radius: 8px;
  background: var(--fm-color-slate-100, #f1f5f9);
  border: 1px solid var(--fm-color-slate-200, #e2e8f0);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  flex-shrink: 0;
}

.preview-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.category-dropzone {
  border-color: var(--fm-color-slate-300, #cbd5e1) !important;
  transition: all 0.2s ease;
}

.category-dropzone:hover {
  border-color: var(--fm-color-primary, #16a34a) !important;
  background: var(--fm-color-primary-50, #f0fdf4) !important;
}

.cursor-pointer {
  cursor: pointer;
}

.dir-ltr {
  direction: ltr;
  text-align: left;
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
