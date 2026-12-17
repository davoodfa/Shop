<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { api, notify, resolveAssetUrl } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'
import MediaPickerModal from '@/views/cms/components/MediaPickerModal.vue'

interface BrandItem {
  id: string
  name: string
  slug: string
  description?: string
  logoUrl?: string
  websiteUrl?: string
  isActive: boolean
  productsCount?: number
}

const brands = ref<BrandItem[]>([])
const isLoading = ref(false)
const search = ref('')
const showDialog = ref(false)
const showDeleteConfirm = ref(false)
const selectedBrand = ref<BrandItem | null>(null)
const isSaving = ref(false)
const isDeleting = ref(false)
const isMediaPickerOpen = ref(false)
const isUploadingLogo = ref(false)
const logoFileInputRef = ref<HTMLInputElement | null>(null)

const form = ref({
  id: '',
  name: '',
  slug: '',
  description: '',
  logoUrl: '',
  websiteUrl: '',
  isActive: true
})

const breadcrumbs = [
  { title: 'داشبورد', to: '/dashboard' },
  { title: 'برندها', disabled: true }
]

const loadData = async () => {
  isLoading.value = true
  try {
    const data = await api.get<BrandItem[]>('/api/v1/admin/brands')
    brands.value = data || []
  } catch (err: any) {
    brands.value = []
    notify(err.message || 'خطا در بارگذاری برندها', 'error')
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const filteredBrands = computed(() => {
  if (!search.value.trim()) return brands.value
  const q = search.value.trim().toLowerCase()
  return brands.value.filter(
    (b) => b.name.toLowerCase().includes(q) || b.slug.toLowerCase().includes(q)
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
    .replace(/^-|-$/g, '') || `brand-${Date.now().toString().slice(-4)}`
}

const onNameBlur = () => {
  if (!form.value.slug) {
    generateSlug()
  }
}

const openCreate = () => {
  form.value = {
    id: '',
    name: '',
    slug: '',
    description: '',
    logoUrl: '',
    websiteUrl: '',
    isActive: true
  }
  showDialog.value = true
}

const openEdit = (b: BrandItem) => {
  form.value = {
    id: b.id,
    name: b.name,
    slug: b.slug,
    description: b.description || '',
    logoUrl: b.logoUrl || '',
    websiteUrl: b.websiteUrl || '',
    isActive: b.isActive
  }
  showDialog.value = true
}

const triggerLogoUpload = () => {
  logoFileInputRef.value?.click()
}

const onLogoFileChange = async (event: Event) => {
  const target = event.target as HTMLInputElement
  if (!target.files || target.files.length === 0) return
  const file = target.files[0]

  isUploadingLogo.value = true
  try {
    const formData = new FormData()
    formData.append('file', file)
    formData.append('folder', 'brands')

    const uploaded = await api.post<{ fileUrl?: string; url?: string }>('/api/v1/admin/media/upload', formData)
    const uploadedUrl = uploaded?.fileUrl || uploaded?.url || ''
    if (uploadedUrl) {
      form.value.logoUrl = uploadedUrl
      notify('لوگوی برند با موفقیت بارگذاری شد.', 'success')
    }
  } catch (err: any) {
    notify(err?.message || 'خطا در بارگذاری لوگو. لطفاً فرمت و حجم مجاز را بررسی کنید.', 'error')
  } finally {
    isUploadingLogo.value = false
    if (target) target.value = ''
  }
}

const onMediaSelected = (item: { url: string }) => {
  form.value.logoUrl = item.url
  notify('لوگو از کتابخانه رسانه انتخاب شد.', 'success')
}

const removeLogo = () => {
  form.value.logoUrl = ''
}

const handleSave = async () => {
  if (!form.value.name.trim()) {
    notify('نام برند الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name: form.value.name.trim(),
      slug: (form.value.slug || form.value.name).trim().toLowerCase().replace(/[\s\u200c]+/g, '-'),
      description: form.value.description?.trim() || null,
      logoUrl: form.value.logoUrl?.trim() || null,
      websiteUrl: form.value.websiteUrl?.trim() || null,
      isActive: form.value.isActive
    }

    if (!form.value.id) {
      await api.post('/api/v1/admin/brands', payload)
      notify('برند با موفقیت ایجاد گردید.', 'success')
    } else {
      await api.put(`/api/v1/admin/brands/${form.value.id}`, payload)
      notify('اطلاعات برند با موفقیت به‌روزرسانی شد.', 'success')
    }
    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره برند', 'error')
  } finally {
    isSaving.value = false
  }
}

const confirmDelete = (b: BrandItem) => {
  selectedBrand.value = b
  showDeleteConfirm.value = true
}

const handleDelete = async () => {
  if (!selectedBrand.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/brands/${selectedBrand.value.id}`)
    notify('برند با موفقیت حذف گردید.', 'success')
    showDeleteConfirm.value = false
    selectedBrand.value = null
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف برند', 'error')
  } finally {
    isDeleting.value = false
  }
}

const formatPersianNumber = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="brands-page">
    <!-- Hidden File Input for Logo Upload -->
    <input
      ref="logoFileInputRef"
      type="file"
      accept="image/png,image/jpeg,image/webp,image/svg+xml"
      class="d-none"
      @change="onLogoFileChange"
    />

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب لوگوی برند از کتابخانه رسانه"
      @select="onMediaSelected"
    />

    <!-- Header -->
    <AdminPageHeader
      title="مدیریت برندها و تولیدکنندگان"
      description="ثبت و سازماندهی تأمین‌کنندگان و نشان‌های تجاری کالاهای فروشگاه"
      :breadcrumbs="breadcrumbs"
      :badge-text="brands.length"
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
          @click="openCreate"
        >
          افزودن برند جدید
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
            placeholder="جستجوی نام یا اسلاگ برند..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            rounded="lg"
          ></v-text-field>
        </v-col>
        <v-col cols="12" sm="6" md="8" class="text-start text-sm-end text-caption text-slate-500">
          نمایش <strong>{{ formatPersianNumber(filteredBrands.length) }}</strong> برند
        </v-col>
      </v-row>
    </div>

    <!-- Data Table -->
    <div class="fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th style="width: 70px;">لوگو</th>
            <th class="text-right">نام تجاری برند</th>
            <th class="text-right" style="width: 180px;">اسلاگ URL</th>
            <th class="text-right" style="width: 220px;">وب‌سایت رسمی</th>
            <th class="text-center" style="width: 120px;">وضعیت</th>
            <th class="text-center" style="width: 120px;">عملیات</th>
          </tr>
        </thead>

        <!-- Loading -->
        <tbody v-if="isLoading">
          <tr>
            <td colspan="6" class="pa-0">
              <LoadingSkeleton :rows="5" />
            </td>
          </tr>
        </tbody>

        <!-- Empty -->
        <tbody v-else-if="filteredBrands.length === 0">
          <tr>
            <td colspan="6" class="pa-0">
              <EmptyState
                title="برندی یافت نشد"
                description="می‌توانید عبارت جستجو را ویرایش کنید یا برند جدیدی ثبت نمایید."
                action-text="تعریف اولین برند"
                @action="openCreate"
              />
            </td>
          </tr>
        </tbody>

        <!-- Rows -->
        <tbody v-else>
          <tr v-for="b in filteredBrands" :key="b.id">
            <!-- Logo -->
            <td>
              <div class="fm-thumbnail">
                <img
                  v-if="b.logoUrl"
                  :src="resolveAssetUrl(b.logoUrl)"
                  :alt="b.name"
                  loading="lazy"
                  @error="(e) => ((e.target as HTMLImageElement).style.display = 'none')"
                />
                <v-icon v-else icon="mdi-tag-outline" size="20" color="primary"></v-icon>
              </div>
            </td>

            <!-- Name -->
            <td>
              <div class="d-flex flex-column">
                <span class="font-weight-bold text-slate-800">{{ b.name }}</span>
                <span v-if="b.description" class="text-caption text-slate-500 text-truncate" style="max-width: 320px;">
                  {{ b.description }}
                </span>
              </div>
            </td>

            <!-- Slug -->
            <td>
              <span class="code-ltr text-caption font-mono text-slate-500">
                /{{ b.slug }}
              </span>
            </td>

            <!-- Website -->
            <td>
              <a
                v-if="b.websiteUrl"
                :href="b.websiteUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-caption text-primary text-decoration-none d-flex align-center gap-1 force-ltr"
              >
                <v-icon icon="mdi-open-in-new" size="12"></v-icon>
                {{ b.websiteUrl.replace(/^https?:\/\//, '') }}
              </a>
              <span v-else class="text-slate-400 text-caption">—</span>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip size="small" :color="b.isActive ? 'success' : 'grey'" variant="tonal" class="font-weight-bold">
                {{ b.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn
                  icon="mdi-pencil-outline"
                  size="small"
                  variant="text"
                  color="primary"
                  title="ویرایش"
                  @click="openEdit(b)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete-outline"
                  size="small"
                  variant="text"
                  color="error"
                  title="حذف"
                  @click="confirmDelete(b)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Create/Edit Modal -->
    <v-dialog v-model="showDialog" max-width="540">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>{{ form.id ? 'ویرایش اطلاعات برند' : 'تعریف برند جدید' }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSave">
            <v-text-field
              v-model="form.name"
              label="نام برند *"
              placeholder="مثال: کاله یا میهن"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              required
              @blur="onNameBlur"
            ></v-text-field>

            <v-text-field
              v-model="form.slug"
              label="اسلاگ اینترنتی (Slug) *"
              placeholder="kalleh"
              variant="outlined"
              density="comfortable"
              class="force-ltr mb-3"
              required
            >
              <template #append-inner>
                <v-btn icon="mdi-auto-fix" variant="text" size="small" title="تولید خودکار" @click="generateSlug"></v-btn>
              </template>
            </v-text-field>

            <!-- Logo Management Section -->
            <div class="brand-logo-card my-3 pa-4 rounded-xl border bg-slate-50">
              <div class="d-flex align-center justify-space-between mb-3">
                <span class="text-subtitle-2 font-weight-bold text-slate-800 d-flex align-center gap-1">
                  <v-icon size="18" color="primary">mdi-image-outline</v-icon>
                  لوگو یا آیکون برند (اختیاری)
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
                    :loading="isUploadingLogo"
                    @click="triggerLogoUpload"
                  >
                    آپلود لوگو
                  </v-btn>
                </div>
              </div>

              <!-- When Logo Exists -->
              <div v-if="form.logoUrl" class="d-flex align-center gap-3 bg-white pa-3 rounded-lg border">
                <div class="logo-preview-box">
                  <img
                    :src="resolveAssetUrl(form.logoUrl)"
                    alt="پیش‌نمایش لوگوی برند"
                    class="logo-preview-img"
                    @error="(e) => ((e.target as HTMLImageElement).src = '')"
                  />
                </div>
                <div class="flex-grow-1 overflow-hidden">
                  <div class="text-caption font-mono text-slate-700 text-truncate dir-ltr" :title="form.logoUrl">
                    {{ form.logoUrl }}
                  </div>
                  <div class="text-caption text-slate-400 mt-1">
                    پیش‌نمایش لوگوی انتخاب‌شده برای نمایش در لیست برندها و صفحات فروشگاه
                  </div>
                </div>
                <v-btn
                  icon="mdi-delete-outline"
                  size="small"
                  color="error"
                  variant="text"
                  title="حذف لوگو"
                  @click="removeLogo"
                ></v-btn>
              </div>

              <!-- When No Logo is Selected -->
              <div
                v-else
                class="brand-dropzone text-center pa-4 rounded-lg border border-dashed bg-white cursor-pointer"
                @click="triggerLogoUpload"
              >
                <v-icon size="32" color="slate-400" class="mb-1">mdi-image-plus-outline</v-icon>
                <div class="text-caption font-weight-bold text-slate-700">کلیک برای انتخاب و آپلود مستقیم لوگو</div>
                <div class="text-caption text-slate-400 mt-1">یا از دکمه «کتابخانه رسانه» لوگوی مورد نظر را انتخاب کنید.</div>
              </div>

              <!-- Manual URL Input -->
              <div class="mt-3">
                <v-text-field
                  v-model="form.logoUrl"
                  density="compact"
                  variant="outlined"
                  label="آدرس لوگو یا آیکون (URL)"
                  placeholder="/uploads/brands/sample.svg"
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

            <v-text-field
              v-model="form.websiteUrl"
              label="آدرس وب‌سایت رسمی (اختیاری)"
              placeholder="https://brand.com"
              variant="outlined"
              density="comfortable"
              class="force-ltr mb-3"
            ></v-text-field>

            <v-textarea
              v-model="form.description"
              label="توضیحات برند"
              placeholder="شرح کوتاه درباره سابقه و تولیدات برند..."
              rows="2"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-textarea>

            <v-switch
              v-model="form.isActive"
              label="برند فعال است و در فیلترها نمایش داده شود"
              color="primary"
              hide-details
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

    <!-- Delete Confirm -->
    <ConfirmDialog
      v-model="showDeleteConfirm"
      title="حذف برند تجاری"
      :message="selectedBrand ? `آیا از حذف برند «${selectedBrand.name}» اطمینان دارید؟` : ''"
      sub-message="کالاهایی که این برند به آن‌ها اختصاص داده شده بود بدون برند خواهند شد."
      confirm-text="بله، حذف شود"
      cancel-text="انصراف"
      :danger="true"
      :loading="isDeleting"
      @confirm="handleDelete"
    />
  </div>
</template>

<style scoped>
.brands-page {
  animation: fadeIn 0.2s ease-in-out;
}

.logo-preview-box {
  width: 60px;
  height: 60px;
  border-radius: 8px;
  background: var(--fm-color-slate-100, #f1f5f9);
  border: 1px solid var(--fm-color-slate-200, #e2e8f0);
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  padding: 4px;
  flex-shrink: 0;
}

.logo-preview-img {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.brand-dropzone {
  border-color: var(--fm-color-slate-300, #cbd5e1) !important;
  transition: all 0.2s ease;
}

.brand-dropzone:hover {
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
