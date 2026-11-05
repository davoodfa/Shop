<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

interface NotificationTemplateItem {
  id: string
  type: string
  channel: string
  subjectTemplate: string
  bodyTemplate: string
  language: string
  isActive: boolean
}

interface NotificationLogItem {
  id: string
  channel: string
  recipient: string
  subject: string
  body: string
  isSuccess: boolean
  errorMessage?: string
  sentAtUtc: string
}

const activeTab = ref('templates')
const isLoading = ref(false)
const templates = ref<NotificationTemplateItem[]>([])
const logs = ref<NotificationLogItem[]>([])

// Create / Edit Template Dialog
const isTemplateDialogOpen = ref(false)
const isEditing = ref(false)
const editingTemplateId = ref<string | null>(null)
const templateForm = ref({
  type: 'OrderPlaced',
  channel: 'Sms',
  subjectTemplate: '',
  bodyTemplate: '',
  language: 'fa',
  isActive: true
})
const isSaving = ref(false)

// Test Send Dialog
const isTestSendDialogOpen = ref(false)
const testForm = ref({
  channel: 'Sms',
  recipient: '09120000000',
  type: 'OrderPlaced'
})
const isSendingTest = ref(false)

const loadTemplates = async () => {
  isLoading.value = true
  try {
    templates.value = await api.get<NotificationTemplateItem[]>('/api/v1/admin/notifications/templates') || []
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری قالب‌ها', 'error')
  } finally {
    isLoading.value = false
  }
}

const loadLogs = async () => {
  isLoading.value = true
  try {
    logs.value = await api.get<NotificationLogItem[]>('/api/v1/admin/notifications/logs') || []
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری سوابق پیام‌ها', 'error')
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadTemplates()
})

const handleTabChange = (val: string) => {
  if (val === 'templates') loadTemplates()
  else if (val === 'logs') loadLogs()
}

const openCreateDialog = () => {
  isEditing.value = false
  editingTemplateId.value = null
  templateForm.value = {
    type: 'OrderPlaced',
    channel: 'Sms',
    subjectTemplate: 'سفارش جدید شما در فروشگاه',
    bodyTemplate: 'مشتری گرامی {CustomerName}، سفارش شما با شناسه {OrderId} با مبلغ {TotalAmount} تومان ثبت گردید.',
    language: 'fa',
    isActive: true
  }
  isTemplateDialogOpen.value = true
}

const openEditDialog = (t: NotificationTemplateItem) => {
  isEditing.value = true
  editingTemplateId.value = t.id
  templateForm.value = {
    type: t.type,
    channel: t.channel,
    subjectTemplate: t.subjectTemplate,
    bodyTemplate: t.bodyTemplate,
    language: t.language,
    isActive: t.isActive
  }
  isTemplateDialogOpen.value = true
}

const saveTemplate = async () => {
  isSaving.value = true
  try {
    if (isEditing.value && editingTemplateId.value) {
      await api.put(`/api/v1/admin/notifications/templates/${editingTemplateId.value}`, templateForm.value)
      notify('قالب پیام با موفقیت به‌روزرسانی شد.', 'success')
    } else {
      await api.post('/api/v1/admin/notifications/templates', templateForm.value)
      notify('قالب پیام جدید ایجاد گردید.', 'success')
    }
    isTemplateDialogOpen.value = false
    await loadTemplates()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره قالب پیام', 'error')
  } finally {
    isSaving.value = false
  }
}

const deleteTemplate = async (t: NotificationTemplateItem) => {
  if (!confirm(`آیا از حذف قالب ${t.type} (${t.channel}) اطمینان دارید؟`)) return
  try {
    await api.delete(`/api/v1/admin/notifications/templates/${t.id}`)
    notify('قالب حذف شد.', 'success')
    await loadTemplates()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف قالب', 'error')
  }
}

