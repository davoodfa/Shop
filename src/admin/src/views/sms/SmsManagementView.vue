<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { api, notify } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'

// Tab state
const activeTab = ref('overview')

// Loading states
const isOverviewLoading = ref(false)
const isSettingsLoading = ref(false)
const isTemplatesLoading = ref(false)
const isLogsLoading = ref(false)
const isSavingSettings = ref(false)
const isTestingConnection = ref(false)
const isSendingTestSms = ref(false)

// Interfaces
interface SmsSettings {
  providerName: string
  isEnabled: boolean
  isConfigured: boolean
  apiKeyMasked?: string | null
  lineNumber?: string | null
  baseUrl: string
  timeoutSeconds: number
  isSandbox: boolean
  dailyLimit: number
  otpCooldownSeconds: number
  lastTestedAtUtc?: string | null
  lastTestSuccess?: boolean | null
  lastTestMessage?: string | null
  lastSentAtUtc?: string | null
  lastSentStatus?: string | null
}

interface NotificationTemplateItem {
  id: string
  type: string
  channel: string
  subjectTemplate?: string | null
  bodyTemplate: string
  language: string
  isActive: boolean
  provider?: string | null
  externalTemplateId?: number | null
  description?: string | null
  expectedParameters?: string | null
  sendType: string
  createdAtUtc: string
  updatedAtUtc?: string | null
}

interface NotificationLogItem {
  id: string
  recipient: string
  channel: string
  notificationType: string
  subject?: string | null
  content: string
  isSuccess: boolean
  errorMessage?: string | null
  sentAtUtc: string
  provider?: string | null
  messageId?: string | null
  status: string
  retryCount: number
  cost?: number | null
  orderId?: string | null
}

interface SmsOverview {
  isServiceEnabled: boolean
  activeProvider: string
  todayTotalSent: number
  todaySuccessful: number
  todayFailed: number
  pendingQueueCount: number
  recentLogs: NotificationLogItem[]
  recentErrors: NotificationLogItem[]
  lastHealthCheck?: {
    isHealthy: boolean
    balance?: number | null
    message?: string | null
    latencyMs: number
  } | null
}

interface PagedLogsResponse {
  items: NotificationLogItem[]
  totalCount: number
  pageNumber: number
  pageSize: number
  totalPages: number
  hasNextPage: boolean
  hasPreviousPage: boolean
}

// Data refs
const overview = ref<SmsOverview | null>(null)
const settings = ref<SmsSettings>({
  providerName: 'SmsIr',
  isEnabled: false,
  isConfigured: false,
  apiKeyMasked: null,
  lineNumber: '',
  baseUrl: 'https://api.sms.ir/v1',
  timeoutSeconds: 15,
  isSandbox: false,
  dailyLimit: 1000,
  otpCooldownSeconds: 120
})
const newApiKey = ref('')

const templates = ref<NotificationTemplateItem[]>([])
const logs = ref<NotificationLogItem[]>([])
const logsTotal = ref(0)
const logsPage = ref(1)
const logsPageSize = ref(15)

// Filter refs
const filterPhone = ref('')
const filterType = ref('')
const filterStatus = ref('')
const filterProvider = ref('')

// Dialog states
const isTemplateDialogOpen = ref(false)
const isEditingTemplate = ref(false)
const templateForm = ref({
  id: '',
  type: '',
  channel: 'Sms',
  subjectTemplate: '',
  bodyTemplate: '',
  language: 'fa',
  isActive: true,
  provider: 'SmsIr',
  externalTemplateId: null as number | null,
  description: '',
  expectedParameters: '',
  sendType: 'Verify'
})
const isSavingTemplate = ref(false)

// Test SMS Dialog
const isTestSmsDialogOpen = ref(false)
const testSmsForm = ref({
  recipient: '',
  message: 'پیامک آزمایشی هایپر پروتئین طبیعت با موفقیت ارسال شد.'
})

// Log detail dialog
const isLogDetailOpen = ref(false)
const selectedLog = ref<NotificationLogItem | null>(null)

// Methods: Load Overview
const loadOverview = async () => {
  isOverviewLoading.value = true
  try {
    const res = await api.get<SmsOverview>('/api/v1/admin/sms/overview')
    if (res) overview.value = res
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری اطلاعات نمای کلی پیامک', 'error')
  } finally {
    isOverviewLoading.value = false
  }
}

// Methods: Load Settings
const loadSettings = async () => {
  isSettingsLoading.value = true
  try {
    const res = await api.get<SmsSettings>('/api/v1/admin/sms/settings')
    if (res) {
      settings.value = res
      newApiKey.value = ''
    }
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری تنظیمات پیامک', 'error')
  } finally {
    isSettingsLoading.value = false
  }
}

