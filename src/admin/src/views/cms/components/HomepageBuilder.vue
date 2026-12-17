<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

// Section Editors
import HeroSliderEditor from './sections/HeroSliderEditor.vue'
import FeaturedCategoriesEditor from './sections/FeaturedCategoriesEditor.vue'
import ProductCarouselEditor from './sections/ProductCarouselEditor.vue'
import BannerGridEditor from './sections/BannerGridEditor.vue'
import MagazineEditor from './sections/MagazineEditor.vue'
import ColdChainEditor from './sections/ColdChainEditor.vue'
import FeaturesGridEditor from './sections/FeaturesGridEditor.vue'
import CustomHtmlEditor from './sections/CustomHtmlEditor.vue'

interface AdminHomeSection {
  id: string
  sectionType: string
  title: string
  subtitle?: string
  configJson: string
  displayOrder: number
  isActive: boolean
  language: string
}

const sections = ref<AdminHomeSection[]>([])
const isLoading = ref(false)
const selectedLang = ref('fa')

// Add / Edit Modal
const isEditorDialogOpen = ref(false)
const isSaving = ref(false)
const sectionForm = ref<{
  id: string
  sectionType: string
  title: string
  subtitle: string
  configJson: string
  displayOrder: number
  isActive: boolean
  language: string
}>({
  id: '',
  sectionType: 'HeroSlider',
  title: '',
  subtitle: '',
  configJson: '{}',
  displayOrder: 1,
  isActive: true,
  language: 'fa'
})

// Section Preview Modal
const isPreviewDialogOpen = ref(false)
const previewingSection = ref<AdminHomeSection | null>(null)

// Delete Dialog
const isConfirmDeleteDialogOpen = ref(false)
const sectionToDelete = ref<AdminHomeSection | null>(null)
const isDeleting = ref(false)

const sectionTypeOptions = [
  { title: 'اسلایدر اصلی صفحه اول (Hero Slider)', value: 'HeroSlider', icon: 'mdi-view-carousel-outline' },
  { title: 'مزایای برجسته فروشگاه (Features Grid)', value: 'FeaturesGrid', icon: 'mdi-shield-check-outline' },
  { title: 'دسته‌بندی‌های برگزیده و محبوب (Featured Categories)', value: 'FeaturedCategories', icon: 'mdi-shape-outline' },
  { title: 'کاروسل و اسلایدر محصولات (Product Carousel)', value: 'ProductCarousel', icon: 'mdi-package-variant-closed' },
  { title: 'بنرهای تبلیغاتی میانی (Banner Grid)', value: 'BannerGrid', icon: 'mdi-image-multiple-outline' },
  { title: 'مجله و مقالات سلامت و تغذیه (Magazine / Blog)', value: 'Magazine', icon: 'mdi-newspaper-variant-outline' },
  { title: 'ناوگان یخچال‌دار و زنجیره سرمایش (Cold Chain Fleet)', value: 'ColdChain', icon: 'mdi-truck-snowflake' },
  { title: 'بخش متن یا کد سفارشی (Custom HTML Block)', value: 'CustomHtml', icon: 'mdi-code-tags' }
]

const getSectionTypeMeta = (type: string) => {
  return sectionTypeOptions.find(o => o.value === type) || {
    title: type,
    value: type,
    icon: 'mdi-view-dashboard-outline'
  }
}

const loadSections = async () => {
  isLoading.value = true
  try {
    const res = await api.get<AdminHomeSection[]>('/api/v1/admin/cms/home-sections', { lang: selectedLang.value })
    if (res) {
      sections.value = res.sort((a, b) => a.displayOrder - b.displayOrder)
    }
  } catch {
    sections.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadSections()
})

watch(selectedLang, () => {
  loadSections()
})

const openCreateSection = () => {
  sectionForm.value = {
    id: '',
    sectionType: 'HeroSlider',
    title: 'سکشن جدید',
    subtitle: '',
    configJson: '{}',
    displayOrder: sections.value.length + 1,
    isActive: true,
    language: selectedLang.value
  }
  isEditorDialogOpen.value = true
}

const openEditSection = (sec: AdminHomeSection) => {
  sectionForm.value = {
    id: sec.id,
    sectionType: sec.sectionType,
    title: sec.title,
    subtitle: sec.subtitle || '',
    configJson: sec.configJson || '{}',
    displayOrder: sec.displayOrder,
    isActive: sec.isActive,
    language: sec.language
  }
  isEditorDialogOpen.value = true
}

