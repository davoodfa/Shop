<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import RichTextEditor from '../RichTextEditor.vue'

interface CustomHtmlConfig {
  htmlContent?: string
}

const props = defineProps<{
  configJson: string
}>()

const emit = defineEmits<{
  (e: 'update:configJson', val: string): void
}>()

const htmlContent = ref('')

const parseConfig = () => {
  try {
    const parsed: CustomHtmlConfig = JSON.parse(props.configJson || '{}')
    htmlContent.value = parsed.htmlContent || ''
  } catch {
    htmlContent.value = ''
  }
}

onMounted(() => {
  parseConfig()
})

const updateConfig = () => {
  const config: CustomHtmlConfig = {
    htmlContent: htmlContent.value
  }
  emit('update:configJson', JSON.stringify(config))
}

watch(htmlContent, updateConfig)
</script>

<template>
  <div class="custom-html-editor space-y-4" dir="rtl">
    <div class="pa-4 bg-amber-50 rounded-2xl border border-amber-200 text-xs text-amber-900 leading-relaxed d-flex align-center gap-2">
      <v-icon color="amber-700">mdi-alert-circle-outline</v-icon>
      <span>
        کدهای HTML واردشده در این بخش قبل از نمایش عمومی در سایت با متد امنیتی سخت‌گیرانه پاک‌سازی می‌شوند تا از اجرای کدهای غیرمجاز جاوااسکریپت (XSS) جلوگیری شود.
      </span>
    </div>

    <RichTextEditor
      v-model="htmlContent"
      label="محتوای متنی / گرافیکی سکشن سفارشی"
      min-height="300px"
    />
  </div>
</template>