// Methods: Save Settings
const saveSettings = async () => {
  isSavingSettings.value = true
  try {
    const payload = {
      providerName: settings.value.providerName,
      isEnabled: settings.value.isEnabled,
      apiKey: newApiKey.value.trim() ? newApiKey.value.trim() : null,
      lineNumber: settings.value.lineNumber,
      baseUrl: settings.value.baseUrl,
      timeoutSeconds: Number(settings.value.timeoutSeconds),
      isSandbox: settings.value.isSandbox,
      dailyLimit: Number(settings.value.dailyLimit),
      otpCooldownSeconds: Number(settings.value.otpCooldownSeconds)
    }

    const updated = await api.put<SmsSettings>('/api/v1/admin/sms/settings', payload)
    if (updated) {
      settings.value = updated
      newApiKey.value = ''
      notify('تنظیمات سرویس پیامک با موفقیت ذخیره شد.', 'success')
      loadOverview()
    }
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره تنظیمات پیامک', 'error')
  } finally {
    isSavingSettings.value = false
  }
}

// Methods: Test Connection
const testConnection = async () => {
  isTestingConnection.value = true
  try {
    const res = await api.post<{ isHealthy: boolean; balance?: number | null; message?: string | null; latencyMs: number }>(
      '/api/v1/admin/sms/test-connection',
      {}
    )
    if (res && res.isHealthy) {
      notify(res.message || `ارتباط با سرویس SMS.ir برقرار است (${res.latencyMs}ms)`, 'success')
      loadSettings()
      loadOverview()
    } else {
      notify(res?.message || 'خطا در برقراری ارتباط با سرویس پیامک', 'error')
      loadSettings()
    }
  } catch (err: any) {
    notify(err.message || 'خطا در آزمایش اتصال به سرور پیامک', 'error')
  } finally {
    isTestingConnection.value = false
  }
}

// Methods: Send Test SMS
const openTestSmsDialog = () => {
  testSmsForm.value = {
    recipient: '',
    message: 'پیامک تستی سامانه هایپر پروتئین طبیعت با موفقیت ارسال شد.'
  }
  isTestSmsDialogOpen.value = true
}

const sendTestSms = async () => {
  if (!testSmsForm.value.recipient || !/^09\d{9}$/.test(testSmsForm.value.recipient.trim())) {
    notify('لطفاً یک شماره موبایل معتبر ۱۱ رقمی وارد نمایید (مانند 09121234567).', 'warning')
    return
  }

  isSendingTestSms.value = true
  try {
    const res = await api.post<{ isSuccess: boolean; messageId?: string | null; errorMessage?: string | null }>(
      '/api/v1/admin/sms/send-test',
      {
        recipient: testSmsForm.value.recipient.trim(),
        message: testSmsForm.value.message.trim()
      }
    )

    if (res && res.isSuccess) {
      notify(`پیامک آزمایشی با موفقیت ارسال شد. شناسه پیام: ${res.messageId || 'ثبت شد'}`, 'success')
      isTestSmsDialogOpen.value = false
      loadOverview()
      if (activeTab.value === 'logs') loadLogs()
    } else {
      notify(res?.errorMessage || 'ارسال پیامک آزمایشی ناموفق بود.', 'error')
    }
  } catch (err: any) {
    notify(err.message || 'خطا در ارسال پیامک آزمایشی', 'error')
  } finally {
    isSendingTestSms.value = false
  }
}

// Methods: Load Templates
const loadTemplates = async () => {
  isTemplatesLoading.value = true
  try {
    const res = await api.get<NotificationTemplateItem[]>('/api/v1/admin/notifications/templates')
    templates.value = res || []
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری قالب‌ها', 'error')
  } finally {
    isTemplatesLoading.value = false
  }
}

// Methods: Edit Template Dialog
const openEditTemplateDialog = (t: NotificationTemplateItem) => {
  isEditingTemplate.value = true
  templateForm.value = {
    id: t.id,
    type: t.type,
    channel: t.channel,
    subjectTemplate: t.subjectTemplate || '',
    bodyTemplate: t.bodyTemplate,
    language: t.language || 'fa',
    isActive: t.isActive,
    provider: t.provider || 'SmsIr',
    externalTemplateId: t.externalTemplateId ?? null,
    description: t.description || '',
    expectedParameters: t.expectedParameters || '',
    sendType: t.sendType || 'Verify'
  }
  isTemplateDialogOpen.value = true
}

const openCreateTemplateDialog = () => {
  isEditingTemplate.value = false
  templateForm.value = {
    id: '',
    type: '',
    channel: 'Sms',
    subjectTemplate: '',
    bodyTemplate: '',
    language: 'fa',
    isActive: true,
    provider: 'SmsIr',
    externalTemplateId: null,
    description: '',
    expectedParameters: '',
    sendType: 'Verify'
  }
  isTemplateDialogOpen.value = true
}

