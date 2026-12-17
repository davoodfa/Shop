<script setup lang="ts">
import { ref, watch, onMounted } from 'vue'
import { resolveAssetUrl } from '@/services/api'
import MediaPickerModal from '../MediaPickerModal.vue'

interface SlideItem {
  id: string
  title: string
  subtitle: string
  desktopImage: string
  mobileImage?: string
  imageAlt?: string
  ctaText?: string
  ctaUrl?: string
  displayOrder: number
  isActive: boolean
  startDate?: string
  endDate?: string
}

interface HeroSliderConfig {
  autoplay?: boolean
  intervalSeconds?: number
  slides?: SlideItem[]
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const autoplay = ref(true)
const intervalSeconds = ref(5)
const slides = ref<SlideItem[]>([])

const isMediaPickerOpen = ref(false)
const mediaTarget = ref<{ slideIndex: number; field: 'desktopImage' | 'mobileImage' } | null>(null)

// Parse initial config
const parseConfig = () => {
  try {
    const parsed: HeroSliderConfig = JSON.parse(props.configJson || '{}')
    autoplay.value = parsed.autoplay ?? true
    intervalSeconds.value = parsed.intervalSeconds ?? 5
    slides.value = parsed.slides && parsed.slides.length > 0 ? parsed.slides : [
      {
        id: 'slide-1',
        title: 'طراوت و تازگی مواد غذایی، هر روز در خانه شما',
        subtitle: 'ارسال اکسپرس زیر ۲ ساعت در تهران با بسته‌بندی بهداشتی',
        desktopImage: '/uploads/banners/banner-hero-fresh.webp',
        mobileImage: '/uploads/banners/banner-hero-fresh.webp',
        imageAlt: 'طراوت و تازگی مواد غذایی',
        ctaText: 'خرید فوری مایحتاج',
        ctaUrl: '/products',
        displayOrder: 1,
        isActive: true
      },
      {
        id: 'slide-2',
        title: 'جشنواره تخفیف‌های پروتئین و لبنیات',
        subtitle: 'تا ۳۰٪ تخفیف روی منتخب محصولات کاله، میهن و پگاه',
        desktopImage: '/uploads/banners/banner-hero-discount.webp',
        mobileImage: '/uploads/banners/banner-hero-discount.webp',
        imageAlt: 'جشنواره لبنیات و پروتئین',
        ctaText: 'مشاهده تخفیف‌ها',
        ctaUrl: '/c/dairy-and-eggs',
        displayOrder: 2,
        isActive: true
      }
    ]
  } catch {
    slides.value = []
  }
}

onMounted(() => {
  parseConfig()
})

const updateConfig = () => {
  const config: HeroSliderConfig = {
    autoplay: autoplay.value,
    intervalSeconds: intervalSeconds.value,
    slides: slides.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch([autoplay, intervalSeconds], updateConfig)

const addSlide = () => {
  slides.value.push({
    id: 'slide-' + Date.now(),
    title: 'عنوان اسلاید جدید',
    subtitle: 'توضیحات کوتاه اسلاید',
    desktopImage: '/uploads/banners/banner-hero-fresh.webp',
    imageAlt: 'تصویر اسلایدر',
    ctaText: 'مشاهده محصولات',
    ctaUrl: '/products',
    displayOrder: slides.value.length + 1,
    isActive: true
  })
  updateConfig()
}

const removeSlide = (idx: number) => {
  slides.value.splice(idx, 1)
  updateConfig()
}

const moveSlide = (idx: number, direction: 'up' | 'down') => {
  const targetIdx = direction === 'up' ? idx - 1 : idx + 1
  if (targetIdx < 0 || targetIdx >= slides.value.length) return
  const temp = slides.value[idx]
  slides.value[idx] = slides.value[targetIdx]
  slides.value[targetIdx] = temp
  // Update order numbers
  slides.value.forEach((s, i) => s.displayOrder = i + 1)
  updateConfig()
}

const openMediaFor = (slideIndex: number, field: 'desktopImage' | 'mobileImage') => {
  mediaTarget.value = { slideIndex, field }
  isMediaPickerOpen.value = true
}

const onMediaSelected = (media: { url: string; altText?: string }) => {
  if (mediaTarget.value) {
    const { slideIndex, field } = mediaTarget.value
    if (slides.value[slideIndex]) {
      slides.value[slideIndex][field] = media.url
      if (media.altText && !slides.value[slideIndex].imageAlt) {
        slides.value[slideIndex].imageAlt = media.altText
      }
    }
  }
  isMediaPickerOpen.value = false
  updateConfig()
}
</script>

<template>
  <div class="hero-slider-editor space-y-6" dir="rtl">
    <!-- Slider Behavior Settings -->
    <v-card class="rounded-2xl border p-4 bg-slate-50">
      <div class="text-subtitle-2 font-weight-bold text-slate-800 mb-3">تنظیمات رفتار اسلایدر</div>
      <div class="d-flex flex-wrap align-center gap-6">
        <v-switch
          v-model="autoplay"
          color="primary"
          label="پخش خودکار اسلایدها (Autoplay)"
          density="compact"
          hide-details
        ></v-switch>

        <v-text-field
          v-model.number="intervalSeconds"
          type="number"
          min="2"
          max="30"
          label="فاصله زمانی تعویض اسلاید (ثانیه)"
          density="compact"
          variant="outlined"
          style="max-width: 220px;"
          hide-details
        ></v-text-field>
      </div>
    </v-card>

    <!-- Slides List -->
    <div class="d-flex align-center justify-between">
      <div>
        <h3 class="text-subtitle-1 font-weight-bold text-slate-900">لیست اسلایدهای فعال ({{ slides.length }} اسلاید)</h3>
        <p class="text-caption text-slate-500">هر اسلاید می‌تواند تصویر دسکتاپ و موبایل، دکمه CTA و بازه تاریخ فعال داشته باشد.</p>
      </div>
      <v-btn
        color="primary"
        variant="tonal"
        prepend-icon="mdi-plus"
        class="rounded-xl"
        @click="addSlide"
      >
        افزودن اسلاید جدید
      </v-btn>
    </div>

    <div v-for="(slide, idx) in slides" :key="slide.id" class="border rounded-2xl bg-white p-4 shadow-sm space-y-4">
      <div class="d-flex align-center justify-between border-b pb-3">
        <div class="d-flex align-center gap-2">
          <v-chip size="small" color="primary" class="font-weight-bold">اسلاید #{{ idx + 1 }}</v-chip>
          <span class="font-weight-bold text-slate-800">{{ slide.title || 'بدون عنوان' }}</span>
        </div>

        <div class="d-flex align-center gap-1">
          <v-btn
            icon="mdi-arrow-up"
            size="x-small"
            variant="text"
            :disabled="idx === 0"
            @click="moveSlide(idx, 'up')"
          ></v-btn>
          <v-btn
            icon="mdi-arrow-down"
            size="x-small"
            variant="text"
            :disabled="idx === slides.length - 1"
            @click="moveSlide(idx, 'down')"
          ></v-btn>
          <v-switch
            v-model="slide.isActive"
            color="success"
            density="compact"
            hide-details
            class="ms-2"
            @change="updateConfig"
          ></v-switch>
          <v-btn
            icon="mdi-delete"
            size="x-small"
            color="error"
            variant="text"
            @click="removeSlide(idx)"
          ></v-btn>
        </div>
      </div>

      <v-row>
        <!-- Slide Title & Subtitle -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="slide.title"
            label="تیتر اصلی اسلاید *"
            density="compact"
            variant="outlined"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="6">
          <v-text-field
            v-model="slide.subtitle"
            label="زیرعنوان یا بج اسلاید"
            density="compact"
            variant="outlined"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <!-- Desktop Image -->
        <v-col cols="12" md="6">
          <div class="space-y-2">
            <div class="d-flex justify-between align-center">
              <span class="text-caption font-weight-bold text-slate-700">تصویر دسکتاپ (ابعاد بهینه: 1920x800) *</span>
              <v-btn size="x-small" color="primary" variant="text" prepend-icon="mdi-image-search" @click="openMediaFor(idx, 'desktopImage')">
                انتخاب از رسانه
              </v-btn>
            </div>
            <div class="d-flex align-center gap-3">
              <div class="w-20 h-12 rounded-xl bg-slate-100 border overflow-hidden flex-shrink-0">
                <img v-if="slide.desktopImage" :src="resolveAssetUrl(slide.desktopImage)" class="w-full h-full object-cover" />
              </div>
              <v-text-field
                v-model="slide.desktopImage"
                density="compact"
                variant="outlined"
                hide-details
                dir="ltr"
                @input="updateConfig"
              ></v-text-field>
            </div>
          </div>
        </v-col>

        <!-- Mobile Image -->
        <v-col cols="12" md="6">
          <div class="space-y-2">
            <div class="d-flex justify-between align-center">
              <span class="text-caption font-weight-bold text-slate-700">تصویر موبایل (اختیاری)</span>
              <v-btn size="x-small" color="secondary" variant="text" prepend-icon="mdi-image-search" @click="openMediaFor(idx, 'mobileImage')">
                انتخاب از رسانه
              </v-btn>
            </div>
            <div class="d-flex align-center gap-3">
              <div class="w-20 h-12 rounded-xl bg-slate-100 border overflow-hidden flex-shrink-0">
                <img v-if="slide.mobileImage" :src="resolveAssetUrl(slide.mobileImage)" class="w-full h-full object-cover" />
              </div>
              <v-text-field
                v-model="slide.mobileImage"
                density="compact"
                variant="outlined"
                hide-details
                dir="ltr"
                placeholder="خالی: استفاده از تصویر دسکتاپ"
                @input="updateConfig"
              ></v-text-field>
            </div>
          </div>
        </v-col>

        <!-- CTA Text & Link -->
        <v-col cols="12" md="4">
          <v-text-field
            v-model="slide.ctaText"
            label="متن دکمه اکشن (CTA)"
            density="compact"
            variant="outlined"
            placeholder="مثلاً: خرید فوری مایحتاج"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="4">
          <v-text-field
            v-model="slide.ctaUrl"
            label="آدرس مقصد دکمه (URL)"
            density="compact"
            variant="outlined"
            dir="ltr"
            placeholder="/products یا /c/dairy-and-eggs"
            @input="updateConfig"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="4">
          <v-text-field
            v-model="slide.imageAlt"
            label="متن جایگزین تصویر (Alt Text سئو)"
            density="compact"
            variant="outlined"
            @input="updateConfig"
          ></v-text-field>
        </v-col>
      </v-row>
    </div>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر اسلاید از کتابخانه رسانه"
      @select="onMediaSelected"
    />
  </div>
</template>