const sendTestNotification = async () => {
  isSendingTest.value = true
  try {
    await api.post('/api/v1/admin/notifications/test-send', testForm.value)
    notify(`پیامک/ایمیل تستی با موفقیت به شماره/آدرس ${testForm.value.recipient} شبیه‌سازی و ارسال شد.`, 'success')
    isTestSendDialogOpen.value = false
    if (activeTab.value === 'logs') await loadLogs()
  } catch (err: any) {
    notify(err.message || 'خطا در ارسال پیام تستی', 'error')
  } finally {
    isSendingTest.value = false
  }
}

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleString('fa-IR')
  } catch {
    return iso
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">قالب‌ها و سیستم اطلاع‌رسانی (SMS & Email)</h1>
        <p class="text-caption text-grey">مدیریت الگوهای پیامکی و ایمیلی، رهگیری گزارش‌های ارسال و تست درگاه‌ها</p>
      </div>

      <div class="d-flex align-center gap-2">
        <v-btn
          color="secondary"
          variant="outlined"
          prepend-icon="mdi-send-check"
          rounded="xl"
          @click="isTestSendDialogOpen = true"
        >
          تست ارسال پیام
        </v-btn>
        <v-btn
          color="primary"
          variant="elevated"
          prepend-icon="mdi-plus"
          rounded="xl"
          @click="openCreateDialog"
        >
          تعریف قالب جدید
        </v-btn>
      </div>
    </div>

    <!-- Tabs -->
    <v-tabs v-model="activeTab" color="primary" class="border-b" @update:model-value="handleTabChange">
      <v-tab value="templates" prepend-icon="mdi-text-box-multiple-outline">قالب‌های پیام سیستم</v-tab>
      <v-tab value="logs" prepend-icon="mdi-history">سوابق و لاگ‌های ارسال</v-tab>
    </v-tabs>

    <!-- Templates Tab -->
    <v-card v-if="activeTab === 'templates'" elevation="2" rounded="xl" class="mt-4">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">رویداد / نوع قالب</th>
            <th class="text-right">کانال ارسال</th>
            <th class="text-right">موضوع پیام</th>
            <th class="text-right">متن الگو (Template Body)</th>
            <th class="text-right">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="6" class="text-center py-6">در حال بارگذاری...</td>
          </tr>
          <tr v-else-if="templates.length === 0">
            <td colspan="6" class="text-center py-6 text-grey">هیچ قالبی تعریف نشده است.</td>
          </tr>
          <tr v-for="t in templates" :key="t.id">
            <td class="font-weight-bold text-slate-800">{{ t.type }}</td>
            <td>
              <v-chip size="small" :color="t.channel === 'Sms' ? 'blue-darken-1' : 'purple-darken-1'" variant="tonal">
                <v-icon start :icon="t.channel === 'Sms' ? 'mdi-message-text' : 'mdi-email'"></v-icon>
                {{ t.channel === 'Sms' ? 'پیامک (SMS)' : 'ایمیل (Email)' }}
              </v-chip>
            </td>
            <td class="text-caption font-weight-medium">{{ t.subjectTemplate || '—' }}</td>
            <td class="text-caption text-slate-600 max-w-md font-mono" dir="rtl">{{ t.bodyTemplate }}</td>
            <td>
              <v-chip size="x-small" :color="t.isActive ? 'success' : 'grey'">
                {{ t.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <td class="text-center">
              <v-btn icon="mdi-pencil-outline" size="small" variant="text" color="primary" @click="openEditDialog(t)"></v-btn>
              <v-btn icon="mdi-delete-outline" size="small" variant="text" color="error" @click="deleteTemplate(t)"></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Logs Tab -->
    <v-card v-else-if="activeTab === 'logs'" elevation="2" rounded="xl" class="mt-4">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">کانال</th>
            <th class="text-right">گیرنده</th>
            <th class="text-right">موضوع / خلاصه</th>
            <th class="text-right">وضعیت ارسال</th>
            <th class="text-right">زمان ارسال</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="5" class="text-center py-6">در حال دریافت سوابق...</td>
          </tr>
          <tr v-else-if="logs.length === 0">
            <td colspan="5" class="text-center py-6 text-grey">هیچ پیامی در سوابق ثبت نشده است.</td>
          </tr>
          <tr v-for="l in logs" :key="l.id">
            <td>
              <v-chip size="x-small" :color="l.channel === 'Sms' ? 'blue' : 'purple'">
                {{ l.channel }}
              </v-chip>
            </td>
            <td class="font-weight-medium">{{ l.recipient }}</td>
            <td>
              <div class="font-weight-bold text-caption">{{ l.subject }}</div>
              <div class="text-caption text-grey line-clamp-1 max-w-sm">{{ l.body }}</div>
            </td>
            <td>
              <v-chip size="x-small" :color="l.isSuccess ? 'success' : 'error'">
                {{ l.isSuccess ? 'موفق' : 'ناموفق' }}
              </v-chip>
              <span v-if="l.errorMessage" class="text-caption text-error ms-2">({{ l.errorMessage }})</span>
            </td>
            <td class="text-caption">{{ formatDate(l.sentAtUtc) }}</td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Template Dialog -->
    <v-dialog v-model="isTemplateDialogOpen" max-width="600">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">
          {{ isEditing ? 'ویرایش قالب اطلاع‌رسانی' : 'تعریف قالب جدید' }}
        </v-card-title>
        <v-card-text class="space-y-4">
          <v-row>
            <v-col cols="12" sm="6">
              <v-select
                v-model="templateForm.type"
                :items="['OrderPlaced', 'OrderPaid', 'OrderShipped', 'OrderCancelled', 'PaymentSucceeded', 'PaymentFailed']"
                label="رویداد سیستم *"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>
            <v-col cols="12" sm="6">
              <v-select
                v-model="templateForm.channel"
                :items="['Sms', 'Email']"
                label="کانال ارسال *"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>
            <v-col cols="12">
              <v-text-field
                v-model="templateForm.subjectTemplate"
                label="عنوان / موضوع قالب (Subject) *"
                variant="outlined"
                density="compact"
              ></v-text-field>
            </v-col>
            <v-col cols="12">
              <v-textarea
                v-model="templateForm.bodyTemplate"
                label="متن الگو (Body Template) *"
                variant="outlined"
                density="compact"
                rows="4"
                hint="متغیرهای قابل استفاده: {OrderId}, {CustomerName}, {TotalAmount}, {TrackingNumber}"
                persistent-hint
              ></v-textarea>
            </v-col>
            <v-col cols="12" sm="6">
              <v-switch v-model="templateForm.isActive" color="primary" label="فعال بودن قالب"></v-switch>
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="justify-end">
          <v-btn variant="text" @click="isTemplateDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isSaving" @click="saveTemplate">ذخیره قالب</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Test Send Dialog -->
    <v-dialog v-model="isTestSendDialogOpen" max-width="480">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">تست ارسال پیامک و ایمیل</v-card-title>
        <v-card-text class="space-y-3">
          <v-select
            v-model="testForm.channel"
            :items="['Sms', 'Email']"
            label="نوع کانال *"
            variant="outlined"
            density="compact"
          ></v-select>
          <v-text-field
            v-model="testForm.recipient"
            :label="testForm.channel === 'Sms' ? 'شماره موبایل گیرنده *' : 'پست الکترونیک گیرنده *'"
            variant="outlined"
            density="compact"
          ></v-text-field>
          <v-select
            v-model="testForm.type"
            :items="['OrderPlaced', 'OrderPaid', 'OrderShipped', 'PaymentSucceeded']"
            label="نوع قالب رویداد *"
            variant="outlined"
            density="compact"
          ></v-select>
        </v-card-text>
        <v-card-actions class="justify-end">
          <v-btn variant="text" @click="isTestSendDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isSendingTest" @click="sendTestNotification">ارسال تست</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
