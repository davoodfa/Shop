<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { resolveAssetUrl } from '@/services/api'
import MediaPickerModal from '../MediaPickerModal.vue'

interface BannerItem {
  id: string
  title: string
  subtitle?: string
  badgeText?: string
  imageUrl: string
  mobileImageUrl?: string
  linkUrl: string
  altText?: string
  displayOrder: number
}

interface BannerGridConfig {
  slot?: string
  columns?: number
  aspectRatio?: '16/7' | '16/9' | '4/3' | '21/9'
  banners?: BannerItem[]
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const slot = ref('HomeMid')
const columns = ref(2)
const aspectRatio = ref<'16/7' | '16/9' | '4/3' | '21/9'>('16/7')
const banners = ref<BannerItem[]>([])

const isMediaPickerOpen = ref(false)
const activeBannerIdx = ref<number | null>(null)

const parseConfig = () => {
  try {
    const parsed: BannerGridConfig = JSON.parse(props.configJson || '{}')
    slot.value = parsed.slot || 'HomeMid'
    columns.value = parsed.columns || 2
    aspectRatio.value = parsed.aspectRatio || '16/7'
    banners.value = parsed.banners && parsed.banners.length > 0 ? parsed.banners : [
      {
        id: 'banner-1',
        title: 'میوه و سبزیجات تازه دستچین باغات مازندران و دماوند',
        subtitle: 'ضمانت بازگشت بی‌قیدوشرط کالا در صورت عدم رضایت',
        badgeText: 'تضمین ۱۰۰٪ تازگی',
        imageUrl: '/uploads/banners/banner-mid-fruits.webp',
        linkUrl: '/c/fresh-fruits',
        altText: 'میوه و سبزیجات دستچین روز',
        displayOrder: 1
      },
      {
        id: 'banner-2',
        title: 'خرید آسان خواربار، برنج طارم، روغن و پاستا',
        subtitle: 'ارسال سریع همراه با بسته‌بندی مقاوم و بهداشتی',
        badgeText: 'قیمت عمده مصرف‌کننده',
        imageUrl: '/uploads/banners/banner-mid-pantry.webp',
        linkUrl: '/c/rice-and-grains',
        altText: 'خرید آسان خواربار و مایحتاج روزانه',
        displayOrder: 2
      }
    ]
  } catch {
    banners.value = []
  }
}

onMounted(() => {
  parseConfig()
})

const updateConfig = () => {
  const config: BannerGridConfig = {
    slot: slot.value,
    columns: columns.value,
    aspectRatio: aspectRatio.value,
    banners: banners.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch([slot, columns, aspectRatio], updateConfig)

const addBanner = () => {
  banners.value.push({
    id: 'banner-' + Date.now(),
    title: 'عنوان بنر تبلیغاتی جدید',
    subtitle: 'توضیحات کوتاه بنر',
    badgeText: 'پیشنهاد ویژه',
    imageUrl: '/uploads/banners/banner-mid-fruits.webp',
    linkUrl: '/products',
    altText: 'بنر تبلیغاتی',
    displayOrder: banners.value.length + 1
  })
  updateConfig()
}

const removeBanner = (idx: number) => {
  banners.value.splice(idx, 1)
  updateConfig()
}

const openMediaPickerFor = (idx: number) => {
  activeBannerIdx.value = idx
  isMediaPickerOpen.value = true
}

const onMediaSelected = (media: { url: string; altText?: string }) => {
  if (activeBannerIdx.value !== null && banners.value[activeBannerIdx.value]) {
    banners.value[activeBannerIdx.value].imageUrl = media.url
    if (media.altText && !banners.value[activeBannerIdx.value].altText) {
      banners.value[activeBannerIdx.value].altText = media.altText
    }
  }
  isMediaPickerOpen.value = false
  updateConfig()
}
</script>

<template>
  <div class="banner-grid-editor space-y-6" dir="rtl">
    <!-- Grid Settings -->
    <v-card class="rounded-2xl border p-4 bg-slate-50">
      <div class="text-subtitle-2 font-weight-bold text-slate-800 mb-3">تنظیمات شبکه و اسلات بنرها</div>
      <v-row>
        <v-col cols="12" md="4">
          <v-select
            v-model="slot"
            :items="[
              { title: 'بنرهای میانی صفحه اول (HomeMid)', value: 'HomeMid' },
              { title: 'بنر بالای صفحه اول (HomeTop)', value: 'HomeTop' },
              { title: 'بنر انتهای صفحه اول (HomeBottom)', value: 'HomeBottom' },
              { title: 'سفارشی (Custom Slot)', value: 'Custom' }
            ]"
            label="اسلات تبلیغاتی"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <v-col cols="12" md="4">
          <v-select
            v-model="columns"
            :items="[
              { title: '۲ ستونه (پیشنهادی)', value: 2 },
              { title: '۳ ستونه', value: 3 },
              { title: '۴ ستونه', value: 4 },
              { title: 'تک بنر عریض (۱ ستونه)', value: 1 }
            ]"
            label="تعداد ستون‌های شبکه"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>

