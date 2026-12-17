<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { useDisplay } from 'vuetify'
import { api, notify, resolveAssetUrl } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

const { smAndDown } = useDisplay()
const storeSettingsStore = useStoreSettingsStore()

interface AdminArticle {
  id: string
  title: string
  slug: string
  summary: string
  content?: string
  featuredImageUrl?: string
  imageAlt?: string
  category: string
  tags?: string
  author: string
  readingTimeMinutes: number
  status: number // 0: Draft, 1: Published, 2: Scheduled, 3: Archived
  publishedAtUtc?: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  language: string
  viewCount: number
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

// State
const articles = ref<AdminArticle[]>([])
const isLoading = ref(false)
const totalCount = ref(0)
const pageNumber = ref(1)
const pageSize = ref(10)
const totalPages = ref(1)

// Filters
const search = ref('')
const selectedCategory = ref<string | null>(null)
const selectedStatus = ref<number | null>(null)
const sortBy = ref('newest')
const selectedLang = ref('fa')

const categories = ref<string[]>([
  'خواربار و غلات',
  'آبزیان و سلامت',
  'ترفندهای خانه',
  'تغذیه سالم',
  'میوه و سبزیجات',
  'لبنیات و پروتئین',
  'سبک زندگی'
])

const statusOptions = [
  { title: 'همه وضعیت‌ها', value: null },
  { title: 'پیش‌نویس (Draft)', value: 0 },
  { title: 'منتشر شده (Published)', value: 1 },
  { title: 'زمان‌بندی شده (Scheduled)', value: 2 },
  { title: 'بایگانی شده (Archived)', value: 3 }
]

const sortOptions = [
  { title: 'جدیدترین', value: 'newest' },
  { title: 'قدیمی‌ترین', value: 'oldest' },
  { title: 'پربازدیدترین', value: 'views' },
  { title: 'عنوان (الفبا)', value: 'title' }
]

// Fetch Articles
const loadArticles = async () => {
  isLoading.value = true
  try {
    const params: Record<string, any> = {
      lang: selectedLang.value,
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      sortBy: sortBy.value
    }
    if (search.value.trim()) params.search = search.value.trim()
    if (selectedCategory.value) params.category = selectedCategory.value
    if (selectedStatus.value !== null && selectedStatus.value !== undefined) params.status = selectedStatus.value

    const res = await api.get<PagedList<AdminArticle>>('/api/v1/admin/cms/articles', params)
    if (res) {
      articles.value = res.items || []
      totalCount.value = res.totalCount || 0
      totalPages.value = res.totalPages || 1
    } else {
      articles.value = []
      totalCount.value = 0
    }
  } catch (err: any) {
    notify(err?.message || 'خطا در بارگذاری فهرست مقالات', 'error')
    articles.value = []
  } finally {
    isLoading.value = false
  }
}

// Watch filters to reload
let debounceTimer: any = null
watch(search, () => {
  clearTimeout(debounceTimer)
  debounceTimer = setTimeout(() => {
    pageNumber.value = 1
    loadArticles()
  }, 350)
})

watch([selectedCategory, selectedStatus, sortBy, selectedLang], () => {
  pageNumber.value = 1
  loadArticles()
})

// Dialog Form
const isDialogOpen = ref(false)
const isSaving = ref(false)
const editorTab = ref<'edit' | 'preview'>('edit')
const activeFormTab = ref('content')

const form = ref({
  id: '',
  title: '',
  slug: '',
  summary: '',
  content: '',
  featuredImageUrl: '',
  imageAlt: '',
  category: 'خواربار و غلات',
  tags: '',
  author: `تحریریه ${storeSettingsStore.storeName}`,
  readingTimeMinutes: 5,
  status: 1, // Default to Published
  publishedAtUtc: '',
  metaTitle: '',
  metaDescription: '',
  canonicalUrl: '',
  language: 'fa'
})

const fileInputRef = ref<HTMLInputElement | null>(null)
const isUploadingImage = ref(false)

const openCreate = () => {
  form.value = {
    id: '',
    title: '',
    slug: '',
    summary: '',
    content: '<h2>مقدمه</h2>\n<p>متن مقدمه مقاله را اینجا بنویسید...</p>\n\n<h3>نکات کلیدی</h3>\n<ul>\n  <li>نکته اول</li>\n  <li>نکته دوم</li>\n</ul>',
    featuredImageUrl: '',
    imageAlt: '',
    category: selectedCategory.value || 'خواربار و غلات',
    tags: '',
    author: `تحریریه ${storeSettingsStore.storeName}`,
    readingTimeMinutes: 5,
    status: 1,
    publishedAtUtc: new Date().toISOString().slice(0, 16),
    metaTitle: '',
    metaDescription: '',
    canonicalUrl: '',
    language: selectedLang.value
  }
  activeFormTab.value = 'content'
  editorTab.value = 'edit'
  isDialogOpen.value = true
}

const openEdit = async (art: AdminArticle) => {
  isLoading.value = true
  try {
    const detail = await api.get<AdminArticle>(`/api/v1/admin/cms/articles/${art.id}`)
    const target = detail || art
    form.value = {
      id: target.id,
      title: target.title,
      slug: target.slug,
      summary: target.summary,
      content: target.content || '',
      featuredImageUrl: target.featuredImageUrl || '',
      imageAlt: target.imageAlt || '',
      category: target.category,
      tags: target.tags || '',
      author: target.author,
      readingTimeMinutes: target.readingTimeMinutes,
      status: target.status,
      publishedAtUtc: target.publishedAtUtc ? new Date(target.publishedAtUtc).toISOString().slice(0, 16) : '',
      metaTitle: target.metaTitle || '',
      metaDescription: target.metaDescription || '',
      canonicalUrl: target.canonicalUrl || '',
      language: target.language
    }
    activeFormTab.value = 'content'
    editorTab.value = 'edit'
    isDialogOpen.value = true
  } catch (err: any) {
    notify(err?.message || 'خطا در دریافت جزئیات مقاله', 'error')
  } finally {
    isLoading.value = false
  }
}

// Auto-generate slug from Persian title
const autoGenerateSlug = () => {
  if (!form.value.title) return
  const raw = form.value.title
    .toLowerCase()
    .replace(/[^\u0600-\u06FF\w\s-]/g, '')
    .trim()
    .replace(/[\s_]+/g, '-')
  if (!form.value.slug || form.value.slug.startsWith('guide-') || !form.value.id) {
    form.value.slug = raw
  }
}

// Image Upload
const triggerImageUpload = () => {
  fileInputRef.value?.click()
}

const handleImageSelected = async (event: Event) => {
  const target = event.target as HTMLInputElement
  if (!target.files || target.files.length === 0) return

  const file = target.files[0]
  const formData = new FormData()
  formData.append('file', file)

  isUploadingImage.value = true
  try {
    const res = await api.post<{ url: string; fileName: string }>('/api/v1/admin/cms/articles/upload-image', formData)
    if (res?.url) {
      form.value.featuredImageUrl = res.url
      if (!form.value.imageAlt) {
        form.value.imageAlt = form.value.title || 'تصویر شاخص مقاله'
      }
      notify('تصویر با موفقیت آپلود شد.', 'success')
    }
  } catch (err: any) {
    notify(err?.message || 'خطا در آپلود تصویر', 'error')
  } finally {
    isUploadingImage.value = false
    if (fileInputRef.value) fileInputRef.value.value = ''
  }
}

// Editor Formatting Helpers
const insertFormat = (tag: string) => {
  const textarea = document.getElementById('article-content-editor') as HTMLTextAreaElement
  if (!textarea) return

  const start = textarea.selectionStart
  const end = textarea.selectionEnd
  const selectedText = form.value.content.substring(start, end)
  let replacement = ''

  switch (tag) {
    case 'h2':
      replacement = `\n<h2>${selectedText || 'عنوان بخش دوم'}</h2>\n`
      break
    case 'h3':
      replacement = `\n<h3>${selectedText || 'زیرعنوان بخش'}</h3>\n`
      break
    case 'p':
      replacement = `\n<p>${selectedText || 'پاراگراف متنی خود را اینجا درج کنید.'}</p>\n`
      break
    case 'bold':
      replacement = `<strong>${selectedText || 'متن برجسته'}</strong>`
      break
    case 'italic':
      replacement = `<em>${selectedText || 'متن مورب'}</em>`
      break
    case 'ul':
      replacement = `\n<ul>\n  <li>${selectedText || 'مورد اول'}</li>\n  <li>مورد دوم</li>\n</ul>\n`
      break
    case 'ol':
      replacement = `\n<ol>\n  <li>${selectedText || 'مرحله اول'}</li>\n  <li>مرحله دوم</li>\n</ol>\n`
      break
    case 'quote':
      replacement = `\n<blockquote>${selectedText || 'نکته کلیدی یا نقل قول مهم'}</blockquote>\n`
      break
    case 'link':
      replacement = `<a href="https://" target="_blank">${selectedText || 'متن پیوند'}</a>`
      break
    case 'hr':
      replacement = `\n<hr />\n`
      break
  }

  form.value.content = form.value.content.substring(0, start) + replacement + form.value.content.substring(end)
}

// Save Article
const saveArticle = async () => {
  if (!form.value.title.trim()) {
    notify('لطفاً عنوان مقاله را وارد کنید.', 'error')
    return
  }
  if (!form.value.slug.trim()) {
    notify('لطفاً شناسه URL (Slug) مقاله را وارد کنید.', 'error')
    return
  }
  if (!form.value.content.trim()) {
    notify('لطفاً محتوای مقاله را وارد کنید.', 'error')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      title: form.value.title.trim(),
      slug: form.value.slug.trim().toLowerCase(),
      summary: form.value.summary.trim(),
      content: form.value.content,
      featuredImageUrl: form.value.featuredImageUrl.trim() || null,
      imageAlt: form.value.imageAlt.trim() || null,
      category: form.value.category.trim(),
      tags: form.value.tags.trim() || null,
      author: form.value.author.trim() || `تحریریه ${storeSettingsStore.storeName}`,
      readingTimeMinutes: Number(form.value.readingTimeMinutes) || 5,
      status: Number(form.value.status),
      publishedAtUtc: form.value.publishedAtUtc ? new Date(form.value.publishedAtUtc).toISOString() : null,
      metaTitle: form.value.metaTitle.trim() || null,
      metaDescription: form.value.metaDescription.trim() || null,
      canonicalUrl: form.value.canonicalUrl.trim() || null,
      language: form.value.language || 'fa'
    }

    if (form.value.id) {
      await api.put(`/api/v1/admin/cms/articles/${form.value.id}`, payload)
      notify('مقاله با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/articles', payload)
      notify('مقاله جدید با موفقیت ایجاد شد.', 'success')
    }
    isDialogOpen.value = false
    await loadArticles()
  } catch (err: any) {
    notify(err?.message || 'خطا در ذخیره‌سازی مقاله', 'error')
  } finally {
    isSaving.value = false
  }
}

