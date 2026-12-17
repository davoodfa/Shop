<script setup lang="ts">
import { ref, watch, onMounted } from 'vue'
import { api, notify, resolveAssetUrl } from '@/services/api'

const props = defineProps<{
  modelValue: boolean
  title?: string
  currentUrl?: string
}>()

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void
  (e: 'select', item: { url: string; altText?: string; title?: string }): void
}>()

interface MediaItem {
  id: string
  fileName: string
  fileUrl: string
  contentType: string
  fileSize: number
  width?: number
  height?: number
  altText?: string
  title?: string
  folder: string
  createdAtUtc: string
}

interface PagedList<T> {
  items: T[]
  totalCount: number
  pageNumber: number
  pageSize: number
  totalPages: number
}

const mediaItems = ref<MediaItem[]>([])
const isLoading = ref(false)
const search = ref('')
const selectedFolder = ref('all')
const pageNumber = ref(1)
const totalPages = ref(1)
const selectedItem = ref<MediaItem | null>(null)

// Upload state
const isUploading = ref(false)
const uploadFolder = ref('general')
const uploadFileInput = ref<HTMLInputElement | null>(null)

const folderOptions = [
  { title: 'همه پوشه‌ها', value: 'all' },
  { title: 'عمومی (General)', value: 'general' },
  { title: 'بنرها (Banners)', value: 'banners' },
  { title: 'مقالات (Articles)', value: 'articles' },
  { title: 'محصولات (Products)', value: 'products' },
  { title: 'دسته‌بندی‌ها (Categories)', value: 'categories' },
  { title: 'برندها (Brands)', value: 'brands' }
]

const loadMedia = async () => {
  isLoading.value = true
  try {
    const params: Record<string, any> = {
      pageNumber: pageNumber.value,
      pageSize: 18,
      type: 'image',
      sortBy: 'newest'
    }
    if (search.value.trim()) params.search = search.value.trim()
    if (selectedFolder.value && selectedFolder.value !== 'all') params.folder = selectedFolder.value

    const res = await api.get<PagedList<MediaItem>>('/api/v1/admin/media', params)
    if (res) {
      mediaItems.value = res.items || []
      totalPages.value = res.totalPages || 1
    }
  } catch {
    mediaItems.value = []
  } finally {
    isLoading.value = false
  }
}

watch(() => props.modelValue, (newVal) => {
  if (newVal) {
    selectedItem.value = null
    loadMedia()
  }
})

watch([search, selectedFolder], () => {
  pageNumber.value = 1
  loadMedia()
})

const handleFileUpload = async (event: Event) => {
  const target = event.target as HTMLInputElement
  if (!target.files || target.files.length === 0) return

  const file = target.files[0]
  const formData = new FormData()
  formData.append('file', file)
  formData.append('folder', uploadFolder.value)

  isUploading.value = true
  try {
    const uploaded = await api.post<MediaItem>('/api/v1/admin/media/upload', formData)
    notify('فایل با موفقیت بارگذاری شد.', 'success')
    await loadMedia()
    if (uploaded) {
      selectedItem.value = uploaded
    }
  } catch (err: any) {
    notify(err?.message || 'خطا در بارگذاری فایل. لطفاً فرمت و حجم مجاز را بررسی کنید.', 'error')
  } finally {
    isUploading.value = false
    if (target) target.value = ''
  }
}

const triggerFileInput = (folder = 'general') => {
  uploadFolder.value = folder
  uploadFileInput.value?.click()
}

const confirmSelection = () => {
  if (!selectedItem.value) return
  emit('select', {
    url: selectedItem.value.fileUrl,
    altText: selectedItem.value.altText || selectedItem.value.title || selectedItem.value.fileName,
    title: selectedItem.value.title || selectedItem.value.fileName
  })
  emit('update:modelValue', false)
}

const formatSize = (bytes: number) => {
  if (bytes < 1024) return bytes + ' B'
  if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB'
  return (bytes / (1024 * 1024)).toFixed(1) + ' MB'
}
</script>