        <v-col cols="12" md="4">
          <v-select
            v-model="aspectRatio"
            :items="[
              { title: 'نسبت تصویر ۱۶:۷ (عریض استاندارد)', value: '16/7' },
              { title: 'نسبت تصویر ۱۶:۹', value: '16/9' },
              { title: 'نسبت تصویر ۴:۳', value: '4/3' },
              { title: 'نسبت تصویر ۲۱:۹ (فوق‌عریض)', value: '21/9' }
            ]"
            label="نسبت ابعاد کادر تصویر"
            density="compact"
            variant="outlined"
          ></v-select>
        </v-col>
      </v-row>
    </v-card>

    <!-- Banners List -->
    <div class="d-flex align-center justify-between">
      <div>
        <h3 class="text-subtitle-1 font-weight-bold text-slate-900">لیست بنرهای فعال در این بلوک ({{ banners.length }} بنر)</h3>
        <p class="text-caption text-slate-500">می‌توانید تصویر بنر، تیترها و آدرس هدایت کاربر را تعیین کنید.</p>
      </div>
      <v-btn
        color="primary"
        variant="tonal"
        prepend-icon="mdi-plus"
        class="rounded-xl"
        @click="addBanner"
      >
        افزودن بنر
      </v-btn>
    </div>

    <div v-for="(b, idx) in banners" :key="b.id" class="border rounded-2xl bg-white p-4 shadow-sm space-y-4">
      <div class="d-flex align-center justify-between border-b pb-3">
        <div class="d-flex align-center gap-2">
          <v-chip size="small" color="secondary" class="font-weight-bold">بنر #{{ idx + 1 }}</v-chip>
          <span class="font-weight-bold text-slate-800">{{ b.title || 'بنر بدون عنوان' }}</span>
        </div>
        <v-btn
          icon="mdi-delete"
          size="x-small"
          color="error"
          variant="text"
          @click="removeBanner(idx)"
        ></v-btn>
      </div>

      <v-row>
        <!-- Title & Subtitle -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="b.title"
            label="تیتر روی بنر *"
            density="compact"
            variant="outlined"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="6">
          <v-text-field
            v-model="b.subtitle"
            label="توضیح کوتاه یا زیرعنوان"
            density="compact"
            variant="outlined"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <!-- Image Selector -->
        <v-col cols="12" md="6">
          <div class="space-y-2">
            <div class="d-flex justify-between align-center">
              <span class="text-caption font-weight-bold text-slate-700">تصویر بنر (ابعاد بهینه: 1200x450 WebP) *</span>
              <v-btn size="x-small" color="primary" variant="text" prepend-icon="mdi-image-search" @click="openMediaPickerFor(idx)">
                انتخاب از رسانه
              </v-btn>
            </div>
            <div class="d-flex align-center gap-3">
              <div class="w-20 h-10 rounded-xl bg-slate-100 border overflow-hidden flex-shrink-0">
                <img v-if="b.imageUrl" :src="resolveAssetUrl(b.imageUrl)" class="w-full h-full object-cover" />
              </div>
              <v-text-field
                v-model="b.imageUrl"
                density="compact"
                variant="outlined"
                hide-details
                dir="ltr"
                @input="updateConfig"
              ></v-text-field>
            </div>
          </div>
        </v-col>

        <!-- Destination URL -->
        <v-col cols="12" md="3">
          <v-text-field
            v-model="b.linkUrl"
            label="آدرس مقصد کلیک (URL) *"
            density="compact"
            variant="outlined"
            dir="ltr"
            placeholder="/c/fresh-fruits"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <!-- Badge Text -->
        <v-col cols="12" md="3">
          <v-text-field
            v-model="b.badgeText"
            label="برچسب بالای بنر"
            density="compact"
            variant="outlined"
            placeholder="مثلاً: تضمین ۱۰۰٪ تازگی"
            @input="updateConfig"
          ></v-text-field>
        </v-col>
      </v-row>
    </div>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر بنر از کتابخانه رسانه"
      @select="onMediaSelected"
    />
  </div>
</template>
