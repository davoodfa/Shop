<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify, resolveAssetUrl } from '@/services/api'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

interface MediaItem {
  id: string
  fileName: string
  storageFileName: string
  fileUrl: string
  contentType: string
  fileSize: number
  width?: number
  height?: number
  altText?: string
  title?: string
  folder: string
  createdAtUtc: string
  updatedAtUtc?: string
}

interface PagedList<T> {
  items: T[]
  totalCount: number
  pageNumber: number
  pageSize: number
  totalPages: number
}

interface MediaUsageItem {
  type: string
  title: string
  link: string
}

interface MediaUsageReport {
  totalUsages: number
  usages: MediaUsageItem[]
}

// State
const mediaItems = ref<MediaItem[]>([])
const isLoading = ref(false)
const totalCount = ref(0)
const pageNumber = ref(1)
const pageSize = ref(20)
const totalPages = ref(1)

// Filters
const search = ref('')
const selectedType = ref('all')
const selectedFolder = ref('all')
const sortBy = ref('newest')

const typeOptions = [
  { title: 'همه فرمت‌ها', value: 'all' },
  { title: 'تصاویر (JPG, PNG, WebP, SVG)', value: 'image' },
  { title: 'اسناد و فایل‌ها (PDF)', value: 'document' }
]

const folderOptions = [
  { title: 'همه پوشه‌ها', value: 'all' },
  { title: 'عمومی (General)', value: 'general' },
  { title: 'بنرهای تبلیغاتی (Banners)', value: 'banners' },
  { title: 'تصاویر مقالات و مجله (Articles)', value: 'articles' },
  { title: 'محصولات کاتالوگ (Products)', value: 'products' },
  { title: 'دسته‌بندی‌ها (Categories)', value: 'categories' }
]

// Modals
const isUploadDialogOpen = ref(false)
const isUploading = ref(false)
const isDragOver = ref(false)
const uploadError = ref<string | null>(null)
const filePreviewUrl = ref<string | null>(null)
const uploadForm = ref({
  folder: 'general',
  title: '',
  altText: ''
})
const selectedFile = ref<File | null>(null)
const fileInputRef = ref<HTMLInputElement | null>(null)

// Detail & Edit Modal
const isDetailDialogOpen = ref(false)
const currentMedia = ref<MediaItem | null>(null)
const isUpdatingMetadata = ref(false)
const usageReport = ref<MediaUsageReport | null>(null)
const isLoadingUsage = ref(false)
const copiedUrl = ref(false)

// Delete Dialog
const isConfirmDeleteDialogOpen = ref(false)
const mediaToDelete = ref<MediaItem | null>(null)
const isDeleting = ref(false)

const loadMedia = async () => {
  isLoading.value = true
  try {
    const params: Record<string, any> = {
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      sortBy: sortBy.value
    }
    if (search.value.trim()) params.search = search.value.trim()
    if (selectedType.value !== 'all') params.type = selectedType.value
    if (selectedFolder.value !== 'all') params.folder = selectedFolder.value

    const res = await api.get<PagedList<MediaItem>>('/api/v1/admin/media', params)
    if (res) {
      mediaItems.value = res.items || []
      totalCount.value = res.totalCount || 0
      totalPages.value = res.totalPages || 1
    }
  } catch {
    mediaItems.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadMedia()
})

watch([search, selectedType, selectedFolder, sortBy], () => {
  pageNumber.value = 1
  loadMedia()
})

const handleSelectedFile = (file: File) => {
  selectedFile.value = file
  uploadError.value = null
  if (!uploadForm.value.title) {
    uploadForm.value.title = file.name.replace(/\.[^/.]+$/, '')
  }
  if (file.type.startsWith('image/')) {
    if (filePreviewUrl.value) URL.revokeObjectURL(filePreviewUrl.value)
    filePreviewUrl.value = URL.createObjectURL(file)
  } else {
    filePreviewUrl.value = null
  }
}

const onFileSelect = (event: Event) => {
  const target = event.target as HTMLInputElement
  if (target.files && target.files.length > 0) {
    handleSelectedFile(target.files[0])
  }
}

const onDragOver = (e: DragEvent) => {
  e.preventDefault()
  isDragOver.value = true
}

const onDragLeave = (e: DragEvent) => {
  e.preventDefault()
  isDragOver.value = false
}

const onDrop = (e: DragEvent) => {
  e.preventDefault()
  isDragOver.value = false
  if (e.dataTransfer?.files && e.dataTransfer.files.length > 0) {
    handleSelectedFile(e.dataTransfer.files[0])
  }
}

