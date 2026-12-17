<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'
import RichTextEditor from './RichTextEditor.vue'
import MediaPickerModal from './MediaPickerModal.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

interface AdminLandingPage {
  id: string
  slug: string
  title: string
  language: string
  heroTitle?: string
  heroSubtitle?: string
  heroImageUrl?: string
  ctaText?: string
  ctaUrl?: string
  customCss?: string
  contentHtml: string
  isPublished: boolean
  startDateUtc?: string
  endDateUtc?: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  robotsNoIndex: boolean
  createdAtUtc: string
}

const landingPages = ref<AdminLandingPage[]>([])
const isLoading = ref(false)
const selectedLang = ref('fa')

// Dialog state
const isLandingDialogOpen = ref(false)
const isSaving = ref(false)
const landingForm = ref({
  id: '',
  slug: '',
  title: '',
  language: 'fa',
  heroTitle: '',
  heroSubtitle: '',
  heroImageUrl: '',
  ctaText: '',
  ctaUrl: '',
  customCss: '',
  contentHtml: '<div class="text-center py-6"><h2 class="text-2xl font-bold mb-4">جزئیات کمپین شگفت‌انگیز</h2><p class="text-gray-600">توضیحات و شرایط جشنواره ویژه خریداران فروشگاه.</p></div>',
  isPublished: true,
  startDateUtc: '',
  endDateUtc: '',
  metaTitle: '',
  metaDescription: '',
  canonicalUrl: '',
  robotsNoIndex: false
})

// Preview Modal
const isPreviewOpen = ref(false)
const previewLanding = ref<AdminLandingPage | null>(null)

// Media Picker
const isMediaPickerOpen = ref(false)

// Delete Dialog
const isConfirmDeleteOpen = ref(false)
const landingToDelete = ref<AdminLandingPage | null>(null)
const isDeleting = ref(false)

const loadLandingPages = async () => {
  isLoading.value = true
  try {
    const res = await api.get<AdminLandingPage[]>('/api/v1/admin/cms/landing-pages', { lang: selectedLang.value })
    if (res) landingPages.value = res
  } catch {
    landingPages.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadLandingPages()
})

watch(selectedLang, () => {
  loadLandingPages()
})

const openCreateLanding = () => {
  landingForm.value = {
    id: '',
    slug: '',
    title: '',
    language: selectedLang.value,
    heroTitle: '',
    heroSubtitle: '',
    heroImageUrl: '',
    ctaText: 'مشاهده و خرید شگفت‌انگیزها',
    ctaUrl: '/products',
    customCss: '',
    contentHtml: '<div class="text-center py-8"><h2 class="text-2xl font-bold mb-4">مهلت محدود تا پایان این هفته!</h2><p class="text-gray-600">تمامی محصولات این کمپین دارای ضمانت بازگشت و کیفیت ۱۰۰٪ هستند.</p></div>',
    isPublished: true,
    startDateUtc: '',
    endDateUtc: '',
    metaTitle: '',
    metaDescription: '',
    canonicalUrl: '',
    robotsNoIndex: false
  }
  isLandingDialogOpen.value = true
}

const openEditLanding = (l: AdminLandingPage) => {
  landingForm.value = {
    id: l.id,
    slug: l.slug,
    title: l.title,
    language: l.language,
    heroTitle: l.heroTitle || '',
    heroSubtitle: l.heroSubtitle || '',
    heroImageUrl: l.heroImageUrl || '',
    ctaText: l.ctaText || '',
    ctaUrl: l.ctaUrl || '',
    customCss: l.customCss || '',
    contentHtml: l.contentHtml || '',
    isPublished: l.isPublished,
    startDateUtc: l.startDateUtc || '',
    endDateUtc: l.endDateUtc || '',
    metaTitle: l.metaTitle || '',
    metaDescription: l.metaDescription || '',
    canonicalUrl: l.canonicalUrl || '',
    robotsNoIndex: l.robotsNoIndex || false
  }
  isLandingDialogOpen.value = true
}