const saveSection = async () => {
  if (!sectionForm.value.title.trim()) {
    notify('لطفاً عنوان سکشن را وارد کنید.', 'error')
    return
  }

  isSaving.value = true
  try {
    if (sectionForm.value.id) {
      await api.put(`/api/v1/admin/cms/home-sections/${sectionForm.value.id}`, sectionForm.value)
      notify('سکشن صفحه اصلی با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/home-sections', sectionForm.value)
      notify('سکشن جدید با موفقیت اضافه شد.', 'success')
    }
    isEditorDialogOpen.value = false
    await loadSections()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ثبت سکشن.', 'error')
  } finally {
    isSaving.value = false
  }
}

const toggleSectionActive = async (sec: AdminHomeSection) => {
  try {
    await api.put(`/api/v1/admin/cms/home-sections/${sec.id}`, {
      sectionType: sec.sectionType,
      title: sec.title,
      subtitle: sec.subtitle,
      configJson: sec.configJson,
      displayOrder: sec.displayOrder,
      isActive: !sec.isActive,
      language: sec.language
    })
    sec.isActive = !sec.isActive
    notify(sec.isActive ? `سکشن «${sec.title}» فعال شد.` : `سکشن «${sec.title}» غیرفعال شد.`, 'success')
  } catch {
    notify('خطا در تغییر وضعیت فعال بودن سکشن.', 'error')
  }
}

const moveSection = async (idx: number, direction: 'up' | 'down') => {
  const targetIdx = direction === 'up' ? idx - 1 : idx + 1
  if (targetIdx < 0 || targetIdx >= sections.value.length) return

  const list = [...sections.value]
  const temp = list[idx]
  list[idx] = list[targetIdx]
  list[targetIdx] = temp

  // Update order items
  const payload = list.map((s, i) => ({
    id: s.id,
    displayOrder: i + 1
  }))

  try {
    await api.patch('/api/v1/admin/cms/home-sections/reorder', payload)
    notify('ترتیب بخش‌های صفحه اصلی با موفقیت ذخیره شد.', 'success')
    await loadSections()
  } catch {
    notify('خطا در ذخیره ترتیب جدید سکشن‌ها.', 'error')
  }
}

const duplicateSection = async (sec: AdminHomeSection) => {
  try {
    await api.post('/api/v1/admin/cms/home-sections', {
      sectionType: sec.sectionType,
      title: sec.title + ' (کپی)',
      subtitle: sec.subtitle,
      configJson: sec.configJson,
      displayOrder: sections.value.length + 1,
      isActive: false,
      language: sec.language
    })
    notify('سکشن با موفقیت تکثیر شد.', 'success')
    await loadSections()
  } catch {
    notify('خطا در تکثیر سکشن.', 'error')
  }
}

const openPreview = (sec: AdminHomeSection) => {
  previewingSection.value = sec
  isPreviewDialogOpen.value = true
}

const promptDelete = (sec: AdminHomeSection) => {
  sectionToDelete.value = sec
  isConfirmDeleteDialogOpen.value = true
}