<template>
  <v-dialog
    :model-value="modelValue"
    max-width="950"
    scrollable
    @update:model-value="emit('update:modelValue', $event)"
  >
    <v-card class="rounded-2xl overflow-hidden fm-media-picker-card" dir="rtl">
      <!-- Header -->
      <v-toolbar color="surface" density="compact" class="px-4 border-b">
        <v-icon color="primary" class="me-2">mdi-image-multiple-outline</v-icon>
        <v-toolbar-title class="text-subtitle-1 font-weight-bold text-slate-800">
          {{ title || 'انتخاب تصویر از کتابخانه رسانه' }}
        </v-toolbar-title>
        <v-spacer></v-spacer>

        <!-- Hidden File Input -->
        <input
          ref="uploadFileInput"
          type="file"
          accept="image/png,image/jpeg,image/webp,image/svg+xml"
          class="d-none"
          @change="handleFileUpload"
        />

        <v-btn
          color="primary"
          variant="flat"
          size="small"
          prepend-icon="mdi-cloud-upload-outline"
          :loading="isUploading"
          @click="triggerFileInput('general')"
        >
          آپلود تصویر جدید
        </v-btn>

        <v-btn icon="mdi-close" variant="text" size="small" class="ms-2" @click="emit('update:modelValue', false)"></v-btn>
      </v-toolbar>

      <!-- Filter Bar -->
      <div class="pa-4 bg-slate-50 border-b d-flex flex-wrap align-center gap-3">
        <v-text-field
          v-model="search"
          density="compact"
          variant="outlined"
          placeholder="جستجو بر اساس نام یا عنوان تصویر..."
          prepend-inner-icon="mdi-magnify"
          hide-details
          clearable
          style="max-width: 320px;"
          class="bg-white"
        ></v-text-field>

        <v-select
          v-model="selectedFolder"
          :items="folderOptions"
          density="compact"
          variant="outlined"
          label="پوشه رسانه"
          hide-details
          style="max-width: 200px;"
          class="bg-white"
        ></v-select>

        <v-spacer></v-spacer>

        <div v-if="selectedItem" class="text-caption text-primary font-weight-bold d-flex align-center gap-2">
          <span>یک تصویر انتخاب شده است: {{ selectedItem.fileName }}</span>
        </div>
      </div>

      <!-- Media Content Grid -->
      <v-card-text class="pa-4" style="min-height: 400px; max-height: 520px;">
        <div v-if="isLoading" class="d-flex flex-column align-center justify-center py-16">
          <v-progress-circular indeterminate color="primary" size="44"></v-progress-circular>
          <span class="text-caption text-slate-500 mt-3">در حال بارگذاری تصاویر کتابخانه...</span>
        </div>

        <div v-else-if="mediaItems.length === 0" class="text-center py-16 text-slate-400">
          <v-icon size="64" color="slate-300">mdi-image-off-outline</v-icon>
          <div class="text-subtitle-2 font-weight-bold mt-3 text-slate-600">تصویری یافت نشد</div>
          <div class="text-caption text-slate-400 mt-1">می‌توانید با دکمه «آپلود تصویر جدید» اولین تصویر را اضافه کنید.</div>
        </div>

        <div v-else class="grid-media-picker">
          <div
            v-for="item in mediaItems"
            :key="item.id"
            class="media-picker-item"
            :class="{ 'media-picker-item--active': selectedItem?.id === item.id }"
            @click="selectedItem = item"
          >
            <div class="thumbnail-wrapper">
              <img
                :src="resolveAssetUrl(item.fileUrl)"
                :alt="item.altText || item.fileName"
                loading="lazy"
                class="media-thumbnail"
              />
              <div v-if="selectedItem?.id === item.id" class="selection-check">
                <v-icon color="white" size="18">mdi-check-bold</v-icon>
              </div>
            </div>
            <div class="item-meta">
              <div class="item-title text-truncate" :title="item.title || item.fileName">
                {{ item.title || item.fileName }}
              </div>
              <div class="d-flex justify-between text-caption text-slate-400">
                <span>{{ item.folder }}</span>
                <span>{{ formatSize(item.fileSize) }}</span>
              </div>
            </div>
          </div>
        </div>
      </v-card-text>

      <!-- Footer Actions -->
      <v-divider></v-divider>
      <v-card-actions class="pa-4 bg-slate-50 d-flex justify-between align-center">
        <!-- Pagination -->
        <v-pagination
          v-if="totalPages > 1"
          v-model="pageNumber"
          :length="totalPages"
          density="compact"
          total-visible="5"
          color="primary"
          @update:model-value="loadMedia"
        ></v-pagination>
        <div v-else></div>

        <div class="d-flex gap-2">
          <v-btn variant="outlined" color="secondary" @click="emit('update:modelValue', false)">
            انصراف
          </v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :disabled="!selectedItem"
            prepend-icon="mdi-check"
            @click="confirmSelection"
          >
            انتخاب این تصویر
          </v-btn>
        </div>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.grid-media-picker {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
  gap: 12px;
}

.media-picker-item {
  border: 2px solid var(--fm-color-slate-200);
  border-radius: 12px;
  overflow: hidden;
  background: white;
  cursor: pointer;
  transition: all 0.2s ease;
  display: flex;
  flex-direction: column;
}

.media-picker-item:hover {
  border-color: var(--fm-color-primary-light);
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.06);
}

.media-picker-item--active {
  border-color: var(--fm-color-primary) !important;
  box-shadow: 0 0 0 2px rgba(22, 163, 74, 0.25) !important;
}

.thumbnail-wrapper {
  position: relative;
  aspect-ratio: 1 / 1;
  background: var(--fm-color-slate-100);
  overflow: hidden;
  display: flex;
  align-items: center;
  justify-content: center;
}

.media-thumbnail {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.selection-check {
  position: absolute;
  top: 6px;
  right: 6px;
  width: 24px;
  height: 24px;
  background: var(--fm-color-primary);
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 2px 4px rgba(0,0,0,0.2);
}

.item-meta {
  padding: 6px 8px;
  font-size: 11px;
}

.item-title {
  font-weight: 600;
  color: var(--fm-color-slate-800);
}
</style>