const generateSlug = () => {
  if (landingForm.value.title && !landingForm.value.id) {
    landingForm.value.slug = landingForm.value.title
      .trim()
      .toLowerCase()
      .replace(/[\s_]+/g, '-')
      .replace(/[^\u0600-\u06FFa-z0-9-]/g, '')
  }
}

const saveLandingPage = async () => {
  if (!landingForm.value.title.trim() || !landingForm.value.slug.trim()) {
    notify('لطفاً عنوان و شناسه URL صفحه فرود را تکمیل کنید.', 'error')
    return
  }

  isSaving.value = true
  try {
    if (landingForm.value.id) {
      await api.put(`/api/v1/admin/cms/landing-pages/${landingForm.value.id}`, landingForm.value)
      notify('صفحه فرود با موفقیت به‌روزرسانی شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/landing-pages', landingForm.value)
      notify('صفحه فرود جدید با موفقیت ایجاد گردید.', 'success')
    }
    isLandingDialogOpen.value = false
    await loadLandingPages()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ثبت صفحه فرود.', 'error')
  } finally {
    isSaving.value = false
  }
}

const togglePublish = async (l: AdminLandingPage) => {
  try {
    await api.put(`/api/v1/admin/cms/landing-pages/${l.id}`, {
      ...l,
      isPublished: !l.isPublished
    })
    l.isPublished = !l.isPublished
    notify(l.isPublished ? 'صفحه فرود منتشر شد.' : 'صفحه فرود به حالت پیش‌نویس درآمد.', 'success')
  } catch {
    notify('خطا در تغییر وضعیت انتشار صفحه فرود.', 'error')
  }
}

const openPreview = (l: AdminLandingPage) => {
  previewLanding.value = l
  isPreviewOpen.value = true
}

const onMediaSelected = (media: { url: string }) => {
  landingForm.value.heroImageUrl = media.url
  isMediaPickerOpen.value = false
}

const promptDelete = (l: AdminLandingPage) => {
  landingToDelete.value = l
  isConfirmDeleteOpen.value = true
}

