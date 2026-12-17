<script setup lang="ts">
withDefaults(
  defineProps<{
    modelValue: boolean
    title: string
    message: string
    subMessage?: string
    confirmText?: string
    cancelText?: string
    danger?: boolean
    loading?: boolean
  }>(),
  {
    confirmText: 'تأیید و ادامه',
    cancelText: 'انصراف',
    danger: true,
    loading: false
  }
)

const emit = defineEmits<{
  (e: 'update:modelValue', val: boolean): void
  (e: 'confirm'): void
  (e: 'cancel'): void
}>()

const handleClose = () => {
  emit('update:modelValue', false)
  emit('cancel')
}

const handleConfirm = () => {
  emit('confirm')
}
</script>

<template>
  <v-dialog :model-value="modelValue" max-width="440" @update:model-value="emit('update:modelValue', $event)">
    <v-card class="pa-6 fm-card border-0">
      <div class="d-flex flex-column align-center text-center">
        <!-- Icon -->
        <div
          class="dialog-icon-circle mb-4"
          :class="danger ? 'bg-danger-light text-danger' : 'bg-primary-light text-primary'"
        >
          <v-icon :icon="danger ? 'mdi-alert-circle-outline' : 'mdi-help-circle-outline'" size="32"></v-icon>
        </div>

        <h3 class="dialog-title text-h6 font-weight-bold mb-2">{{ title }}</h3>
        <p class="dialog-message text-body-2 text-slate-600 mb-2">{{ message }}</p>
        <p v-if="subMessage" class="dialog-submessage text-caption text-slate-400 mb-6">{{ subMessage }}</p>
        <div v-else class="mb-4"></div>

        <!-- Actions -->
        <div class="d-flex align-center justify-center gap-3 w-100">
          <v-btn
            variant="tonal"
            color="secondary"
            class="flex-1 font-weight-medium"
            :disabled="loading"
            @click="handleClose"
          >
            {{ cancelText }}
          </v-btn>

          <v-btn
            :color="danger ? 'error' : 'primary'"
            variant="flat"
            class="flex-1 font-weight-bold"
            :loading="loading"
            @click="handleConfirm"
          >
            {{ confirmText }}
          </v-btn>
        </div>
      </div>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.dialog-icon-circle {
  width: 58px;
  height: 58px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
}

.bg-danger-light {
  background-color: var(--fm-color-danger-bg);
  color: var(--fm-color-danger);
  border: 1px solid var(--fm-color-danger-border);
}

.bg-primary-light {
  background-color: var(--fm-color-primary-50);
  color: var(--fm-color-primary);
  border: 1px solid var(--fm-color-primary-200);
}

.dialog-title {
  color: var(--fm-color-slate-900);
}

.dialog-message {
  line-height: 1.6;
}

.flex-1 {
  flex: 1;
}
</style>