const clearSelectedFile = () => {
  if (filePreviewUrl.value) {
    URL.revokeObjectURL(filePreviewUrl.value)
  }
  selectedFile.value = null
  filePreviewUrl.value = null
  uploadError.value = null
  if (fileInputRef.value) fileInputRef.value.value = ''
}

const openUploadDialog = (folder = 'general') => {
  uploadForm.value = {
    folder,
    title: '',
    altText: ''
  }
  clearSelectedFile()
  uploadError.value = null
  isUploadDialogOpen.value = true
}

const submitUpload = async () => {
  if (isUploading.value) return
  if (!selectedFile.value) {
    uploadError.value = 'لطفاً فایلی را برای آپلود انتخاب کنید.'
    return
  }

  uploadError.value = null
  isUploading.value = true

  const formData = new FormData()
  formData.append('file', selectedFile.value)
  formData.append('folder', uploadForm.value.folder)
  if (uploadForm.value.title.trim()) formData.append('title', uploadForm.value.title.trim())
  if (uploadForm.value.altText.trim()) formData.append('altText', uploadForm.value.altText.trim())

  try {
    await api.post('/api/v1/admin/media/upload', formData)
    notify('فایل با موفقیت بارگذاری شد.', 'success')
    isUploadDialogOpen.value = false
    clearSelectedFile()
    await loadMedia()
  } catch (err: any) {
    const errorMsg = err?.message || 'خطا در بارگذاری فایل. لطفاً پسوند و حجم مجاز را کنترل کنید.'
    uploadError.value = errorMsg
    notify(errorMsg, 'error')
  } finally {
    isUploading.value = false
  }
}

const openDetailDialog = async (item: MediaItem) => {
  currentMedia.value = { ...item }
  isDetailDialogOpen.value = true
  copiedUrl.value = false
  usageReport.value = null

  // Fetch usage report
  isLoadingUsage.value = true
  try {
    usageReport.value = await api.get<MediaUsageReport>(`/api/v1/admin/media/${item.id}/usage`)
  } catch {
    usageReport.value = { totalUsages: 0, usages: [] }
  } finally {
    isLoadingUsage.value = false
  }
}

const saveMetadata = async () => {
  if (!currentMedia.value) return
  isUpdatingMetadata.value = true
  try {
    const updated = await api.put<MediaItem>(`/api/v1/admin/media/${currentMedia.value.id}`, {
      title: currentMedia.value.title,
      altText: currentMedia.value.altText
    })
    notify('مشخصات فایل با موفقیت به‌روزرسانی شد.', 'success')
    if (updated) {
      const idx = mediaItems.value.findIndex(m => m.id === updated.id)
      if (idx !== -1) mediaItems.value[idx] = updated
    }
  } catch {
    notify('خطا در به‌روزرسانی مشخصات فایل.', 'error')
  } finally {
    isUpdatingMetadata.value = false
  }
}

const copyFileUrl = async (url: string) => {
  try {
    await navigator.clipboard.writeText(url)
    copiedUrl.value = true
    notify('آدرس تصویر در کلیپ‌بورد کپی شد.', 'success')
    setTimeout(() => {
      copiedUrl.value = false
    }, 2500)
  } catch {
    notify('امکان کپی خودکار آدرس فراهم نشد.', 'error')
  }
}

const promptDelete = (item: MediaItem) => {
  mediaToDelete.value = item
  isConfirmDeleteDialogOpen.value = true
}