const confirmDelete = async () => {
  if (!landingToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/cms/landing-pages/${landingToDelete.value.id}`)
    notify('صفحه فرود با موفقیت حذف شد.', 'success')
    isConfirmDeleteOpen.value = false
    await loadLandingPages()
  } catch {
    notify('خطا در حذف صفحه فرود.', 'error')
  } finally {
    isDeleting.value = false
  }
}
</script>

<template>
  <div class="landing-pages-manager" dir="rtl">
    <!-- Header Controls -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-rocket-launch-outline</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">سازنده صفحات فرود کمپین (Landing Pages)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            طراحی صفحات ویژه کمپین‌های تخفیفی و جشنواره‌ها با بنر عریض، متن‌های ترغیب‌کننده، دکمه‌های اقدام به خرید و سئو اختصاصی.
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            prepend-icon="mdi-plus"
            class="rounded-xl px-5"
            @click="openCreateLanding"
          >
            ایجاد لندینگ پیج جدید
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <div class="d-flex align-center justify-between">
        <v-btn-toggle
          v-model="selectedLang"
          mandatory
          density="compact"
          color="primary"
          class="rounded-xl border"
        >
          <v-btn value="fa" class="text-caption">زبان فارسی</v-btn>
          <v-btn value="en" class="text-caption font-mono">English</v-btn>
        </v-btn-toggle>

        <span class="text-caption text-slate-500">
          تعداد کل صفحات فرود: <strong>{{ landingPages.length }}</strong> صفحه
        </span>
      </div>
    </v-card>

    <!-- Table of Landing Pages -->
    <v-card class="rounded-2xl elevation-0 border overflow-hidden">
      <v-table hover>
        <thead class="bg-slate-50 border-b">
          <tr>
            <th class="text-right py-3 text-xs font-bold text-slate-700">عنوان کمپین</th>
            <th class="text-right py-3 text-xs font-bold text-slate-700">شناسه URL</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">تیتر هیرو</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">وضعیت انتشار</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="5" class="text-center py-12">
              <v-progress-circular indeterminate color="primary"></v-progress-circular>
            </td>
          </tr>
          <tr v-else-if="landingPages.length === 0">
            <td colspan="5" class="text-center py-12 text-slate-400">
              هیچ صفحه فرودی ایجاد نشده است.
            </td>
          </tr>
          <tr v-for="l in landingPages" :key="l.id" class="border-b hover:bg-slate-50/80 transition">
            <td class="font-weight-bold text-slate-900 py-3">
              <div class="d-flex align-center gap-2">
                <v-icon size="18" color="slate-400">mdi-rocket-launch</v-icon>
                <span>{{ l.title }}</span>
              </div>
            </td>
            <td>
              <NuxtLink
                :to="`/landing/${l.slug}`"
                target="_blank"
                class="font-mono text-xs text-primary hover:underline"
                dir="ltr"
              >
                /landing/{{ l.slug }}
              </NuxtLink>
            </td>
            <td class="text-center text-xs text-slate-600 line-clamp-1 max-w-xs">
              {{ l.heroTitle || '-' }}
            </td>
            <td class="text-center">
              <v-chip
                size="x-small"
                :color="l.isPublished ? 'success' : 'warning'"
                variant="flat"
                class="font-weight-bold cursor-pointer"
                @click="togglePublish(l)"
              >
                {{ l.isPublished ? 'منتشر شده' : 'پیش‌نویس' }}
              </v-chip>
            </td>
            <td class="text-center">
              <div class="d-flex justify-center gap-1">
                <v-btn
                  icon="mdi-eye"
                  size="small"
                  variant="text"
                  color="secondary"
                  title="پیش‌نمایش زنده"
                  @click="openPreview(l)"
                ></v-btn>
                <v-btn
                  icon="mdi-pencil"
                  size="small"
                  variant="text"
                  color="primary"
                  title="ویرایش صفحه"
                  @click="openEditLanding(l)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete"
                  size="small"
                  variant="text"
                  color="error"
                  title="حذف صفحه فرود"
                  @click="promptDelete(l)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create / Edit Dialog -->
    <v-dialog v-model="isLandingDialogOpen" max-width="980" scrollable persistent>
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-rocket-launch</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            {{ landingForm.id ? 'ویرایش صفحه فرود کمپین' : 'طراحی لندینگ پیج جدید' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isLandingDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <v-row>
            <v-col cols="12" md="8">
              <v-text-field
                v-model="landingForm.title"
                label="نام کمپین / صفحه فرود *"
                variant="outlined"
                density="compact"
                placeholder="مثلاً: جشنواره شگفت‌انگیز پاییزه"
                @blur="generateSlug"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="4">
              <v-text-field
                v-model="landingForm.slug"
                label="شناسه مسیر URL (Slug) *"
                variant="outlined"
                density="compact"
                dir="ltr"
                prefix="/landing/"
                placeholder="autumn-sale"
              ></v-text-field>
            </v-col>

            <!-- Hero Section Block -->
            <v-col cols="12">
              <v-card class="rounded-2xl border p-4 bg-slate-50 space-y-4">
                <div class="text-subtitle-2 font-weight-bold text-slate-800">بخش بالایی لندینگ (Hero Banner)</div>
                <v-row>
                  <v-col cols="12" md="6">
                    <v-text-field
                      v-model="landingForm.heroTitle"
                      label="تیتر بزرگ سربرگ (Hero Title)"
                      variant="outlined"
                      density="compact"
                      placeholder="شگفت‌انگیزترین تخفیف‌های سال را از دست ندهید!"
                    ></v-text-field>
                  </v-col>

                  <v-col cols="12" md="6">
                    <v-text-field
                      v-model="landingForm.heroSubtitle"
                      label="زیرعنوان سربرگ (Hero Subtitle)"
                      variant="outlined"
                      density="compact"
                      placeholder="تا ۷۰٪ تخفیف روی انواع مواد غذایی و ارسال رایگان"
                    ></v-text-field>
                  </v-col>

                  <v-col cols="12" md="8">
                    <div class="d-flex align-center gap-2">
                      <v-text-field
                        v-model="landingForm.heroImageUrl"
                        label="تصویر پس‌زمینه هیرو"
                        variant="outlined"
                        density="compact"
                        dir="ltr"
                        placeholder="/uploads/banners/..."
                      ></v-text-field>
                      <v-btn
                        color="primary"
                        variant="tonal"
                        size="small"
                        class="rounded-xl mt-[-22px]"
                        @click="isMediaPickerOpen = true"
                      >
                        انتخاب از رسانه
                      </v-btn>
                    </div>
                  </v-col>

                  <v-col cols="12" md="2">
                    <v-text-field
                      v-model="landingForm.ctaText"
                      label="متن دکمه CTA"
                      variant="outlined"
                      density="compact"
                      placeholder="خرید شگفت‌انگیزها"
                    ></v-text-field>
                  </v-col>

                  <v-col cols="12" md="2">
                    <v-text-field
                      v-model="landingForm.ctaUrl"
                      label="آدرس مقصد CTA"
                      variant="outlined"
                      density="compact"
                      dir="ltr"
                      placeholder="/products"
                    ></v-text-field>
                  </v-col>
                </v-row>
              </v-card>
            </v-col>

            <!-- Rich Content Editor -->
            <v-col cols="12">
              <RichTextEditor
                v-model="landingForm.contentHtml"
                label="بدنه و بلوک‌های محتوایی صفحه فرود *"
                min-height="260px"
              />
            </v-col>

            <!-- Publishing & SEO -->
            <v-col cols="12" md="6">
              <v-switch
                v-model="landingForm.isPublished"
                color="success"
                label="وضعیت انتشار عمومی صفحه فرود"
                density="compact"
                hide-details
              ></v-switch>
            </v-col>

            <v-col cols="12" md="6">
              <v-switch
                v-model="landingForm.robotsNoIndex"
                color="warning"
                label="عدم نمایه در موتورهای جستجو (NoIndex)"
                density="compact"
                hide-details
              ></v-switch>
            </v-col>
          </v-row>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isLandingDialogOpen = false">انصراف</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isSaving"
            prepend-icon="mdi-content-save"
            @click="saveLandingPage"
          >
            ذخیره صفحه فرود
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Preview Modal -->
    <v-dialog v-model="isPreviewOpen" max-width="850">
      <v-card v-if="previewLanding" class="rounded-3xl overflow-hidden" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            پیش‌نمایش لندینگ: {{ previewLanding.title }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isPreviewOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-0">
          <!-- Hero Simulation -->
          <div class="relative bg-gradient-to-l from-indigo-900 via-blue-900 to-slate-900 text-white p-12 text-center space-y-4">
            <span class="inline-block px-4 py-1 bg-blue-500/30 rounded-full text-xs font-bold text-blue-200">
              {{ previewLanding.title }}
            </span>
            <h2 class="text-3xl font-black text-white">{{ previewLanding.heroTitle || previewLanding.title }}</h2>
            <p v-if="previewLanding.heroSubtitle" class="text-slate-300 text-sm max-w-xl mx-auto">{{ previewLanding.heroSubtitle }}</p>
            <div v-if="previewLanding.ctaText" class="pt-2">
              <span class="px-6 py-2.5 bg-blue-600 text-white font-bold text-xs rounded-xl shadow-md inline-block">
                {{ previewLanding.ctaText }}
              </span>
            </div>
          </div>

          <!-- Body Content -->
          <div class="p-8 bg-white max-w-3xl mx-auto prose" v-html="previewLanding.contentHtml"></div>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر پس‌زمینه هیرو لندینگ"
      @select="onMediaSelected"
    />

    <!-- Delete Confirmation -->
    <ConfirmDialog
      v-model="isConfirmDeleteOpen"
      title="حذف صفحه فرود کمپین"
      :message="`آیا از حذف صفحه فرود «${landingToDelete?.title}» اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDelete"
    />
  </div>
</template>