// Quick Toggle Status
const togglePublishStatus = async (art: AdminArticle) => {
  const newStatus = art.status === 1 ? 0 : 1
  try {
    await api.patch(`/api/v1/admin/cms/articles/${art.id}/status`, {
      status: newStatus,
      publishedAtUtc: newStatus === 1 ? new Date().toISOString() : null
    })
    notify(newStatus === 1 ? 'مقاله منتشر شد.' : 'مقاله به پیش‌نویس منتقل شد.', 'success')
    await loadArticles()
  } catch (err: any) {
    notify(err?.message || 'خطا در تغییر وضعیت مقاله', 'error')
  }
}

// Delete Confirmation
const isDeleteDialogOpen = ref(false)
const articleToDelete = ref<AdminArticle | null>(null)
const isDeleting = ref(false)

const confirmDelete = (art: AdminArticle) => {
  articleToDelete.value = art
  isDeleteDialogOpen.value = true
}

const handleDelete = async () => {
  if (!articleToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/cms/articles/${articleToDelete.value.id}`)
    notify('مقاله با موفقیت حذف گردید.', 'success')
    isDeleteDialogOpen.value = false
    articleToDelete.value = null
    await loadArticles()
  } catch (err: any) {
    notify(err?.message || 'خطا در حذف مقاله', 'error')
  } finally {
    isDeleting.value = false
  }
}

// Preview Modal (Full public article view simulator)
const isPreviewModalOpen = ref(false)
const previewArticle = ref<AdminArticle | null>(null)

const openPreview = async (art: AdminArticle) => {
  try {
    const detail = await api.get<AdminArticle>(`/api/v1/admin/cms/articles/${art.id}`)
    previewArticle.value = detail || art
    isPreviewModalOpen.value = true
  } catch {
    previewArticle.value = art
    isPreviewModalOpen.value = true
  }
}

const formatDate = (dateStr?: string) => {
  if (!dateStr) return '-'
  try {
    return new Intl.DateTimeFormat('fa-IR', {
      year: 'numeric',
      month: 'long',
      day: 'numeric'
    }).format(new Date(dateStr))
  } catch {
    return dateStr
  }
}

const getStatusBadge = (status: number) => {
  switch (status) {
    case 1:
      return { text: 'منتشر شده', color: 'success' }
    case 2:
      return { text: 'زمان‌بندی شده', color: 'info' }
    case 3:
      return { text: 'بایگانی شده', color: 'secondary' }
    default:
      return { text: 'پیش‌نویس', color: 'warning' }
  }
}

onMounted(() => {
  loadArticles()
})
</script>

<template>
  <div class="articles-management space-y-6">
    <!-- Header -->
    <AdminPageHeader
      title="مجله و مقالات"
      :description="`مدیریت جامع محتوای تحریریه، مقالات آموزشی، راهنمای خرید و اخبار ${storeSettingsStore.storeName}`"
      :breadcrumbs="[
        { title: 'داشبورد', to: '/dashboard' },
        { title: 'CMS و محتوای فروشگاه', to: '/cms' },
        { title: 'مجله و مقالات', disabled: true }
      ]"
      :badge-text="`${totalCount} مقاله`"
    >
      <template #actions>
        <v-btn
          color="primary"
          prepend-icon="mdi-plus"
          size="comfortable"
          rounded="lg"
          elevation="2"
          @click="openCreate"
        >
          نگارش مقاله جدید
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Filter & Toolbar Card -->
    <v-card class="rounded-2xl border shadow-sm pa-4 bg-white">
      <v-row dense align="center">
        <!-- Search -->
        <v-col cols="12" md="4">
          <v-text-field
            v-model="search"
            placeholder="جستجو در عنوان، شناسه URL یا خلاصه..."
            prepend-inner-icon="mdi-magnify"
            variant="outlined"
            density="comfortable"
            hide-details
            clearable
            rounded="lg"
          />
        </v-col>

        <!-- Category Filter -->
        <v-col cols="6" md="3">
          <v-select
            v-model="selectedCategory"
            :items="['همه دسته‌بندی‌ها', ...categories]"
            label="دسته‌بندی موضوعی"
            variant="outlined"
            density="comfortable"
            hide-details
            rounded="lg"
            :item-value="(v: string) => v === 'همه دسته‌بندی‌ها' ? null : v"
          />
        </v-col>

        <!-- Status Filter -->
        <v-col cols="6" md="3">
          <v-select
            v-model="selectedStatus"
            :items="statusOptions"
            item-title="title"
            item-value="value"
            label="وضعیت انتشار"
            variant="outlined"
            density="comfortable"
            hide-details
            rounded="lg"
          />
        </v-col>

        <!-- Sort By -->
        <v-col cols="12" md="2">
          <v-select
            v-model="sortBy"
            :items="sortOptions"
            item-title="title"
            item-value="value"
            label="مرتب‌سازی"
            variant="outlined"
            density="comfortable"
            hide-details
            rounded="lg"
          />
        </v-col>
      </v-row>
    </v-card>

    <!-- Articles Presentation (Responsive Card/List for Mobile, Polished Table for Desktop) -->
    <!-- Mobile Card View -->
    <div v-if="smAndDown" class="d-flex flex-column gap-3">
      <div v-if="isLoading" class="text-center py-10 bg-white rounded-2xl border">
        <v-progress-circular indeterminate color="primary" size="36" />
        <div class="text-caption text-slate-500 mt-2">در حال دریافت مقالات...</div>
      </div>

      <div v-else-if="articles.length === 0" class="text-center py-12 bg-white rounded-2xl border">
        <v-icon icon="mdi-newspaper-variant-outline" size="48" class="text-slate-300 mb-2" />
        <div class="font-weight-bold text-slate-700">مقاله‌ای یافت نشد</div>
        <p class="text-caption text-slate-400 mt-1 mb-4">هیچ مقاله‌ای با این مشخصات یافت نشد.</p>
        <v-btn color="primary" variant="tonal" size="small" prepend-icon="mdi-plus" @click="openCreate">
          نگارش اولین مقاله
        </v-btn>
      </div>

      <v-card
        v-for="art in articles"
        :key="art.id"
        class="rounded-2xl border shadow-sm pa-3 bg-white"
      >
        <div class="d-flex gap-3">
          <!-- 130x90 Thumbnail Container -->
          <div class="article-thumb-container" style="width: 110px; height: 80px; min-width: 110px;">
            <img
              v-if="art.featuredImageUrl"
              :src="resolveAssetUrl(art.featuredImageUrl)"
              :alt="art.imageAlt || art.title"
              class="article-thumb-img"
              loading="lazy"
            />
            <v-icon v-else icon="mdi-image-off-outline" size="24" color="grey-lighten-1" />
          </div>

          <div class="flex-grow-1 overflow-hidden" style="min-width: 0;">
            <div class="article-table-title text-sm mb-1" :title="art.title">
              {{ art.title }}
            </div>
            <div class="d-flex flex-wrap align-center gap-1 mb-1">
              <v-chip size="x-small" variant="tonal" color="primary">
                {{ art.category }}
              </v-chip>
              <v-chip
                size="x-small"
                :color="getStatusBadge(art.status).color"
                variant="tonal"
                class="font-weight-bold cursor-pointer"
                @click="togglePublishStatus(art)"
              >
                {{ getStatusBadge(art.status).text }}
              </v-chip>
            </div>
            <div class="text-[11px] text-slate-500 d-flex align-center gap-2">
              <span>{{ art.author }}</span>
              <span>•</span>
              <span>{{ art.readingTimeMinutes }} دقیقه مطالعه</span>
            </div>
          </div>
        </div>

        <v-divider class="my-2"></v-divider>

        <div class="d-flex align-center justify-between">
          <div class="article-table-slug text-caption font-mono" dir="ltr" style="max-width: 150px;">
            <v-icon icon="mdi-link-variant" size="12" class="me-1" />
            <span class="text-truncate">/blog/{{ art.slug }}</span>
          </div>

          <div class="d-flex align-center gap-1">
            <v-btn icon="mdi-eye-outline" variant="text" size="small" color="info" title="مشاهده" @click="openPreview(art)" />
            <v-btn icon="mdi-pencil-outline" variant="text" size="small" color="primary" title="ویرایش" @click="openEdit(art)" />
            <v-btn
              :icon="art.status === 1 ? 'mdi-check-circle-outline' : 'mdi-publish'"
              variant="text"
              size="small"
              :color="art.status === 1 ? 'success' : 'grey-darken-1'"
              :title="art.status === 1 ? 'خروج از انتشار' : 'انتشار عمومی'"
              @click="togglePublishStatus(art)"
            />
            <v-btn icon="mdi-delete-outline" variant="text" size="small" color="error" title="حذف" @click="confirmDelete(art)" />
          </div>
        </div>
      </v-card>
    </div>

    <!-- Desktop Table View -->
    <v-card v-else class="rounded-2xl border shadow-sm overflow-hidden bg-white">
      <div class="table-responsive" style="overflow-x: auto;">
        <v-table hover class="article-table">
          <thead class="bg-slate-50 border-b">
            <tr>
              <th class="text-right font-weight-bold" style="width: 150px; min-width: 150px;">تصویر</th>
              <th class="text-right font-weight-bold" style="min-width: 220px;">عنوان مقاله و آدرس</th>
              <th class="text-right font-weight-bold" style="width: 130px; min-width: 130px;">دسته‌بندی</th>
              <th class="text-right font-weight-bold" style="width: 160px; min-width: 160px;">نویسنده و زمان</th>
              <th class="text-center font-weight-bold" style="width: 130px; min-width: 130px;">وضعیت انتشار</th>
              <th class="text-center font-weight-bold" style="width: 90px; min-width: 90px;">بازدید</th>
              <th class="text-center font-weight-bold" style="width: 170px; min-width: 170px;">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <!-- Loading State -->
            <tr v-if="isLoading">
              <td colspan="7" class="text-center py-10">
                <v-progress-circular indeterminate color="primary" size="36" />
                <div class="text-caption text-slate-500 mt-2">در حال دریافت مقالات...</div>
              </td>
            </tr>

            <!-- Empty State -->
            <tr v-else-if="articles.length === 0">
              <td colspan="7" class="text-center py-12">
                <div class="d-flex flex-column align-center justify-center text-slate-400">
                  <v-icon icon="mdi-newspaper-variant-outline" size="48" class="mb-3 text-slate-300" />
                  <span class="text-body-1 font-weight-bold text-slate-600 mb-1">هیچ مقاله‌ای یافت نشد</span>
                  <span class="text-caption text-slate-400 mb-4">می‌توانید با دکمه زیر نخستین مقاله خود را ایجاد نمایید.</span>
                  <v-btn color="primary" variant="tonal" size="small" rounded="lg" prepend-icon="mdi-plus" @click="openCreate">
                    ایجاد مقاله جدید
                  </v-btn>
                </div>
              </td>
            </tr>

            <!-- Article Rows -->
            <tr v-for="art in articles" :key="art.id" class="transition-colors hover:bg-slate-50/80">
              <!-- 130x90 Thumbnail -->
              <td class="py-3" style="width: 150px; min-width: 150px; vertical-align: middle;">
                <div class="article-thumb-container">
                  <img
                    v-if="art.featuredImageUrl"
                    :src="resolveAssetUrl(art.featuredImageUrl)"
                    :alt="art.imageAlt || art.title"
                    class="article-thumb-img"
                    loading="lazy"
                  />
                  <v-icon v-else icon="mdi-image-off-outline" size="24" color="grey-lighten-1" />
                </div>
              </td>

              <!-- Title & Slug -->
              <td style="vertical-align: middle;" class="article-table-title-cell">
                <div class="article-table-title" :title="art.title">
                  {{ art.title }}
                </div>
                <div class="article-table-slug" dir="ltr">
                  <v-icon icon="mdi-link-variant" size="12" class="me-1 flex-shrink-0" />
                  <span class="text-truncate">/blog/{{ art.slug }}</span>
                </div>
              </td>

              <!-- Category -->
              <td style="vertical-align: middle; white-space: nowrap;">
                <v-chip size="small" variant="tonal" color="primary" class="font-weight-medium">
                  {{ art.category }}
                </v-chip>
              </td>

              <!-- Author & Read Time -->
              <td style="vertical-align: middle; white-space: nowrap;">
                <div class="text-xs font-weight-medium text-slate-700">{{ art.author }}</div>
                <div class="text-[11px] text-slate-400 d-flex align-center gap-1 mt-0.5">
                  <v-icon icon="mdi-clock-outline" size="12" />
                  <span>{{ art.readingTimeMinutes }} دقیقه مطالعه</span>
                </div>
              </td>

              <!-- Status Badge -->
              <td class="text-center" style="vertical-align: middle; white-space: nowrap;">
                <v-chip
                  size="small"
                  :color="getStatusBadge(art.status).color"
                  variant="tonal"
                  class="font-weight-bold cursor-pointer"
                  title="برای تغییر سریع وضعیت کلیک کنید"
                  @click="togglePublishStatus(art)"
                >
                  {{ getStatusBadge(art.status).text }}
                </v-chip>
                <div v-if="art.publishedAtUtc" class="text-[10px] text-slate-400 mt-1">
                  {{ formatDate(art.publishedAtUtc) }}
                </div>
              </td>

              <!-- View Count -->
              <td class="text-center text-xs font-weight-bold text-slate-600 font-price" style="vertical-align: middle; white-space: nowrap;">
                {{ new Intl.NumberFormat('fa-IR').format(art.viewCount || 0) }}
              </td>

              <!-- Actions -->
              <td class="text-center article-table-actions" style="vertical-align: middle;">
                <div class="d-flex align-center justify-center gap-1">
                  <!-- Preview -->
                  <v-btn
                    icon="mdi-eye-outline"
                    variant="text"
                    size="small"
                    color="info"
                    title="پیش‌نمایش مقاله"
                    @click="openPreview(art)"
                  />

                  <!-- Edit -->
                  <v-btn
                    icon="mdi-pencil-outline"
                    variant="text"
                    size="small"
                    color="primary"
                    title="ویرایش مقاله"
                    @click="openEdit(art)"
                  />

                  <!-- Publish / Unpublish -->
                  <v-btn
                    :icon="art.status === 1 ? 'mdi-check-circle-outline' : 'mdi-publish'"
                    variant="text"
                    size="small"
                    :color="art.status === 1 ? 'success' : 'grey-darken-1'"
                    :title="art.status === 1 ? 'خروج از انتشار' : 'انتشار عمومی'"
                    @click="togglePublishStatus(art)"
                  />

                  <!-- Delete -->
                  <v-btn
                    icon="mdi-delete-outline"
                    variant="text"
                    size="small"
                    color="error"
                    title="حذف مقاله"
                    @click="confirmDelete(art)"
                  />
                </div>
              </td>
            </tr>
          </tbody>
        </v-table>
      </div>

      <!-- Pagination -->
      <div v-if="totalPages > 1" class="d-flex align-center justify-space-between pa-4 border-t bg-slate-50">
        <div class="text-caption text-slate-500">
          نمایش صفحه {{ pageNumber }} از {{ totalPages }} (مجموع {{ totalCount }} مقاله)
        </div>
        <v-pagination
          v-model="pageNumber"
          :length="totalPages"
          total-visible="7"
          density="comfortable"
          rounded="lg"
          @update:model-value="loadArticles"
        />
      </div>
    </v-card>

    <!-- Mobile Pagination -->
    <div v-if="smAndDown && totalPages > 1" class="d-flex justify-center mt-4">
      <v-pagination
        v-model="pageNumber"
        :length="totalPages"
        total-visible="5"
        density="compact"
        rounded="lg"
        @update:model-value="loadArticles"
      />
    </div>

    <!-- Create / Edit Dialog -->
    <v-dialog v-model="isDialogOpen" max-width="960" scrollable persistent>
      <v-card class="rounded-3xl overflow-hidden shadow-2xl">
        <!-- Dialog Header -->
        <v-card-title class="pa-5 bg-slate-900 text-white d-flex align-center justify-space-between">
          <div class="d-flex align-center gap-3">
            <div class="w-10 h-10 rounded-xl bg-primary-600 flex items-center justify-center text-white">
              <v-icon :icon="form.id ? 'mdi-pencil' : 'mdi-plus'" size="22" />
            </div>
            <div>
              <div class="text-h6 font-weight-bold">{{ form.id ? 'ویرایش مقاله' : 'نگارش مقاله جدید' }}</div>
              <div class="text-xs text-slate-400">تکمیل مشخصات، نگارش محتوا و تنظیمات انتشار مجله</div>
            </div>
          </div>
          <v-btn icon="mdi-close" variant="text" color="white" size="small" @click="isDialogOpen = false" />
        </v-card-title>

        <!-- Hidden Image File Input -->
        <input
          ref="fileInputRef"
          type="file"
          accept="image/*"
          class="d-none"
          @change="handleImageSelected"
        />

        <!-- Form Tabs -->
        <v-tabs v-model="activeFormTab" color="primary" class="border-b px-4 bg-slate-50">
          <v-tab value="content">
            <v-icon start>mdi-text-box-edit-outline</v-icon>
            محتوا و مشخصات اصلی
          </v-tab>
          <v-tab value="media">
            <v-icon start>mdi-image-outline</v-icon>
            تصویر شاخص و رسانه
          </v-tab>
          <v-tab value="seo">
            <v-icon start>mdi-google</v-icon>
            سئو و تنظیمات انتشار
          </v-tab>
        </v-tabs>

        <v-card-text class="pa-6" style="max-height: 70vh;">
          <!-- TAB 1: Content & Basic -->
          <div v-show="activeFormTab === 'content'" class="space-y-4">
            <v-row dense>
              <!-- Title -->
              <v-col cols="12" md="8">
                <v-text-field
                  v-model="form.title"
                  label="عنوان مقاله *"
                  placeholder="مثال: راهنمای جامع خرید و پخت برنج اصیل ایرانی"
                  variant="outlined"
                  density="comfortable"
                  @blur="autoGenerateSlug"
                />
              </v-col>

              <!-- Category -->
              <v-col cols="12" md="4">
                <v-combobox
                  v-model="form.category"
                  :items="categories"
                  label="دسته‌بندی موضوعی *"
                  variant="outlined"
                  density="comfortable"
                />
              </v-col>

              <!-- URL Slug -->
              <v-col cols="12" md="8">
                <v-text-field
                  v-model="form.slug"
                  label="شناسه URL یکتا (Slug) *"
                  placeholder="guide-rice"
                  variant="outlined"
                  density="comfortable"
                  hint="این شناسه آدرس صفحه مقاله را به صورت /blog/{slug} مشخص می‌کند."
                  persistent-hint
                  dir="ltr"
                />
              </v-col>

              <!-- Reading Time -->
              <v-col cols="6" md="2">
                <v-text-field
                  v-model.number="form.readingTimeMinutes"
                  label="مدت مطالعه (دقیقه)"
                  type="number"
                  min="1"
                  max="60"
                  variant="outlined"
                  density="comfortable"
                />
              </v-col>

              <!-- Author -->
              <v-col cols="6" md="2">
                <v-text-field
                  v-model="form.author"
                  label="نویسنده مقاله"
                  variant="outlined"
                  density="comfortable"
                />
              </v-col>

              <!-- Summary / Excerpt -->
              <v-col cols="12">
                <v-textarea
                  v-model="form.summary"
                  label="چکیده و خلاصه کوتاه (Excerpt) *"
                  placeholder="خلاصه ۲ تا ۳ خطی مقاله جهت نمایش در کارت‌های صفحه اصلی و نتایج جستجو..."
                  variant="outlined"
                  rows="2"
                  counter="300"
                />
              </v-col>

              <!-- Content Editor Section -->
              <v-col cols="12">
                <div class="border rounded-2xl overflow-hidden bg-slate-50">
                  <!-- Editor Toolbar -->
                  <div class="pa-2 bg-slate-100 border-b d-flex flex-wrap align-center gap-1">
                    <span class="text-xs font-weight-bold text-slate-500 me-2">ابزارهای نگارش:</span>
                    <v-btn size="x-small" variant="tonal" color="slate-800" @click="insertFormat('h2')">تیتر ۲ (H2)</v-btn>
                    <v-btn size="x-small" variant="tonal" color="slate-800" @click="insertFormat('h3')">تیتر ۳ (H3)</v-btn>
                    <v-btn size="x-small" variant="tonal" color="slate-800" @click="insertFormat('p')">پاراگراف (P)</v-btn>
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-format-bold" @click="insertFormat('bold')" />
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-format-italic" @click="insertFormat('italic')" />
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-format-list-bulleted" @click="insertFormat('ul')" />
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-format-list-numbered" @click="insertFormat('ol')" />
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-format-quote-close" @click="insertFormat('quote')" />
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-link" @click="insertFormat('link')" />
                    <v-btn size="x-small" variant="tonal" color="slate-800" icon="mdi-minus" @click="insertFormat('hr')" />

                    <v-spacer />

                    <v-btn-toggle v-model="editorTab" mandatory density="compact" variant="outlined" color="primary">
                      <v-btn value="edit" size="x-small">کد HTML</v-btn>
                      <v-btn value="preview" size="x-small">پیش‌نمایش زنده</v-btn>
                    </v-btn-toggle>
                  </div>

                  <!-- Textarea Code View -->
                  <div v-show="editorTab === 'edit'" class="pa-2 bg-white">
                    <v-textarea
                      id="article-content-editor"
                      v-model="form.content"
                      variant="plain"
                      rows="12"
                      placeholder="متن کامل مقاله به صورت ساختاریافته با تگ‌های HTML یا متن ساده..."
                      class="font-mono text-sm"
                      hide-details
                    />
                  </div>

                  <!-- Live Rendered Preview -->
                  <div
                    v-show="editorTab === 'preview'"
                    class="pa-6 bg-white prose prose-slate max-w-none min-h-[300px] overflow-y-auto"
                    v-html="form.content"
                  ></div>
                </div>
              </v-col>
            </v-row>
          </div>

          <!-- TAB 2: Media & Featured Image -->
          <div v-show="activeFormTab === 'media'" class="space-y-6">
            <v-row dense>
              <v-col cols="12" md="8">
                <v-text-field
                  v-model="form.featuredImageUrl"
                  label="آدرس اینترنتی تصویر شاخص (URL)"
                  placeholder="/uploads/articles/guide-rice.webp"
                  variant="outlined"
                  density="comfortable"
                  dir="ltr"
                  append-inner-icon="mdi-upload"
                  @click:append-inner="triggerImageUpload"
                />
              </v-col>

              <v-col cols="12" md="4" class="d-flex align-center">
                <v-btn
                  color="primary"
                  variant="tonal"
                  prepend-icon="mdi-cloud-upload-outline"
                  class="w-full"
                  :loading="isUploadingImage"
                  @click="triggerImageUpload"
                >
                  آپلود عکس از کامپیوتر
                </v-btn>
              </v-col>

              <v-col cols="12">
                <v-text-field
                  v-model="form.imageAlt"
                  label="متن جایگزین تصویر (Alt Text جهت سئو و دسترس‌پذیری) *"
                  placeholder="مثال: دیس برنج معطر طارم محلی دانه دانه شمال ایران"
                  variant="outlined"
                  density="comfortable"
                />
              </v-col>

              <!-- Image Preview Box -->
              <v-col cols="12">
                <div class="text-subtitle-2 font-weight-bold text-slate-700 mb-2">پیش‌نمایش تصویر شاخص:</div>
                <div class="aspect-[16/9] max-w-lg rounded-2xl overflow-hidden bg-slate-100 border border-slate-200 flex items-center justify-center relative">
                  <img
                    v-if="form.featuredImageUrl"
                    :src="resolveAssetUrl(form.featuredImageUrl)"
                    :alt="form.imageAlt || form.title"
                    class="w-full h-full object-cover"
                  />
                  <div v-else class="text-center text-slate-400 pa-6">
                    <v-icon icon="mdi-image-plus-outline" size="48" class="mb-2" />
                    <div class="text-caption">هنوز تصویری انتخاب نشده است.</div>
                  </div>
                </div>
              </v-col>
            </v-row>
          </div>

          <!-- TAB 3: Publishing & SEO -->
          <div v-show="activeFormTab === 'seo'" class="space-y-4">
            <v-row dense>
              <!-- Status -->
              <v-col cols="12" md="6">
                <v-select
                  v-model="form.status"
                  :items="[
                    { title: 'پیش‌نویس (Draft)', value: 0 },
                    { title: 'منتشر شده (Published)', value: 1 },
                    { title: 'زمان‌بندی شده (Scheduled)', value: 2 },
                    { title: 'بایگانی شده (Archived)', value: 3 }
                  ]"
                  item-title="title"
                  item-value="value"
                  label="وضعیت انتشار مقاله"
                  variant="outlined"
                  density="comfortable"
                />
              </v-col>

              <!-- Publication Date -->
              <v-col cols="12" md="6">
                <v-text-field
                  v-model="form.publishedAtUtc"
                  label="تاریخ و زمان انتشار (اختیاری)"
                  type="datetime-local"
                  variant="outlined"
                  density="comfortable"
                  dir="ltr"
                />
              </v-col>

              <!-- Tags -->
              <v-col cols="12">
                <v-text-field
                  v-model="form.tags"
                  label="برچسب‌ها (با کاما جدا کنید)"
                  placeholder="برنج طارم, آشپزی سنتی, غذای ایرانی"
                  variant="outlined"
                  density="comfortable"
                />
              </v-col>

              <!-- Meta Title -->
              <v-col cols="12">
                <v-text-field
                  v-model="form.metaTitle"
                  label="عنوان سئو (Meta Title)"
                  placeholder="عنوان اختصاصی برای گوگل (در صورت خالی بودن از عنوان مقاله استفاده می‌شود)"
                  variant="outlined"
                  density="comfortable"
                  counter="70"
                />
              </v-col>

              <!-- Meta Description -->
              <v-col cols="12">
                <v-textarea
                  v-model="form.metaDescription"
                  label="توضیحات متای سئو (Meta Description)"
                  placeholder="توضیحات جذاب ۱۲۰ تا ۱۶۰ کاراکتری برای جذب کلیک در نتایج جستجوی گوگل..."
                  variant="outlined"
                  rows="2"
                  counter="160"
                />
              </v-col>

              <!-- Canonical URL -->
              <v-col cols="12">
                <v-text-field
                  v-model="form.canonicalUrl"
                  label="آدرس کانونیکال (Canonical URL - اختیاری)"
                  placeholder="/blog/guide-rice"
                  variant="outlined"
                  density="comfortable"
                  dir="ltr"
                />
              </v-col>
            </v-row>
          </div>
        </v-card-text>

        <!-- Dialog Footer Actions -->
        <v-divider />
        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-space-between">
          <v-btn variant="text" color="slate-600" @click="isDialogOpen = false">انصراف</v-btn>
          <div class="d-flex align-center gap-2">
            <v-btn
              color="primary"
              variant="elevated"
              rounded="lg"
              prepend-icon="mdi-content-save"
              :loading="isSaving"
              @click="saveArticle"
            >
              ذخیره مقاله
            </v-btn>
          </div>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Delete Confirm Dialog -->
    <ConfirmDialog
      v-model="isDeleteDialogOpen"
      title="حذف مقاله از مجله"
      :message="`آیا از حذف مقاله «${articleToDelete?.title}» اطمینان دارید؟`"
      sub-message="با این کار مقاله از فروشگاه برداشته خواهد شد و نشانی آن صفحه ۴۰۴ خواهد داد."
      confirm-text="حذف مقاله"
      cancel-text="انصراف"
      :loading="isDeleting"
      :danger="true"
      @confirm="handleDelete"
    />

    <!-- Real-time Preview Modal -->
    <v-dialog v-model="isPreviewModalOpen" max-width="900" scrollable>
      <v-card class="rounded-3xl overflow-hidden bg-white">
        <v-card-title class="pa-4 bg-slate-900 text-white d-flex align-center justify-space-between">
          <div class="d-flex align-center gap-2">
            <v-icon icon="mdi-eye" size="20" color="primary" />
            <span class="text-subtitle-1 font-weight-bold">پیش‌نمایش عمومی مقاله در وب‌سایت</span>
          </div>
          <v-btn icon="mdi-close" variant="text" color="white" size="small" @click="isPreviewModalOpen = false" />
        </v-card-title>

        <v-card-text v-if="previewArticle" class="pa-6 pa-md-10" style="max-height: 80vh;">
          <!-- Article Simulation Header -->
          <div class="space-y-4 mb-8">
            <div class="d-flex align-center gap-2">
              <v-chip color="primary" size="small" variant="tonal" class="font-weight-bold">
                {{ previewArticle.category }}
              </v-chip>
              <span class="text-xs text-slate-400">•</span>
              <span class="text-xs text-slate-500 font-medium">{{ previewArticle.readingTimeMinutes }} دقیقه مطالعه</span>
            </div>

            <h1 class="text-2xl sm:text-3xl font-extrabold text-slate-900 leading-tight">
              {{ previewArticle.title }}
            </h1>

            <p class="text-slate-600 text-sm sm:text-base leading-relaxed bg-slate-50 p-4 rounded-2xl border-s-4 border-primary-500">
              {{ previewArticle.summary }}
            </p>

            <div class="d-flex align-center gap-3 pt-2 text-xs text-slate-500 border-b pb-4">
              <span class="font-bold text-slate-700">نویسنده: {{ previewArticle.author }}</span>
              <span>•</span>
              <span>تاریخ انتشار: {{ formatDate(previewArticle.publishedAtUtc || previewArticle.createdAtUtc) }}</span>
            </div>
          </div>

          <!-- Featured Image -->
          <div v-if="previewArticle.featuredImageUrl" class="aspect-[16/9] rounded-3xl overflow-hidden mb-8 shadow-md">
            <img
              :src="resolveAssetUrl(previewArticle.featuredImageUrl)"
              :alt="previewArticle.imageAlt || previewArticle.title"
              class="w-full h-full object-cover"
            />
          </div>

          <!-- Full Content -->
          <div class="article-content-body prose prose-slate max-w-none text-slate-800 leading-loose" v-html="previewArticle.content"></div>
        </v-card-text>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.article-content-body :deep(h2) {
  font-size: 1.35rem;
  font-weight: 800;
  color: #0f172a;
  margin-top: 1.8rem;
  margin-bottom: 0.8rem;
}

.article-content-body :deep(h3) {
  font-size: 1.15rem;
  font-weight: 700;
  color: #1e293b;
  margin-top: 1.4rem;
  margin-bottom: 0.6rem;
}

.article-content-body :deep(p) {
  font-size: 0.95rem;
  line-height: 1.9;
  color: #334155;
  margin-bottom: 1rem;
}

.article-content-body :deep(ul),
.article-content-body :deep(ol) {
  padding-right: 1.5rem;
  margin-bottom: 1.2rem;
}

.article-content-body :deep(li) {
  font-size: 0.92rem;
  line-height: 1.8;
  color: #334155;
  margin-bottom: 0.4rem;
}

.article-content-body :deep(blockquote) {
  background: #f8fafc;
  border-right: 4px solid #16a34a;
  padding: 0.9rem 1.2rem;
  border-radius: 0.75rem;
  margin: 1.2rem 0;
  font-style: italic;
  color: #1e293b;
}
</style>