const saveTemplate = async () => {
  if (!templateForm.value.bodyTemplate.trim()) {
    notify('متن قالب الزامی است.', 'warning')
    return
  }

  isSavingTemplate.value = true
  try {
    if (isEditingTemplate.value) {
      await api.put(`/api/v1/admin/notifications/templates/${templateForm.value.id}`, {
        subjectTemplate: templateForm.value.subjectTemplate,
        bodyTemplate: templateForm.value.bodyTemplate,
        language: templateForm.value.language,
        isActive: templateForm.value.isActive,
        provider: templateForm.value.provider,
        externalTemplateId: templateForm.value.externalTemplateId ? Number(templateForm.value.externalTemplateId) : null,
        description: templateForm.value.description,
        expectedParameters: templateForm.value.expectedParameters,
        sendType: templateForm.value.sendType
      })
      notify('قالب پیامک با موفقیت بروزرسانی شد.', 'success')
    } else {
      await api.post('/api/v1/admin/notifications/templates', {
        type: templateForm.value.type,
        channel: templateForm.value.channel,
        subjectTemplate: templateForm.value.subjectTemplate,
        bodyTemplate: templateForm.value.bodyTemplate,
        language: templateForm.value.language,
        isActive: templateForm.value.isActive,
        provider: templateForm.value.provider,
        externalTemplateId: templateForm.value.externalTemplateId ? Number(templateForm.value.externalTemplateId) : null,
        description: templateForm.value.description,
        expectedParameters: templateForm.value.expectedParameters,
        sendType: templateForm.value.sendType
      })
      notify('قالب پیامک جدید با موفقیت ایجاد شد.', 'success')
    }
    isTemplateDialogOpen.value = false
    loadTemplates()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره قالب پیامک', 'error')
  } finally {
    isSavingTemplate.value = false
  }
}

// Methods: Load Logs
const loadLogs = async () => {
  isLogsLoading.value = true
  try {
    const params: Record<string, any> = {
      pageNumber: logsPage.value,
      pageSize: logsPageSize.value
    }
    if (filterPhone.value.trim()) params.phoneNumber = filterPhone.value.trim()
    if (filterType.value) params.notificationType = filterType.value
    if (filterStatus.value) params.status = filterStatus.value
    if (filterProvider.value) params.provider = filterProvider.value

    const res = await api.get<PagedLogsResponse>('/api/v1/admin/notifications/logs', params)
    if (res) {
      logs.value = res.items || []
      logsTotal.value = res.totalCount || 0
    }
  } catch (err: any) {
    notify(err.message || 'خطا در دریافت گزارش پیامک‌ها', 'error')
  } finally {
    isLogsLoading.value = false
  }
}

const handlePageChange = (newPage: number) => {
  logsPage.value = newPage
  loadLogs()
}

const openLogDetail = (log: NotificationLogItem) => {
  selectedLog.value = log
  isLogDetailOpen.value = true
}

const formatDateTime = (dateStr?: string | null) => {
  if (!dateStr) return '-'
  try {
    const d = new Date(dateStr)
    return new Intl.DateTimeFormat('fa-IR', {
      dateStyle: 'short',
      timeStyle: 'medium'
    }).format(d)
  } catch {
    return dateStr
  }
}

const getStatusColor = (status: string, isSuccess: boolean) => {
  if (status === 'Delivered') return 'success'
  if (status === 'Submitted' || isSuccess) return 'primary'
  if (status === 'Processing') return 'info'
  if (status === 'Pending') return 'warning'
  if (status === 'Failed' || !isSuccess) return 'error'
  return 'grey'
}

const getStatusLabel = (status: string) => {
  switch (status) {
    case 'Delivered': return 'تحویل داده شده'
    case 'Submitted': return 'ارسال شده'
    case 'Processing': return 'در حال ارسال'
    case 'Pending': return 'در صف انتظار'
    case 'Failed': return 'ناموفق'
    default: return status || 'نامشخص'
  }
}

const getEventLabel = (type: string) => {
  switch (type) {
    case 'CustomerOtp': return 'کد تأیید ورود (OTP)'
    case 'OrderCreated': return 'ثبت سفارش جدید'
    case 'PaymentSucceeded': return 'پرداخت موفق'
    case 'PaymentFailed': return 'پرداخت ناموفق'
    case 'OrderPreparing': return 'آماده‌سازی سفارش'
    case 'OrderShipped': return 'ارسال سفارش'
    case 'OrderDelivered': return 'تحویل سفارش'
    case 'TestSms': return 'پیامک آزمایشی'
    default: return type
  }
}

onMounted(() => {
  loadOverview()
  loadSettings()
})

const onTabChange = (val: any) => {
  if (val === 'overview') loadOverview()
  else if (val === 'settings') loadSettings()
  else if (val === 'templates') loadTemplates()
  else if (val === 'logs') loadLogs()
}
</script>

