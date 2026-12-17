<script setup lang="ts">
import { ref, watch, onMounted } from 'vue'
import { resolveAssetUrl } from '@/services/api'
import MediaPickerModal from './MediaPickerModal.vue'

const props = defineProps<{
  modelValue: string
  label?: string
  placeholder?: string
  minHeight?: string
}>()

const emit = defineEmits<{
  (e: 'update:modelValue', value: string): void
}>()

const editorRef = ref<HTMLDivElement | null>(null)
const isSourceMode = ref(false)
const rawHtml = ref(props.modelValue || '')
const isMediaPickerOpen = ref(false)
const isLinkDialogOpen = ref(false)
const linkUrl = ref('')
const linkText = ref('')

onMounted(() => {
  if (editorRef.value) {
    editorRef.value.innerHTML = props.modelValue || ''
  }
})

watch(() => props.modelValue, (newVal) => {
  rawHtml.value = newVal || ''
  if (editorRef.value && editorRef.value.innerHTML !== newVal) {
    editorRef.value.innerHTML = newVal || ''
  }
})

const onInput = () => {
  if (editorRef.value) {
    const html = editorRef.value.innerHTML
    rawHtml.value = html
    emit('update:modelValue', html)
  }
}

const onRawHtmlInput = () => {
  emit('update:modelValue', rawHtml.value)
  if (editorRef.value) {
    editorRef.value.innerHTML = rawHtml.value
  }
}

const exec = (command: string, value: string | undefined = undefined) => {
  document.execCommand(command, false, value)
  onInput()
}

const formatBlock = (tag: string) => {
  document.execCommand('formatBlock', false, tag)
  onInput()
}

const openLinkDialog = () => {
  const selection = window.getSelection()
  linkText.value = selection ? selection.toString() : ''
  linkUrl.value = ''
  isLinkDialogOpen.value = true
}

const applyLink = () => {
  if (!linkUrl.value) return
  if (linkText.value && (!window.getSelection() || window.getSelection()?.isCollapsed)) {
    exec('insertHTML', `<a href="${linkUrl.value}" target="_blank" rel="noopener">${linkText.value}</a>`)
  } else {
    exec('createLink', linkUrl.value)
  }
  isLinkDialogOpen.value = false
}

const insertTable = () => {
  const tableHtml = `
    <table class="border-collapse border border-slate-300 w-full my-4">
      <thead>
        <tr class="bg-slate-100">
          <th class="border border-slate-300 p-2 text-right">عنوان ۱</th>
          <th class="border border-slate-300 p-2 text-right">عنوان ۲</th>
          <th class="border border-slate-300 p-2 text-right">عنوان ۳</th>
        </tr>
      </thead>
      <tbody>
        <tr>
          <td class="border border-slate-300 p-2">مقدار ۱</td>
          <td class="border border-slate-300 p-2">مقدار ۲</td>
          <td class="border border-slate-300 p-2">مقدار ۳</td>
        </tr>
      </tbody>
    </table>
  `
  exec('insertHTML', tableHtml)
}

const onMediaSelected = (media: { url: string; altText?: string }) => {
  const imgHtml = `<img src="${resolveAssetUrl(media.url)}" alt="${media.altText || ''}" class="rounded-xl my-4 max-w-full shadow-sm" />`
  exec('insertHTML', imgHtml)
}
</script>

