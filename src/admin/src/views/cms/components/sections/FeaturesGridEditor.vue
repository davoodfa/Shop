<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'

interface BenefitItem {
  id: string
  title: string
  description: string
  icon: string
}

interface FeaturesGridConfig {
  items?: BenefitItem[]
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const items = ref<BenefitItem[]>([])

const parseConfig = () => {
  try {
    const parsed: FeaturesGridConfig = JSON.parse(props.configJson || '{}')
    items.value = parsed.items && parsed.items.length > 0 ? parsed.items : [
      {
        id: 'f1',
        title: 'ارسال اکسپرس زیر ۲ ساعت',
        description: 'با ناوگان اختصاصی و کانتینرهای خنک‌کننده در تهران',
        icon: 'mdi-truck-fast-outline'
      },
      {
        id: 'f2',
        title: 'تضمین ۱۰۰٪ سلامت و تازگی',
        description: 'دستچین روز از بهترین باغات با کنترل کیفی دقیق',
        icon: 'mdi-leaf'
      },
      {
        id: 'f3',
        title: 'ضمانت بازگشت بی‌قیدوشرط',
        description: 'امکان مرجوعی کالا در زمان تحویل در صورت عدم رضایت',
        icon: 'mdi-backup-restore'
      },
      {
        id: 'f4',
        title: 'پرداخت امن و سریع',
        description: 'از طریق درگاه بانکی شاپرک یا پرداخت در محل با کارتخوان',
        icon: 'mdi-credit-card-check-outline'
      }
    ]
  } catch {
    items.value = []
  }
}

onMounted(() => {
  parseConfig()
})

const updateConfig = () => {
  const config: FeaturesGridConfig = {
    items: items.value
  }
  emit('update:configJson', JSON.stringify(config))
}

const addItem = () => {
  items.value.push({
    id: 'f' + Date.now(),
    title: 'مزیت جدید',
    description: 'توضیحات مزیت فروشگاه',
    icon: 'mdi-star-outline'
  })
  updateConfig()
}

const removeItem = (idx: number) => {
  items.value.splice(idx, 1)
  updateConfig()
}
</script>

<template>
  <div class="features-grid-editor space-y-4" dir="rtl">
    <div class="d-flex align-center justify-between">
      <div>
        <h4 class="text-subtitle-1 font-weight-bold text-slate-800">آیتم‌های مزایای فروشگاه (Store Benefits)</h4>
        <p class="text-caption text-slate-500">نشانک‌ها و مزایای برجسته اعتماد مشتری (ارسال سریع، ضمانت تازگی و...)</p>
      </div>
      <v-btn
        color="primary"
        variant="tonal"
        size="small"
        prepend-icon="mdi-plus"
        class="rounded-xl"
        @click="addItem"
      >
        افزودن مزیت جدید
      </v-btn>
    </div>

    <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
      <div v-for="(item, idx) in items" :key="item.id" class="border rounded-2xl p-4 bg-white shadow-sm space-y-3">
        <div class="d-flex align-center justify-between">
          <div class="d-flex align-center gap-2">
            <v-icon color="primary">{{ item.icon || 'mdi-star' }}</v-icon>
            <span class="font-weight-bold text-slate-800 text-sm">مزیت #{{ idx + 1 }}</span>
          </div>
          <v-btn icon="mdi-delete" size="x-small" color="error" variant="text" @click="removeItem(idx)"></v-btn>
        </div>

        <v-text-field
          v-model="item.title"
          label="عنوان مزیت *"
          density="compact"
          variant="outlined"
          @input="updateConfig"
        ></v-text-field>

        <v-text-field
          v-model="item.description"
          label="شرح کوتاه مزیت *"
          density="compact"
          variant="outlined"
          @input="updateConfig"
        ></v-text-field>

        <v-text-field
          v-model="item.icon"
          label="کد آیکون MDI"
          density="compact"
          variant="outlined"
          dir="ltr"
          placeholder="mdi-truck-fast-outline"
          @input="updateConfig"
        ></v-text-field>
      </div>
    </div>
  </div>
</template>