const confirmDelete = async () => {
  if (!sectionToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/cms/home-sections/${sectionToDelete.value.id}`)
    notify('سکشن با موفقیت حذف شد.', 'success')
    isConfirmDeleteDialogOpen.value = false
    await loadSections()
  } catch {
    notify('خطا در حذف سکشن.', 'error')
  } finally {
    isDeleting.value = false
  }
}
</script>

<template>
  <div class="homepage-builder" dir="rtl">
    <!-- Header Controls -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-view-dashboard-edit-outline</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">سازنده ساختاریافته صفحه اصلی (Homepage Builder)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            مدیریت ماژولار بخش‌های صفحه اول، بازچینی ترتیب نمایش (اسلایدر، دسته‌ها، تخفیف‌ها، بنرها، مجله، ناوگان سرمایش) با ویرایشگر اختصاصی هر بخش.
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            prepend-icon="mdi-plus"
            class="rounded-xl px-5"
            @click="openCreateSection"
          >
            افزودن سکشن جدید
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <!-- Language & Stats -->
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
          تعداد کل بخش‌ها: <strong>{{ sections.length }}</strong> بلوک
        </span>
      </div>
    </v-card>

    <!-- Sections Ordered Cards List -->
    <div v-if="isLoading" class="d-flex flex-column align-center justify-center py-20">
      <v-progress-circular indeterminate color="primary" size="48"></v-progress-circular>
      <span class="text-caption text-slate-500 mt-4">در حال دریافت سکشن‌های صفحه اصلی...</span>
    </div>

    <div v-else-if="sections.length === 0" class="text-center py-20 bg-white rounded-2xl border">
      <v-icon size="64" color="slate-300">mdi-view-dashboard-outline</v-icon>
      <div class="text-subtitle-1 font-weight-bold text-slate-700 mt-2">سکشنی یافت نشد</div>
      <p class="text-caption text-slate-400 mt-1">صفحه اول در حال حاضر سکشن فعالی ندارد.</p>
    </div>

    <div v-else class="space-y-4">
      <div
        v-for="(sec, idx) in sections"
        :key="sec.id"
        class="border rounded-2xl bg-white p-4 shadow-sm transition-all hover:shadow-md flex flex-col md:flex-row md:items-center justify-between gap-4"
        :class="{ 'border-primary/40 bg-slate-50/50': !sec.isActive }"
      >
        <!-- Left: Order & Meta -->
        <div class="d-flex align-center gap-3">
          <!-- Reorder Buttons -->
          <div class="d-flex flex-column align-center">
            <v-btn
              icon="mdi-chevron-up"
              size="x-small"
              variant="text"
              :disabled="idx === 0"
              @click="moveSection(idx, 'up')"
            ></v-btn>
            <span class="text-xs font-mono font-bold text-slate-500">{{ sec.displayOrder }}</span>
            <v-btn
              icon="mdi-chevron-down"
              size="x-small"
              variant="text"
              :disabled="idx === sections.length - 1"
              @click="moveSection(idx, 'down')"
            ></v-btn>
          </div>

          <!-- Section Icon -->
          <div class="w-12 h-12 rounded-2xl bg-primary-50 text-primary d-flex align-center justify-center flex-shrink-0 shadow-sm">
            <v-icon size="24">{{ getSectionTypeMeta(sec.sectionType).icon }}</v-icon>
          </div>

          <!-- Titles -->
          <div>
            <div class="d-flex align-center gap-2">
              <h3 class="text-base font-bold text-slate-900">{{ sec.title }}</h3>
              <v-chip size="x-small" variant="tonal" color="primary">
                {{ getSectionTypeMeta(sec.sectionType).title.split('(')[0].trim() }}
              </v-chip>
              <v-chip
                size="x-small"
                :color="sec.isActive ? 'success' : 'slate'"
                variant="flat"
                class="font-weight-bold"
              >
                {{ sec.isActive ? 'فعال و نمایان' : 'پنهان' }}
              </v-chip>
            </div>
            <p v-if="sec.subtitle" class="text-xs text-slate-500 mt-0.5 line-clamp-1">
              {{ sec.subtitle }}
            </p>
          </div>
        </div>

        <!-- Right: Actions -->
        <div class="d-flex align-center gap-2 self-end md:self-center">
          <!-- Visibility Switch -->
          <v-switch
            :model-value="sec.isActive"
            color="success"
            density="compact"
            hide-details
            class="me-2"
            @change="toggleSectionActive(sec)"
          ></v-switch>

          <v-btn
            size="small"
            variant="tonal"
            color="secondary"
            prepend-icon="mdi-eye"
            class="rounded-xl text-caption"
            @click="openPreview(sec)"
          >
            پیش‌نمایش
          </v-btn>

          <v-btn
            size="small"
            variant="flat"
            color="primary"
            prepend-icon="mdi-pencil"
            class="rounded-xl text-caption font-weight-bold"
            @click="openEditSection(sec)"
          >
            ویرایش محتوا
          </v-btn>

          <v-menu>
            <template #activator="{ props: menuProps }">
              <v-btn icon="mdi-dots-vertical" size="small" variant="text" v-bind="menuProps"></v-btn>
            </template>
            <v-list density="compact">
              <v-list-item prepend-icon="mdi-content-copy" @click="duplicateSection(sec)">
                <v-list-item-title class="text-caption">تکثیر سکشن (Duplicate)</v-list-item-title>
              </v-list-item>
              <v-list-item prepend-icon="mdi-delete" color="error" @click="promptDelete(sec)">
                <v-list-item-title class="text-caption text-error font-weight-bold">حذف سکشن</v-list-item-title>
              </v-list-item>
            </v-list>
          </v-menu>
        </div>
      </div>
    </div>

    <!-- Section Editor Dialog -->
    <v-dialog v-model="isEditorDialogOpen" max-width="980" scrollable persistent>
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">{{ getSectionTypeMeta(sectionForm.sectionType).icon }}</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold text-slate-800">
            {{ sectionForm.id ? `ویرایش ${getSectionTypeMeta(sectionForm.sectionType).title}` : 'افزودن سکشن جدید' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isEditorDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <v-row class="mb-4">
            <!-- Section Type -->
            <v-col cols="12" md="4">
              <v-select
                v-model="sectionForm.sectionType"
                :items="sectionTypeOptions"
                item-title="title"
                item-value="value"
                label="نوع سکشن صفحه اول *"
                variant="outlined"
                density="compact"
                :disabled="!!sectionForm.id"
              ></v-select>
            </v-col>

            <!-- Section Title -->
            <v-col cols="12" md="4">
              <v-text-field
                v-model="sectionForm.title"
                label="عنوان سکشن *"
                variant="outlined"
                density="compact"
                placeholder="مثلاً: جدیدترین محصولات دستچین روز"
              ></v-text-field>
            </v-col>

            <!-- Section Subtitle -->
            <v-col cols="12" md="4">
              <v-text-field
                v-model="sectionForm.subtitle"
                label="زیرعنوان یا توضیح کوتاه"
                variant="outlined"
                density="compact"
                placeholder="توضیح کوتاه زیر عنوان"
              ></v-text-field>
            </v-col>
          </v-row>

          <v-divider class="my-4"></v-divider>

          <!-- DEDICATED SECTION-SPECIFIC EDITOR -->
          <div>
            <HeroSliderEditor
              v-if="sectionForm.sectionType === 'HeroSlider'"
              v-model:config-json="sectionForm.configJson"
            />

            <FeaturedCategoriesEditor
              v-else-if="sectionForm.sectionType === 'FeaturedCategories'"
              v-model:config-json="sectionForm.configJson"
            />

            <ProductCarouselEditor
              v-else-if="sectionForm.sectionType === 'ProductCarousel'"
              v-model:config-json="sectionForm.configJson"
            />

            <BannerGridEditor
              v-else-if="sectionForm.sectionType === 'BannerGrid'"
              v-model:config-json="sectionForm.configJson"
            />

            <MagazineEditor
              v-else-if="sectionForm.sectionType === 'Magazine'"
              v-model:config-json="sectionForm.configJson"
            />

            <ColdChainEditor
              v-else-if="sectionForm.sectionType === 'ColdChain'"
              v-model:config-json="sectionForm.configJson"
            />

            <FeaturesGridEditor
              v-else-if="sectionForm.sectionType === 'FeaturesGrid'"
              v-model:config-json="sectionForm.configJson"
            />

            <CustomHtmlEditor
              v-else-if="sectionForm.sectionType === 'CustomHtml'"
              v-model:config-json="sectionForm.configJson"
            />

            <div v-else class="pa-4 bg-slate-50 rounded-xl border">
              <v-textarea
                v-model="sectionForm.configJson"
                label="پیکربندی خام JSON"
                variant="outlined"
                density="compact"
                dir="ltr"
              ></v-textarea>
            </div>
          </div>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-between border-t">
          <div class="d-flex align-center gap-4">
            <v-switch
              v-model="sectionForm.isActive"
              color="success"
              label="سکشن فعال باشد"
              density="compact"
              hide-details
            ></v-switch>
          </div>

          <div class="d-flex gap-2">
            <v-btn variant="outlined" color="secondary" @click="isEditorDialogOpen = false">انصراف</v-btn>
            <v-btn
              color="primary"
              variant="flat"
              :loading="isSaving"
              prepend-icon="mdi-content-save"
              @click="saveSection"
            >
              ذخیره تغییرات سکشن
            </v-btn>
          </div>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Preview Modal -->
    <v-dialog v-model="isPreviewDialogOpen" max-width="850">
      <v-card v-if="previewingSection" class="rounded-3xl overflow-hidden" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            پیش‌نمایش پیکربندی سکشن: {{ previewingSection.title }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isPreviewDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6 bg-slate-50">
          <div class="bg-white p-6 rounded-2xl border space-y-4">
            <div class="d-flex align-center justify-between border-b pb-3">
              <div>
                <span class="text-xs font-bold text-primary">{{ getSectionTypeMeta(previewingSection.sectionType).title }}</span>
                <h3 class="text-xl font-bold text-slate-900 mt-1">{{ previewingSection.title }}</h3>
                <p v-if="previewingSection.subtitle" class="text-xs text-slate-500 mt-1">{{ previewingSection.subtitle }}</p>
              </div>
              <v-chip size="small" :color="previewingSection.isActive ? 'success' : 'slate'">
                {{ previewingSection.isActive ? 'نمایش در فروشگاه' : 'پنهان' }}
              </v-chip>
            </div>

            <!-- Configuration JSON summary -->
            <div>
              <div class="text-caption font-weight-bold text-slate-700 mb-2">اطلاعات ساختاری و مقادیر ذخیره‌شده (Config):</div>
              <pre class="bg-slate-900 text-emerald-400 p-4 rounded-xl text-xs overflow-x-auto font-mono" dir="ltr">{{ JSON.stringify(JSON.parse(previewingSection.configJson || '{}'), null, 2) }}</pre>
            </div>
          </div>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Delete Confirmation -->
    <ConfirmDialog
      v-model="isConfirmDeleteDialogOpen"
      title="حذف سکشن صفحه اصلی"
      :message="`آیا از حذف سکشن «${sectionToDelete?.title}» از صفحه اصلی فروشگاه اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDelete"
    />
  </div>
</template>