const confirmDeleteMedia = async () => {
  if (!mediaToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/media/${mediaToDelete.value.id}`)
    notify('فایل رسانه با موفقیت حذف شد.', 'success')
    isConfirmDeleteDialogOpen.value = false
    if (isDetailDialogOpen.value) isDetailDialogOpen.value = false
    await loadMedia()
  } catch (err: any) {
    const msg = err?.response?.data?.detail || 'امکان حذف این فایل وجود ندارد زیرا در بخش‌هایی از فروشگاه استفاده شده است.'
    notify(msg, 'error')
  } finally {
    isDeleting.value = false
  }
}

const formatSize = (bytes: number) => {
  if (bytes < 1024) return bytes + ' B'
  if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB'
  return (bytes / (1024 * 1024)).toFixed(1) + ' MB'
}

const formatDate = (dateStr: string) => {
  if (!dateStr) return '-'
  return new Date(dateStr).toLocaleDateString('fa-IR', {
    year: 'numeric',
    month: 'short',
    day: 'numeric'
  })
}
</script>

<template>
  <div class="media-library-manager" dir="rtl">
    <!-- Header Actions -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-folder-image</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">کتابخانه مرکزی رسانه (Media Library)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            مدیریت متمرکز تمامی تصاویر، بنرها، آیکون‌ها و اسناد سایت با کنترل امنیتی نوع فایل و جلوگیری از حذف رسانه‌های فعال.
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            prepend-icon="mdi-cloud-upload"
            class="rounded-xl px-5"
            @click="openUploadDialog('general')"
          >
            بارگذاری فایل جدید
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <!-- Filters Row -->
      <div class="d-flex flex-wrap align-center gap-3">
        <v-text-field
          v-model="search"
          prepend-inner-icon="mdi-magnify"
          placeholder="جستجوی نام، عنوان یا متن جایگزین..."
          density="compact"
          variant="outlined"
          hide-details
          clearable
          style="min-width: 280px;"
          class="bg-white"
        ></v-text-field>

        <v-select
          v-model="selectedFolder"
          :items="folderOptions"
          label="پوشه هدف"
          density="compact"
          variant="outlined"
          hide-details
          style="min-width: 180px;"
          class="bg-white"
        ></v-select>

        <v-select
          v-model="selectedType"
          :items="typeOptions"
          label="نوع رسانه"
          density="compact"
          variant="outlined"
          hide-details
          style="min-width: 170px;"
          class="bg-white"
        ></v-select>

        <v-spacer></v-spacer>

        <span class="text-caption text-slate-500">
          مجموع فایل‌ها: <strong>{{ totalCount }}</strong> مورد
        </span>
      </div>
    </v-card>

    <!-- Media Assets Grid -->
    <v-card class="rounded-2xl elevation-0 border pa-4 min-h-[420px]">
      <div v-if="isLoading" class="d-flex flex-column align-center justify-center py-20">
        <v-progress-circular indeterminate color="primary" size="48"></v-progress-circular>
        <span class="text-caption text-slate-500 mt-4">در حال دریافت فایل‌های رسانه...</span>
      </div>

      <div v-else-if="mediaItems.length === 0" class="text-center py-20 text-slate-400">
        <v-icon size="72" color="slate-300">mdi-image-multiple-outline</v-icon>
        <div class="text-subtitle-1 font-weight-bold text-slate-700 mt-3">رسانه‌ای یافت نشد</div>
        <p class="text-caption text-slate-400 mt-1 max-w-sm mx-auto">
          هیچ فایلی مطابق فیلترهای جاری پیدا نشد یا هنوز فایلی آپلود نشده است.
        </p>
        <v-btn
          color="primary"
          variant="tonal"
          prepend-icon="mdi-plus"
          class="mt-4 rounded-xl"
          @click="openUploadDialog('general')"
        >
          آپلود اولین تصویر
        </v-btn>
      </div>

      <div v-else class="media-grid">
        <div
          v-for="item in mediaItems"
          :key="item.id"
          class="media-card group"
          @click="openDetailDialog(item)"
        >
          <!-- Thumbnail -->
          <div class="media-card-thumb">
            <img
              v-if="item.contentType.startsWith('image/')"
              :src="resolveAssetUrl(item.fileUrl)"
              :alt="item.altText || item.fileName"
              loading="lazy"
              class="thumb-img"
            />
            <div v-else class="doc-icon-wrapper">
              <v-icon size="40" color="primary">mdi-file-document-outline</v-icon>
            </div>

            <!-- Quick Overlay -->
            <div class="media-overlay">
              <v-btn icon="mdi-eye" size="x-small" color="white" variant="flat" class="me-1"></v-btn>
              <v-btn
                icon="mdi-delete"
                size="x-small"
                color="error"
                variant="flat"
                @click.stop="promptDelete(item)"
              ></v-btn>
            </div>
          </div>

          <!-- Metadata -->
          <div class="media-card-body">
            <div class="media-title text-truncate" :title="item.title || item.fileName">
              {{ item.title || item.fileName }}
            </div>
            <div class="d-flex justify-between align-center text-caption text-slate-400 mt-1">
              <span class="folder-badge">{{ item.folder }}</span>
              <span>{{ formatSize(item.fileSize) }}</span>
            </div>
          </div>
        </div>
      </div>

      <!-- Pagination -->
      <div v-if="totalPages > 1" class="d-flex justify-center mt-8">
        <v-pagination
          v-model="pageNumber"
          :length="totalPages"
          rounded="circle"
          color="primary"
          @update:model-value="loadMedia"
        ></v-pagination>
      </div>
    </v-card>

    <!-- Upload Dialog -->
    <v-dialog v-model="isUploadDialogOpen" max-width="560" persistent>
      <v-card class="rounded-2xl overflow-hidden" dir="rtl">
        <!-- 1. Header and Close Button -->
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-cloud-upload</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold text-slate-800">
            بارگذاری فایل در کتابخانه رسانه
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn
            icon="mdi-close"
            variant="text"
            size="small"
            :disabled="isUploading"
            @click="isUploadDialogOpen = false"
          ></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <!-- Server Error Alert -->
          <v-alert
            v-if="uploadError"
            type="error"
            variant="tonal"
            closable
            class="mb-4 rounded-xl"
            @click:close="uploadError = null"
          >
            <div class="font-weight-medium">{{ uploadError }}</div>
            <div class="text-caption mt-1">می‌توانید فایل دیگری انتخاب کنید یا دوباره روی دکمه شروع بارگذاری کلیک نمایید.</div>
          </v-alert>

          <!-- 2. Dropzone -->
          <div
            class="fm-upload-dropzone mb-4"
            :class="{ 'fm-upload-dropzone--active': isDragOver }"
            @dragover="onDragOver"
            @dragleave="onDragLeave"
            @drop="onDrop"
            @click="fileInputRef?.click()"
          >
            <input
              ref="fileInputRef"
              type="file"
              accept=".jpg,.jpeg,.png,.webp,.avif,.svg,.pdf"
              class="d-none"
              @change="onFileSelect"
            />
            <v-icon size="44" color="primary" class="mb-2">mdi-tray-arrow-up</v-icon>
            <div class="font-weight-bold text-slate-700 text-sm">
              برای انتخاب فایل کلیک کنید یا فایل را اینجا بکشید و رها کنید
            </div>
            <div class="text-caption text-slate-400 mt-1">
              فرمت‌های مجاز: JPG, PNG, WebP, AVIF, SVG, PDF (حداکثر ۱۵ مگابایت)
            </div>
          </div>

          <!-- 3. Selected File Display -->
          <div v-if="selectedFile" class="fm-selected-file-card mb-4">
            <div
              v-if="filePreviewUrl"
              class="rounded-lg overflow-hidden border bg-slate-100 flex-shrink-0"
              style="width: 56px; height: 56px;"
            >
              <img :src="filePreviewUrl" alt="پیش‌نمایش" style="width: 100%; height: 100%; object-fit: cover;" />
            </div>
            <div
              v-else
              class="rounded-lg border bg-slate-100 d-flex align-center justify-center flex-shrink-0"
              style="width: 56px; height: 56px;"
            >
              <v-icon size="28" color="primary">mdi-file-document-outline</v-icon>
            </div>

            <div class="flex-grow-1 overflow-hidden" style="min-width: 0;">
              <div class="text-sm font-weight-bold text-slate-800 text-truncate" :title="selectedFile.name">
                {{ selectedFile.name }}
              </div>
              <div class="d-flex align-center gap-2 mt-1">
                <v-chip size="x-small" color="primary" variant="tonal" class="font-weight-bold">
                  {{ selectedFile.name.split('.').pop()?.toUpperCase() || 'FILE' }}
                </v-chip>
                <span class="text-caption text-slate-500 font-mono">
                  {{ formatSize(selectedFile.size) }}
                </span>
              </div>
            </div>

            <v-btn
              icon="mdi-close"
              size="x-small"
              variant="text"
              color="error"
              :disabled="isUploading"
              title="حذف فایل انتخاب شده"
              @click.stop="clearSelectedFile"
            ></v-btn>
          </div>

          <!-- 4. Media Category / Folder -->
          <div class="mb-3">
            <v-select
              v-model="uploadForm.folder"
              :items="folderOptions.filter(f => f.value !== 'all')"
              label="پوشه دسته‌بندی رسانه *"
              variant="outlined"
              density="comfortable"
              hide-details="auto"
              :disabled="isUploading"
            ></v-select>
          </div>

          <!-- 5. Media Title -->
          <div class="mb-3">
            <v-text-field
              v-model="uploadForm.title"
              label="عنوان رسانه"
              placeholder="مثلاً: بنر تخفیف یلدا"
              variant="outlined"
              density="comfortable"
              hide-details="auto"
              :disabled="isUploading"
            ></v-text-field>
          </div>

          <!-- 6. Alt Text -->
          <div class="mb-2">
            <v-text-field
              v-model="uploadForm.altText"
              label="متن جایگزین (Alt Text سئو)"
              placeholder="توضیح کوتاه تصویر برای سئو و دسترس‌پذیری"
              hint="برای موتورهای جستجو و بهبود دسترس‌پذیری تصاویر توصیه می‌شود"
              persistent-hint
              variant="outlined"
              density="comfortable"
              :disabled="isUploading"
            ></v-text-field>
          </div>
        </v-card-text>

        <!-- 7. Action Buttons -->
        <v-card-actions class="pa-4 bg-slate-50 d-flex flex-wrap justify-end gap-2 border-t">
          <v-btn
            variant="outlined"
            color="secondary"
            :disabled="isUploading"
            class="px-5 rounded-lg"
            @click="isUploadDialogOpen = false"
          >
            انصراف
          </v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isUploading"
            :disabled="isUploading || !selectedFile"
            prepend-icon="mdi-cloud-upload"
            class="px-6 rounded-lg font-weight-bold"
            @click="submitUpload"
          >
            {{ isUploading ? 'در حال بارگذاری...' : 'شروع بارگذاری' }}
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Detail & Inspect Dialog -->
    <v-dialog v-model="isDetailDialogOpen" max-width="850">
      <v-card v-if="currentMedia" class="rounded-2xl overflow-hidden" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-1 font-weight-bold text-slate-800">
            جزئیات و مشخصات رسانه
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isDetailDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <v-row>
            <!-- Preview Column -->
            <v-col cols="12" md="6">
              <div class="rounded-2xl border bg-slate-100 overflow-hidden d-flex align-center justify-center p-2 min-h-[260px] max-h-[340px]">
                <img
                  v-if="currentMedia.contentType.startsWith('image/')"
                  :src="resolveAssetUrl(currentMedia.fileUrl)"
                  :alt="currentMedia.altText || currentMedia.fileName"
                  class="max-w-full max-h-[300px] object-contain rounded-xl"
                />
                <v-icon v-else size="80" color="primary">mdi-file-document</v-icon>
              </div>

              <!-- URL & Copy Box -->
              <div class="mt-4 pa-3 bg-slate-50 rounded-xl border d-flex align-center gap-2">
                <v-text-field
                  :model-value="currentMedia.fileUrl"
                  readonly
                  density="compact"
                  variant="plain"
                  hide-details
                  class="text-caption text-slate-600 font-mono"
                  dir="ltr"
                ></v-text-field>
                <v-btn
                  size="small"
                  :color="copiedUrl ? 'success' : 'primary'"
                  variant="tonal"
                  prepend-icon="mdi-content-copy"
                  @click="copyFileUrl(currentMedia.fileUrl)"
                >
                  {{ copiedUrl ? 'کپی شد!' : 'کپی آدرس' }}
                </v-btn>
              </div>
            </v-col>

            <!-- Metadata & Edit Column -->
            <v-col cols="12" md="6">
              <div class="space-y-4">
                <v-text-field
                  v-model="currentMedia.title"
                  label="عنوان رسانه"
                  variant="outlined"
                  density="compact"
                ></v-text-field>

                <v-text-field
                  v-model="currentMedia.altText"
                  label="متن جایگزین (Alt Text)"
                  variant="outlined"
                  density="compact"
                  hint="برای موتورهای جستجو و دسترس‌پذیری ضروری است"
                  persistent-hint
                ></v-text-field>

                <div class="bg-slate-50 p-4 rounded-xl border space-y-2 text-caption text-slate-600">
                  <div class="d-flex justify-between">
                    <span>نام فایل اصلی:</span>
                    <strong class="font-mono text-slate-800" dir="ltr">{{ currentMedia.fileName }}</strong>
                  </div>
                  <div class="d-flex justify-between">
                    <span>پوشه ذخیره:</span>
                    <strong class="text-slate-800">{{ currentMedia.folder }}</strong>
                  </div>
                  <div class="d-flex justify-between">
                    <span>نوع محتوا:</span>
                    <strong class="font-mono text-slate-800" dir="ltr">{{ currentMedia.contentType }}</strong>
                  </div>
                  <div class="d-flex justify-between">
                    <span>حجم فایل:</span>
                    <strong class="text-slate-800">{{ formatSize(currentMedia.fileSize) }}</strong>
                  </div>
                  <div class="d-flex justify-between">
                    <span>تاریخ بارگذاری:</span>
                    <strong class="text-slate-800">{{ formatDate(currentMedia.createdAtUtc) }}</strong>
                  </div>
                </div>

                <!-- Usage References Box -->
                <div class="border rounded-xl p-3 bg-white">
                  <div class="d-flex align-center justify-between mb-2">
                    <span class="text-caption font-weight-bold text-slate-700">ردیابی ارجاعات در فروشگاه</span>
                    <v-progress-circular v-if="isLoadingUsage" indeterminate size="16" color="primary"></v-progress-circular>
                    <v-chip
                      v-else
                      size="x-small"
                      :color="usageReport && usageReport.totalUsages > 0 ? 'warning' : 'success'"
                      class="font-weight-bold"
                    >
                      {{ usageReport ? usageReport.totalUsages + ' مورد استفاده' : 'در حال بررسی...' }}
                    </v-chip>
                  </div>

                  <div v-if="usageReport && usageReport.usages.length > 0" class="space-y-1 max-h-28 overflow-y-auto">
                    <div
                      v-for="(u, idx) in usageReport.usages"
                      :key="idx"
                      class="text-[11px] pa-1.5 rounded-lg bg-amber-50 text-amber-900 border border-amber-200 d-flex justify-between"
                    >
                      <span>{{ u.type }}: {{ u.title }}</span>
                      <span class="text-amber-700">فعال</span>
                    </div>
                  </div>
                  <div v-else-if="usageReport" class="text-[11px] text-slate-400">
                    این رسانه در هیچ صفحه‌ای ارجاع فعال ندارد (حذف ایمن مجاز است).
                  </div>
                </div>
              </div>
            </v-col>
          </v-row>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-between border-t">
          <v-btn
            color="error"
            variant="text"
            prepend-icon="mdi-delete"
            @click="promptDelete(currentMedia)"
          >
            حذف رسانه
          </v-btn>

          <div class="d-flex gap-2">
            <v-btn variant="outlined" color="secondary" @click="isDetailDialogOpen = false">بستن</v-btn>
            <v-btn
              color="primary"
              variant="flat"
              :loading="isUpdatingMetadata"
              prepend-icon="mdi-content-save"
              @click="saveMetadata"
            >
              ذخیره تغییرات
            </v-btn>
          </div>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Confirm Delete Dialog -->
    <ConfirmDialog
      v-model="isConfirmDeleteDialogOpen"
      title="حذف فایل رسانه"
      :message="`آیا از حذف رسانه «${mediaToDelete?.title || mediaToDelete?.fileName}» اطمینان دارید؟ اگر این فایل در جایی استفاده شده باشد، سامانه مانع حذف آن خواهد شد.`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDeleteMedia"
    />
  </div>
</template>

<style scoped>
.media-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(170px, 1fr));
  gap: 16px;
}

.media-card {
  border: 1px solid var(--fm-color-slate-200);
  border-radius: 16px;
  overflow: hidden;
  background: white;
  cursor: pointer;
  transition: all 0.25s ease;
  display: flex;
  flex-direction: column;
}

.media-card:hover {
  border-color: var(--fm-color-primary);
  transform: translateY(-3px);
  box-shadow: 0 8px 20px rgba(0, 0, 0, 0.08);
}

.media-card-thumb {
  position: relative;
  aspect-ratio: 4 / 3;
  background: var(--fm-color-slate-100);
  overflow: hidden;
  display: flex;
  align-items: center;
  justify-content: center;
}

.thumb-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.doc-icon-wrapper {
  display: flex;
  align-items: center;
  justify-content: center;
}

.media-overlay {
  position: absolute;
  inset: 0;
  background: rgba(15, 23, 42, 0.4);
  backdrop-filter: blur(2px);
  display: flex;
  align-items: center;
  justify-content: center;
  opacity: 0;
  transition: opacity 0.2s ease;
}

.media-card:hover .media-overlay {
  opacity: 1;
}

.media-card-body {
  padding: 10px 12px;
}

.media-title {
  font-size: 12px;
  font-weight: 700;
  color: var(--fm-color-slate-800);
}

.folder-badge {
  background: var(--fm-color-slate-100);
  color: var(--fm-color-slate-600);
  padding: 1px 6px;
  border-radius: 6px;
  font-size: 10px;
}
</style>