<template>
  <div class="rich-text-editor-container border rounded-2xl overflow-hidden bg-white" dir="rtl">
    <div v-if="label" class="px-4 pt-3 pb-1 text-xs font-bold text-slate-700">
      {{ label }}
    </div>

    <!-- Toolbar -->
    <div class="editor-toolbar bg-slate-50 border-b p-2 d-flex flex-wrap align-center gap-1">
      <!-- Headings dropdown -->
      <v-menu>
        <template #activator="{ props: menuProps }">
          <v-btn v-bind="menuProps" size="small" variant="text" class="text-caption">
            پاراگراف / تیتر
            <v-icon end size="16">mdi-chevron-down</v-icon>
          </v-btn>
        </template>
        <v-list density="compact">
          <v-list-item @click="formatBlock('<p>')">
            <v-list-item-title class="text-body-2">متن معمولی (Paragraph)</v-list-item-title>
          </v-list-item>
          <v-list-item @click="formatBlock('<h2>')">
            <v-list-item-title class="text-h6 font-weight-bold">تیتر اصلی (H2)</v-list-item-title>
          </v-list-item>
          <v-list-item @click="formatBlock('<h3>')">
            <v-list-item-title class="text-subtitle-1 font-weight-bold">تیتر فرعی (H3)</v-list-item-title>
          </v-list-item>
          <v-list-item @click="formatBlock('<h4>')">
            <v-list-item-title class="text-subtitle-2 font-weight-bold">تیتر کوچک (H4)</v-list-item-title>
          </v-list-item>
          <v-list-item @click="formatBlock('<blockquote>')">
            <v-list-item-title class="text-caption">نقل قول (Blockquote)</v-list-item-title>
          </v-list-item>
          <v-list-item @click="formatBlock('<pre>')">
            <v-list-item-title class="font-mono text-caption">بلوک کد (Code block)</v-list-item-title>
          </v-list-item>
        </v-list>
      </v-menu>

      <v-divider vertical class="mx-1 my-1"></v-divider>

      <!-- Basic Formatting -->
      <v-btn icon="mdi-format-bold" size="x-small" variant="text" title="ضخیم" @click="exec('bold')"></v-btn>
      <v-btn icon="mdi-format-italic" size="x-small" variant="text" title="مورب" @click="exec('italic')"></v-btn>
      <v-btn icon="mdi-format-underline" size="x-small" variant="text" title="خط زیرین" @click="exec('underline')"></v-btn>
      <v-btn icon="mdi-format-strikethrough-variant" size="x-small" variant="text" title="خط خورده" @click="exec('strikeThrough')"></v-btn>

      <v-divider vertical class="mx-1 my-1"></v-divider>

      <!-- Lists -->
      <v-btn icon="mdi-format-list-bulleted" size="x-small" variant="text" title="لیست نقطه‌ای" @click="exec('insertUnorderedList')"></v-btn>
      <v-btn icon="mdi-format-list-numbered-rtl" size="x-small" variant="text" title="لیست شماره‌دار" @click="exec('insertOrderedList')"></v-btn>

      <v-divider vertical class="mx-1 my-1"></v-divider>

      <!-- Alignment -->
      <v-btn icon="mdi-format-align-right" size="x-small" variant="text" title="راست‌چین" @click="exec('justifyRight')"></v-btn>
      <v-btn icon="mdi-format-align-center" size="x-small" variant="text" title="وسط‌چین" @click="exec('justifyCenter')"></v-btn>
      <v-btn icon="mdi-format-align-left" size="x-small" variant="text" title="چپ‌چین" @click="exec('justifyLeft')"></v-btn>

      <v-divider vertical class="mx-1 my-1"></v-divider>

      <!-- Inserts -->
      <v-btn icon="mdi-link" size="x-small" variant="text" title="افزودن پیوند" @click="openLinkDialog"></v-btn>
      <v-btn icon="mdi-image-plus" size="x-small" variant="text" color="primary" title="افزودن تصویر از کتابخانه رسانه" @click="isMediaPickerOpen = true"></v-btn>
      <v-btn icon="mdi-table" size="x-small" variant="text" title="افزودن جدول" @click="insertTable"></v-btn>
      <v-btn icon="mdi-format-clear" size="x-small" variant="text" title="پاک‌سازی قالب‌بندی" @click="exec('removeFormat')"></v-btn>

      <v-spacer></v-spacer>

      <!-- Source Toggle -->
      <v-btn
        size="x-small"
        :variant="isSourceMode ? 'flat' : 'text'"
        :color="isSourceMode ? 'primary' : 'secondary'"
        prepend-icon="mdi-code-tags"
        class="text-caption font-mono"
        @click="isSourceMode = !isSourceMode"
      >
        {{ isSourceMode ? 'حالت بصری (Visual)' : 'کد HTML' }}
      </v-btn>
    </div>

    <!-- Visual Content Editable Area -->
    <div
      v-show="!isSourceMode"
      ref="editorRef"
      contenteditable="true"
      class="editor-content-area pa-4 focus:outline-none"
      :style="{ minHeight: minHeight || '240px' }"
      @input="onInput"
    ></div>

    <!-- Raw HTML Textarea -->
    <v-textarea
      v-show="isSourceMode"
      v-model="rawHtml"
      variant="plain"
      hide-details
      class="font-mono text-xs pa-2 bg-slate-900 text-emerald-400"
      :style="{ minHeight: minHeight || '240px' }"
      dir="ltr"
      @input="onRawHtmlInput"
    ></v-textarea>

    <!-- Link Dialog -->
    <v-dialog v-model="isLinkDialogOpen" max-width="420">
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar density="compact" color="surface" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-2 font-weight-bold">افزودن پیوند</v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isLinkDialogOpen = false"></v-btn>
        </v-toolbar>
        <v-card-text class="pa-4 space-y-3">
          <v-text-field
            v-model="linkText"
            label="متن پیوند"
            density="compact"
            variant="outlined"
          ></v-text-field>
          <v-text-field
            v-model="linkUrl"
            label="آدرس اینترنتی (URL)"
            placeholder="https://... یا /products"
            density="compact"
            variant="outlined"
            dir="ltr"
          ></v-text-field>
        </v-card-text>
        <v-card-actions class="pa-3 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="text" size="small" @click="isLinkDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" variant="flat" size="small" :disabled="!linkUrl" @click="applyLink">تأیید</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر برای درج در متن محتوا"
      @select="onMediaSelected"
    />
  </div>