<template>
  <div class="sms-management-view pa-4">
    <AdminPageHeader
      title="مدیریت سامانه پیامک و اطلاع‌رسانی"
      subtitle="تنظیمات درگاه SMS.ir، مدیریت الگوها، رویدادهای سیستمی و ره‌گیری لحظه‌ای ارسال‌ها"
      icon="mdi-message-processing-outline"
    >
      <template #actions>
        <v-btn
          color="secondary"
          variant="outlined"
          prepend-icon="mdi-send-check"
          class="me-2"
          @click="openTestSmsDialog"
        >
          ارسال پیامک تستی
        </v-btn>
        <v-btn
          color="primary"
          prepend-icon="mdi-connection"
          :loading="isTestingConnection"
          @click="testConnection"
        >
          تست اتصال SMS.ir
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Main Navigation Tabs -->
    <v-card class="elevation-1 rounded-lg mb-4">
      <v-tabs
        v-model="activeTab"
        color="primary"
        align-tabs="start"
        @update:model-value="onTabChange"
      >
        <v-tab value="overview" prepend-icon="mdi-view-dashboard-outline">نمای کلی پیامک</v-tab>
        <v-tab value="settings" prepend-icon="mdi-cog-outline">تنظیمات درگاه SMS.ir</v-tab>
        <v-tab value="templates" prepend-icon="mdi-file-document-edit-outline">قالب‌های پیامک</v-tab>
        <v-tab value="logs" prepend-icon="mdi-history">گزارش و تاریخچه ارسال‌ها</v-tab>
      </v-tabs>
    </v-card>

    <!-- Tab 1: Overview -->
    <div v-if="activeTab === 'overview'" class="tab-content">
      <v-row class="mb-4">
        <v-col cols="12" sm="6" md="3">
          <v-card class="pa-4 elevation-1 rounded-lg border">
            <div class="d-flex align-center justify-space-between mb-2">
              <span class="text-subtitle-2 text-medium-emphasis">وضعیت کلی سرویس</span>
              <v-icon :color="overview?.isServiceEnabled ? 'success' : 'error'">
                {{ overview?.isServiceEnabled ? 'mdi-check-circle' : 'mdi-alert-circle' }}
              </v-icon>
            </div>
            <div class="text-h6 font-weight-bold">
              {{ overview?.isServiceEnabled ? 'سرویس فعال است' : 'سرویس غیرفعال است' }}
            </div>
            <div class="text-caption text-medium-emphasis mt-1">
              ارائه‌دهنده فعال: {{ overview?.activeProvider || 'SMS.ir' }}
            </div>
          </v-card>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <v-card class="pa-4 elevation-1 rounded-lg border">
            <div class="d-flex align-center justify-space-between mb-2">
              <span class="text-subtitle-2 text-medium-emphasis">ارسال‌های موفق امروز</span>
              <v-icon color="success">mdi-check-all</v-icon>
            </div>
            <div class="text-h5 font-weight-bold text-success">
              {{ overview?.todaySuccessful ?? 0 }}
            </div>
            <div class="text-caption text-medium-emphasis mt-1">
              از مجموع {{ overview?.todayTotalSent ?? 0 }} درخواست امروز
            </div>
          </v-card>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <v-card class="pa-4 elevation-1 rounded-lg border">
            <div class="d-flex align-center justify-space-between mb-2">
              <span class="text-subtitle-2 text-medium-emphasis">خطاهای ارسال امروز</span>
              <v-icon color="error">mdi-close-circle-outline</v-icon>
            </div>
            <div class="text-h5 font-weight-bold text-error">
              {{ overview?.todayFailed ?? 0 }}
            </div>
            <div class="text-caption text-medium-emphasis mt-1">
              نیاز به پیگیری یا شارژ حساب
            </div>
          </v-card>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <v-card class="pa-4 elevation-1 rounded-lg border">
            <div class="d-flex align-center justify-space-between mb-2">
              <span class="text-subtitle-2 text-medium-emphasis">در صف ارسال (Queue)</span>
              <v-icon color="warning">mdi-clock-outline</v-icon>
            </div>
            <div class="text-h5 font-weight-bold text-warning">
              {{ overview?.pendingQueueCount ?? 0 }}
            </div>
            <div class="text-caption text-medium-emphasis mt-1">
              ارسال در Background
            </div>
          </v-card>
        </v-col>
      </v-row>

      <!-- Connection Status Banner -->
      <v-alert
        v-if="overview?.lastHealthCheck"
        :type="overview.lastHealthCheck.isHealthy ? 'success' : 'error'"
        variant="tonal"
        class="mb-4 rounded-lg"
        border="start"
      >
        <div class="d-flex align-center justify-space-between flex-wrap gap-2">
          <div>
            <strong>نتیجه آخرین پایش اتصال:</strong> {{ overview.lastHealthCheck.message }}
          </div>
          <div class="text-caption">
            زمان پاسخ: {{ overview.lastHealthCheck.latencyMs }} میلی‌ثانیه
          </div>
        </div>
      </v-alert>

      <!-- Recent Submissions Table -->
      <v-card class="elevation-1 rounded-lg mb-4">
        <v-card-title class="d-flex align-center justify-space-between pa-4">
          <span class="text-h6 font-weight-bold">آخرین پیامک‌های ارسالی</span>
          <v-btn variant="text" size="small" color="primary" @click="activeTab = 'logs'">
            مشاهده تمام گزارش‌ها
            <v-icon end>mdi-arrow-left</v-icon>
          </v-btn>
        </v-card-title>
        <v-divider></v-divider>
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">گیرنده</th>
              <th class="text-right">رویداد</th>
              <th class="text-right">شناسه در SMS.ir</th>
              <th class="text-right">وضعیت</th>
              <th class="text-right">تاریخ و ساعت</th>
              <th class="text-center">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="log in overview?.recentLogs || []" :key="log.id">
              <td class="font-weight-medium">{{ log.recipient }}</td>
              <td>
                <v-chip size="small" variant="flat" color="secondary">
                  {{ getEventLabel(log.notificationType) }}
                </v-chip>
              </td>
              <td><code>{{ log.messageId || '-' }}</code></td>
              <td>
                <v-chip size="small" :color="getStatusColor(log.status, log.isSuccess)">
                  {{ getStatusLabel(log.status) }}
                </v-chip>
              </td>
              <td class="text-caption">{{ formatDateTime(log.sentAtUtc) }}</td>
              <td class="text-center">
                <v-btn icon="mdi-eye-outline" size="small" variant="text" @click="openLogDetail(log)"></v-btn>
              </td>
            </tr>
            <tr v-if="!overview?.recentLogs?.length">
              <td colspan="6" class="text-center pa-6 text-medium-emphasis">
                هنوز هیچ پیامکی در سامانه ثبت نشده است.
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 2: Settings -->
    <div v-if="activeTab === 'settings'" class="tab-content">
      <v-card class="elevation-1 rounded-lg pa-6">
        <div class="d-flex align-center justify-space-between mb-4">
          <div>
            <h3 class="text-h6 font-weight-bold">پیکربندی درگاه SMS.ir</h3>
            <p class="text-body-2 text-medium-emphasis">اطلاعات اتصال، کلیدهای دسترسی امن و سیاست‌های ارسال پیامک</p>
          </div>
          <v-chip
            :color="settings.isEnabled ? 'success' : 'error'"
            variant="tonal"
            size="large"
          >
            {{ settings.isEnabled ? 'سرویس فعال است' : 'سرویس غیرفعال است' }}
          </v-chip>
        </div>

        <v-divider class="mb-6"></v-divider>

        <v-form @submit.prevent="saveSettings">
          <v-row>
            <v-col cols="12" md="6">
              <v-switch
                v-model="settings.isEnabled"
                label="فعال‌سازی سراسری ارسال پیامک در فروشگاه"
                color="primary"
                inset
                hint="در صورت غیرفعال بودن، پیامک‌های تجاری و اعلان‌ها در صف متوقف می‌مانند."
                persistent-hint
              ></v-switch>
            </v-col>

            <v-col cols="12" md="6">
              <v-switch
                v-model="settings.isSandbox"
                label="حالت آزمایشی (Sandbox / Test Mode)"
                color="warning"
                inset
                hint="در حالت آزمایشی پیامک واقعی ارسال نمی‌شود و اعتباری از حساب کسر نمی‌گردد."
                persistent-hint
              ></v-switch>
            </v-col>

            <v-col cols="12" md="6">
              <v-select
                v-model="settings.providerName"
                label="ارائه‌دهنده سرویس (Provider)"
                :items="[
                  { title: 'سامانه رسمی SMS.ir (v1)', value: 'SmsIr' },
                  { title: 'سرویس آزمایشی داخلی (Mock)', value: 'MockSmsProvider' }
                ]"
                item-title="title"
                item-value="value"
                variant="outlined"
              ></v-select>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model="settings.baseUrl"
                label="آدرس پایه API"
                variant="outlined"
                hint="پیش‌فرض رسمی: https://api.sms.ir/v1"
                persistent-hint
                dir="ltr"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model="newApiKey"
                label="کلید دسترسی (API Key)"
                variant="outlined"
                type="password"
                :placeholder="settings.apiKeyMasked || 'کلید API را اینجا وارد کنید'"
                hint="جهت حفظ امنیت، کلید ذخیره‌شده به شکل Mask نمایش داده می‌شود. اگر فیلد را خالی بگذارید، کلید قبلی حفظ خواهد شد."
                persistent-hint
                dir="ltr"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model="settings.lineNumber"
                label="شماره خط اختصاصی ارسال (اختیاری)"
                variant="outlined"
                placeholder="مثلاً 30007732"
                hint="برای ارسال‌های Bulk/عادی کاربرد دارد؛ ارسال‌های Verify نیازی به خط ندارند."
                persistent-hint
                dir="ltr"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="4">
              <v-text-field
                v-model="settings.timeoutSeconds"
                label="مهلت زمانی درخواست (Timeout به ثانیه)"
                type="number"
                variant="outlined"
                min="5"
                max="120"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="4">
              <v-text-field
                v-model="settings.dailyLimit"
                label="سقف مجاز ارسال روزانه (Daily Limit)"
                type="number"
                variant="outlined"
                hint="حداکثر تعداد پیامک ارسالی در هر ۲۴ ساعت جهت جلوگیری از هزینه ناخواسته"
                persistent-hint
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="4">
              <v-text-field
                v-model="settings.otpCooldownSeconds"
                label="فاصله زمانی ارسال مجدد کد تأیید (ثانیه)"
                type="number"
                variant="outlined"
                hint="حداقل فاصله مجاز میان دو درخواست OTP برای یک شماره (مثلاً ۱۲۰ ثانیه)"
                persistent-hint
              ></v-text-field>
            </v-col>
          </v-row>

          <v-divider class="my-6"></v-divider>

          <!-- Status and Last Test Results -->
          <div class="d-flex align-center justify-space-between flex-wrap gap-4">
            <div class="text-caption text-medium-emphasis">
              <div>آخرین تست اتصال: {{ formatDateTime(settings.lastTestedAtUtc) }}</div>
              <div>نتیجه تست: {{ settings.lastTestMessage || 'هنوز تستی انجام نشده است' }}</div>
            </div>

            <div class="d-flex gap-2">
              <v-btn
                variant="outlined"
                color="secondary"
                prepend-icon="mdi-connection"
                :loading="isTestingConnection"
                @click="testConnection"
              >
                تست زنده اتصال به SMS.ir
              </v-btn>

              <v-btn
                type="submit"
                color="primary"
                prepend-icon="mdi-content-save"
                :loading="isSavingSettings"
              >
                ذخیره تنظیمات
              </v-btn>
            </div>
          </div>
        </v-form>
      </v-card>
    </div>

    <!-- Tab 3: Templates -->
    <div v-if="activeTab === 'templates'" class="tab-content">
      <v-card class="elevation-1 rounded-lg">
        <v-card-title class="d-flex align-center justify-space-between pa-4">
          <div>
            <span class="text-h6 font-weight-bold">قالب‌ها و الگوهای پیامک</span>
            <div class="text-caption text-medium-emphasis">
              تنظیم شناسه‌های قالب تأییدشده در پنل SMS.ir (TemplateId) و پارامترهای ارسالی
            </div>
          </div>
          <v-btn color="primary" prepend-icon="mdi-plus" @click="openCreateTemplateDialog">
            ایجاد قالب جدید
          </v-btn>
        </v-card-title>
        <v-divider></v-divider>

        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">عنوان و رویداد</th>
              <th class="text-right">نوع رویداد (Type)</th>
              <th class="text-right">شناسه قالب در SMS.ir</th>
              <th class="text-right">نوع ارسال</th>
              <th class="text-right">پارامترهای مورد انتظار</th>
              <th class="text-right">وضعیت</th>
              <th class="text-center">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="t in templates" :key="t.id">
              <td>
                <div class="font-weight-medium">{{ t.description || getEventLabel(t.type) }}</div>
                <div class="text-caption text-medium-emphasis">{{ t.channel }} ({{ t.language }})</div>
              </td>
              <td><code>{{ t.type }}</code></td>
              <td>
                <v-chip v-if="t.externalTemplateId" size="small" color="primary" variant="tonal">
                  کد: {{ t.externalTemplateId }}
                </v-chip>
                <span v-else class="text-caption text-error font-weight-bold">
                  ⚠️ تنظیم نشده
                </span>
              </td>
              <td>
                <v-chip size="small" :color="t.sendType === 'Verify' ? 'secondary' : 'default'">
                  {{ t.sendType === 'Verify' ? 'سریع (Verify)' : 'عادی (Bulk)' }}
                </v-chip>
              </td>
              <td>
                <code class="text-caption">{{ t.expectedParameters || '-' }}</code>
              </td>
              <td>
                <v-chip size="small" :color="t.isActive ? 'success' : 'error'">
                  {{ t.isActive ? 'فعال' : 'غیرفعال' }}
                </v-chip>
              </td>
              <td class="text-center">
                <v-btn
                  icon="mdi-pencil-outline"
                  size="small"
                  variant="text"
                  color="primary"
                  @click="openEditTemplateDialog(t)"
                ></v-btn>
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 4: Logs & Delivery History -->
    <div v-if="activeTab === 'logs'" class="tab-content">
      <v-card class="elevation-1 rounded-lg mb-4 pa-4">
        <v-row dense>
          <v-col cols="12" sm="6" md="3">
            <v-text-field
              v-model="filterPhone"
              label="شماره موبایل گیرنده"
              density="compact"
              variant="outlined"
              hide-details
              clearable
              prepend-inner-icon="mdi-phone"
              @keyup.enter="loadLogs"
            ></v-text-field>
          </v-col>

          <v-col cols="12" sm="6" md="3">
            <v-select
              v-model="filterType"
              label="نوع رویداد"
              density="compact"
              variant="outlined"
              hide-details
              clearable
              :items="[
                { title: 'همه رویدادها', value: '' },
                { title: 'کد تأیید (CustomerOtp)', value: 'CustomerOtp' },
                { title: 'ثبت سفارش (OrderCreated)', value: 'OrderCreated' },
                { title: 'پرداخت موفق (PaymentSucceeded)', value: 'PaymentSucceeded' },
                { title: 'پرداخت ناموفق (PaymentFailed)', value: 'PaymentFailed' },
                { title: 'آماده‌سازی (OrderPreparing)', value: 'OrderPreparing' },
                { title: 'ارسال سفارش (OrderShipped)', value: 'OrderShipped' },
                { title: 'تحویل سفارش (OrderDelivered)', value: 'OrderDelivered' },
                { title: 'پیامک تستی (TestSms)', value: 'TestSms' }
              ]"
              item-title="title"
              item-value="value"
              @update:model-value="loadLogs"
            ></v-select>
          </v-col>

          <v-col cols="12" sm="6" md="2">
            <v-select
              v-model="filterStatus"
              label="وضعیت ارسال"
              density="compact"
              variant="outlined"
              hide-details
              clearable
              :items="[
                { title: 'همه وضعیت‌ها', value: '' },
                { title: 'ارسال شده (Submitted)', value: 'Submitted' },
                { title: 'تحویل شده (Delivered)', value: 'Delivered' },
                { title: 'در صف (Pending)', value: 'Pending' },
                { title: 'ناموفق (Failed)', value: 'Failed' }
              ]"
              item-title="title"
              item-value="value"
              @update:model-value="loadLogs"
            ></v-select>
          </v-col>

          <v-col cols="12" sm="6" md="2">
            <v-select
              v-model="filterProvider"
              label="ارائه‌دهنده"
              density="compact"
              variant="outlined"
              hide-details
              clearable
              :items="[
                { title: 'همه ارائه‌دهنده‌ها', value: '' },
                { title: 'SMS.ir', value: 'SmsIr' },
                { title: 'Mock', value: 'MockSmsProvider' }
              ]"
              item-title="title"
              item-value="value"
              @update:model-value="loadLogs"
            ></v-select>
          </v-col>

          <v-col cols="12" sm="12" md="2" class="d-flex align-center gap-2">
            <v-btn color="primary" block prepend-icon="mdi-filter" @click="loadLogs">اعمال فیلتر</v-btn>
          </v-col>
        </v-row>
      </v-card>

      <v-card class="elevation-1 rounded-lg">
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right">گیرنده</th>
              <th class="text-right">کد رویداد</th>
              <th class="text-right">شناسه پیامک</th>
              <th class="text-right">ارائه‌دهنده</th>
              <th class="text-right">هزینه</th>
              <th class="text-right">وضعیت</th>
              <th class="text-right">تلاش مجدد</th>
              <th class="text-right">تاریخ و زمان</th>
              <th class="text-center">جزئیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="l in logs" :key="l.id">
              <td class="font-weight-medium">{{ l.recipient }}</td>
              <td>
                <v-chip size="small" variant="flat" color="secondary">
                  {{ getEventLabel(l.notificationType) }}
                </v-chip>
              </td>
              <td><code>{{ l.messageId || '-' }}</code></td>
              <td><span class="text-caption">{{ l.provider || '-' }}</span></td>
              <td><span class="text-caption">{{ l.cost != null ? `${l.cost} ریال` : '-' }}</span></td>
              <td>
                <v-chip size="small" :color="getStatusColor(l.status, l.isSuccess)">
                  {{ getStatusLabel(l.status) }}
                </v-chip>
              </td>
              <td><span class="text-caption">{{ l.retryCount }}</span></td>
              <td class="text-caption">{{ formatDateTime(l.sentAtUtc) }}</td>
              <td class="text-center">
                <v-btn icon="mdi-information-outline" size="small" variant="text" @click="openLogDetail(l)"></v-btn>
              </td>
            </tr>
            <tr v-if="!logs.length">
              <td colspan="9" class="text-center pa-8 text-medium-emphasis">
                هیچ رکوردی منطبق با فیلترهای جاری یافت نشد.
              </td>
            </tr>
          </tbody>
        </v-table>

        <v-divider></v-divider>
        <div class="pa-4 d-flex align-center justify-space-between flex-wrap gap-2">
          <span class="text-caption text-medium-emphasis">
            مجموع پیامک‌ها: {{ logsTotal }} رکورد
          </span>
          <v-pagination
            v-if="logsTotal > logsPageSize"
            v-model="logsPage"
            :length="Math.ceil(logsTotal / logsPageSize)"
            :total-visible="5"
            density="compact"
            @update:model-value="handlePageChange"
          ></v-pagination>
        </div>
      </v-card>
    </div>

    <!-- Template Dialog (Create / Edit) -->
    <v-dialog v-model="isTemplateDialogOpen" max-width="650" persistent>
      <v-card class="pa-4 rounded-lg">
        <v-card-title class="font-weight-bold">
          {{ isEditingTemplate ? 'ویرایش قالب پیامک' : 'تعریف قالب جدید پیامک' }}
        </v-card-title>
        <v-divider class="mb-4"></v-divider>
        <v-card-text>
          <v-row dense>
            <v-col cols="12" md="6">
              <v-text-field
                v-model="templateForm.type"
                label="کد رویداد (Type)"
                :disabled="isEditingTemplate"
                variant="outlined"
                hint="مثال: OrderCreated, PaymentSucceeded"
                persistent-hint
                dir="ltr"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model="templateForm.description"
                label="عنوان فارسی قالب"
                variant="outlined"
                hint="توضیح کوتاه درباره کاربرد این قالب"
                persistent-hint
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model.number="templateForm.externalTemplateId"
                label="شناسه قالب در SMS.ir (TemplateId)"
                type="number"
                variant="outlined"
                hint="شناسه تأییدشده در پنل کاربری SMS.ir"
                persistent-hint
                dir="ltr"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-select
                v-model="templateForm.sendType"
                label="نوع ارسال"
                :items="[
                  { title: 'الگویی / سریع (Verify)', value: 'Verify' },
                  { title: 'عادی / خط اختصاصی (Normal/Bulk)', value: 'Normal' }
                ]"
                item-title="title"
                item-value="value"
                variant="outlined"
              ></v-select>
            </v-col>

            <v-col cols="12">
              <v-text-field
                v-model="templateForm.expectedParameters"
                label="پارامترهای مورد انتظار (با کاما تفکیک کنید)"
                variant="outlined"
                placeholder="مثال: OrderNumber,Amount,TrackingCode"
                hint="نام متغیرها دقیقاً مطابق متغیرهای تعریف‌شده در الگوی SMS.ir"
                persistent-hint
                dir="ltr"
              ></v-text-field>
            </v-col>

            <v-col cols="12">
              <v-textarea
                v-model="templateForm.bodyTemplate"
                label="متن قالب / پیش‌نمایش الگو"
                variant="outlined"
                rows="3"
                hint="از براکت {نام_متغیر} برای مشخص‌کردن جایگزین‌ها استفاده کنید."
                persistent-hint
              ></v-textarea>
            </v-col>

            <v-col cols="12">
              <v-switch
                v-model="templateForm.isActive"
                label="قالب فعال است"
                color="primary"
                inset
              ></v-switch>
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="pa-4">
          <v-spacer></v-spacer>
          <v-btn variant="text" @click="isTemplateDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isSavingTemplate" @click="saveTemplate">ذخیره قالب</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Test SMS Dialog -->
    <v-dialog v-model="isTestSmsDialogOpen" max-width="500">
      <v-card class="pa-4 rounded-lg">
        <v-card-title class="font-weight-bold">ارسال پیامک آزمایشی</v-card-title>
        <v-divider class="mb-4"></v-divider>
        <v-card-text>
          <v-text-field
            v-model="testSmsForm.recipient"
            label="شماره موبایل دریافت‌کننده"
            variant="outlined"
            placeholder="09121234567"
            prepend-inner-icon="mdi-phone"
            dir="ltr"
            class="mb-3"
          ></v-text-field>

          <v-textarea
            v-model="testSmsForm.message"
            label="متن پیام آزمایشی"
            variant="outlined"
            rows="3"
          ></v-textarea>
        </v-card-text>
        <v-card-actions class="pa-4">
          <v-spacer></v-spacer>
          <v-btn variant="text" @click="isTestSmsDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" prepend-icon="mdi-send" :loading="isSendingTestSms" @click="sendTestSms">
            ارسال پیامک
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Log Detail Dialog -->
    <v-dialog v-model="isLogDetailOpen" max-width="600">
      <v-card v-if="selectedLog" class="pa-4 rounded-lg">
        <v-card-title class="d-flex align-center justify-space-between">
          <span class="font-weight-bold">جزئیات پیامک ارسالی</span>
          <v-chip :color="getStatusColor(selectedLog.status, selectedLog.isSuccess)">
            {{ getStatusLabel(selectedLog.status) }}
          </v-chip>
        </v-card-title>
        <v-divider class="my-3"></v-divider>
        <v-card-text>
          <div class="mb-3">
            <strong>شماره گیرنده:</strong> {{ selectedLog.recipient }}
          </div>
          <div class="mb-3">
            <strong>رویداد:</strong> {{ getEventLabel(selectedLog.notificationType) }} (<code>{{ selectedLog.notificationType }}</code>)
          </div>
          <div class="mb-3">
            <strong>شناسه پیام در SMS.ir:</strong> <code>{{ selectedLog.messageId || 'ثبت نشده' }}</code>
          </div>
          <div class="mb-3">
            <strong>ارائه‌دهنده:</strong> {{ selectedLog.provider || 'SMS.ir' }}
          </div>
          <div class="mb-3">
            <strong>هزینه پیامک:</strong> {{ selectedLog.cost != null ? `${selectedLog.cost} ریال` : '-' }}
          </div>
          <div class="mb-3">
            <strong>تاریخ و زمان:</strong> {{ formatDateTime(selectedLog.sentAtUtc) }}
          </div>
          <div class="mb-3">
            <strong>تعداد تلاش مجدد:</strong> {{ selectedLog.retryCount }}
          </div>

          <v-alert v-if="selectedLog.errorMessage" type="error" variant="tonal" class="my-3 rounded-lg">
            <strong>پیام خطا:</strong> {{ selectedLog.errorMessage }}
          </v-alert>

          <div class="mt-4">
            <strong>متن ارسال‌شده:</strong>
            <v-sheet color="grey-lighten-4" class="pa-3 rounded-lg mt-2 text-body-2" border>
              {{ selectedLog.content }}
            </v-sheet>
          </div>
        </v-card-text>
        <v-card-actions class="pa-4">
          <v-spacer></v-spacer>
          <v-btn color="primary" variant="text" @click="isLogDetailOpen = false">بستن</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.sms-management-view {
  font-family: inherit;
}
.gap-2 {
  gap: 8px;
}
.gap-4 {
  gap: 16px;
}
</style>
