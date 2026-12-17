<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import MediaPickerModal from '../MediaPickerModal.vue'

interface ColdChainConfig {
  badgeText?: string
  description?: string
  ctaText?: string
  ctaUrl?: string
  bgStyle?: 'dark' | 'blue' | 'emerald' | 'gradient'
  icon?: string
  imageUrl?: string
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const badgeText = ref('ناوگان یخچال‌دار و زنجیره سرمایش')
const description = ref('تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی در بسته‌بندی‌های ایزوله حرارتی با یخ خشک اختصاصی و با خودروهای مجهز به یخچال حمل می‌شوند تا تازگی محصول همانند لحظه خروج از خط تولید حفظ شود.')
const ctaText = ref('شروع خرید سوپرمارکتی')
const ctaUrl = ref('/products')
const bgStyle = ref<'dark' | 'blue' | 'emerald' | 'gradient'>('dark')
const icon = ref('mdi-truck-snowflake')
const imageUrl = ref('')

const isMediaPickerOpen = ref(false)

const parseConfig = () => {
  try {
    const parsed: ColdChainConfig = JSON.parse(props.configJson || '{}')
    badgeText.value = parsed.badgeText || 'ناوگان یخچال‌دار و زنجیره سرمایش'
    description.value = parsed.description || 'تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی در بسته‌بندی‌های ایزوله حرارتی با یخ خشک اختصاصی و با خودروهای مجهز به یخچال حمل می‌شوند تا تازگی محصول همانند لحظه خروج از خط تولید حفظ شود.'
    ctaText.value = parsed.ctaText || 'شروع خرید سوپرمارکتی'
    ctaUrl.value = parsed.ctaUrl || '/products'
    bgStyle.value = parsed.bgStyle || 'dark'
    icon.value = parsed.icon || 'mdi-truck-snowflake'
    imageUrl.value = parsed.imageUrl || ''
  } catch {
    // defaults
  }
}

onMounted(() => {
  parseConfig()
})

const updateConfig = () => {
  const config: ColdChainConfig = {
    badgeText: badgeText.value,
    description: description.value,
    ctaText: ctaText.value,
    ctaUrl: ctaUrl.value,
    bgStyle: bgStyle.value,
    icon: icon.value,
    imageUrl: imageUrl.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch([badgeText, description, ctaText, ctaUrl, bgStyle, icon, imageUrl], updateConfig)

const onMediaSelected = (media: { url: string }) => {
  imageUrl.value = media.url
  isMediaPickerOpen.value = false
  updateConfig()
}
</script>

<template>
  <div class="cold-chain-editor space-y-6" dir="rtl">
    <v-card class="rounded-2xl border p-4 bg-slate-50">
      <div class="text-subtitle-2 font-weight-bold text-slate-800 mb-3">
        تنظیمات بخش «ناوگان یخچال‌دار و زنجیره سرمایش»
      </div>

      <v-row>
        <!-- Badge -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="badgeText"
            label="متن نشانک اختصاصی بالای عنوان"
            variant="outlined"
            density="compact"
            placeholder="ناوگان یخچال‌دار و زنجیره سرمایش"
          ></v-text-field>
        </v-col>

        <!-- Background Style -->
        <v-col cols="12" md="6">
          <v-select
            v-model="bgStyle"
            :items="[
              { title: 'طیف تیره سوپرمارکت (Dark Slate - استاندارد)', value: 'dark' },
              { title: 'طیف سرمایشی آبی اقیانوسی (Cold Blue)', value: 'blue' },
              { title: 'طیف سبز ارگانیک مزارع (Fresh Emerald)', value: 'emerald' },
              { title: 'گرادیانت بنفش نیلی مدرن (Gradient)', value: 'gradient' }
            ]"
            label="تم رنگ پس‌زمینه کادر"
            variant="outlined"
            density="compact"
          ></v-select>
        </v-col>

        <!-- Description -->
        <v-col cols="12">
          <v-textarea
            v-model="description"
            label="متن توضیحات زنجیره سرمایش و ارسال مطمئن *"
            rows="3"
            variant="outlined"
            density="compact"
            placeholder="تمامی اقلام پروتئینی، بستنی، فرآورده‌های شیری و گوشتی..."
          ></v-textarea>
        </v-col>

        <!-- CTA Text & URL -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="ctaText"
            label="متن دکمه خرید سریع (CTA)"
            variant="outlined"
            density="compact"
            placeholder="شروع خرید سوپرمارکتی"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="6">
          <v-text-field
            v-model="ctaUrl"
            label="آدرس مقصد دکمه (URL)"
            variant="outlined"
            density="compact"
            dir="ltr"
            placeholder="/products"
          ></v-text-field>
        </v-col>

        <!-- Icon or Image -->
        <v-col cols="12" md="6">
          <v-text-field
            v-model="icon"
            label="کد آیکون وکتور (MDI)"
            variant="outlined"
            density="compact"
            dir="ltr"
            placeholder="mdi-truck-snowflake"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="6">
          <div class="d-flex align-center gap-2">
            <v-text-field
              v-model="imageUrl"
              label="آدرس تصویر یا لوگو (اختیاری)"
              variant="outlined"
              density="compact"
              dir="ltr"
              placeholder="/uploads/..."
            ></v-text-field>
            <v-btn
              color="primary"
              variant="tonal"
              size="small"
              class="rounded-xl mt-[-22px]"
              @click="isMediaPickerOpen = true"
            >
              انتخاب
            </v-btn>
          </div>
        </v-col>
      </v-row>
    </v-card>

    <!-- Visual Preview Card -->
    <div
      class="rounded-3xl p-6 text-white relative overflow-hidden flex flex-col md:flex-row items-center justify-between gap-6 shadow-md"
      :class="{
        'bg-slate-900': bgStyle === 'dark',
        'bg-gradient-to-r from-blue-950 via-primary-950 to-slate-900': bgStyle === 'blue',
        'bg-gradient-to-r from-emerald-950 via-green-900 to-slate-900': bgStyle === 'emerald',
        'bg-gradient-to-r from-indigo-950 via-purple-950 to-slate-900': bgStyle === 'gradient'
      }"
    >
      <div class="space-y-2 z-10 max-w-xl">
        <div class="inline-flex items-center gap-1 px-3 py-1 bg-white/20 rounded-full text-xs font-bold text-white">
          <v-icon size="14" class="me-1">mdi-snowflake</v-icon>
          <span>{{ badgeText }}</span>
        </div>
        <h4 class="text-xl font-bold text-white">سفارش شما چگونه خنک و تازه به دستتان می‌رسد؟</h4>
        <p class="text-xs text-slate-300 leading-relaxed">{{ description }}</p>
      </div>

      <div class="z-10 flex-shrink-0">
        <button type="button" class="px-6 py-2.5 bg-primary text-white text-xs font-bold rounded-xl shadow-lg">
          {{ ctaText }}
        </button>
      </div>
    </div>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر ناوگان سرمایش از کتابخانه رسانه"
      @select="onMediaSelected"
    />
  </div>
</template>