</template>

<style scoped>
.editor-content-area {
  outline: none;
  line-height: 1.8;
  color: var(--fm-color-slate-800);
  font-family: inherit;
}

.editor-content-area :deep(h2) {
  font-size: 1.4rem;
  font-weight: 800;
  margin-top: 1.2rem;
  margin-bottom: 0.6rem;
  color: var(--fm-color-slate-900);
}

.editor-content-area :deep(h3) {
  font-size: 1.15rem;
  font-weight: 700;
  margin-top: 1rem;
  margin-bottom: 0.4rem;
  color: var(--fm-color-slate-800);
}

.editor-content-area :deep(p) {
  margin-bottom: 0.8rem;
}

.editor-content-area :deep(ul) {
  list-style-type: disc;
  padding-right: 1.5rem;
  margin-bottom: 0.8rem;
}

.editor-content-area :deep(ol) {
  list-style-type: decimal;
  padding-right: 1.5rem;
  margin-bottom: 0.8rem;
}

.editor-content-area :deep(blockquote) {
  border-right: 4px solid var(--fm-color-primary);
  background: var(--fm-color-slate-50);
  padding: 0.75rem 1rem;
  margin: 1rem 0;
  border-radius: 0 8px 8px 0;
  color: var(--fm-color-slate-700);
}

.editor-content-area :deep(table) {
  width: 100%;
  border-collapse: collapse;
  margin: 1rem 0;
}

.editor-content-area :deep(th),
.editor-content-area :deep(td) {
  border: 1px solid var(--fm-color-slate-200);
  padding: 8px 12px;
}

.editor-content-area :deep(th) {
  background: var(--fm-color-slate-100);
  font-weight: bold;
}

.editor-content-area :deep(img) {
  max-width: 100%;
  height: auto;
  border-radius: 12px;
  margin: 0.8rem 0;
}
</style>
