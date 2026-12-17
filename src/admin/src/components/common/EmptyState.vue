<script setup lang="ts">
withDefaults(
  defineProps<{
    title: string
    description?: string
    icon?: string
    actionText?: string
    actionIcon?: string
  }>(),
  {
    icon: 'mdi-package-variant-remove',
    actionIcon: 'mdi-plus'
  }
)

defineEmits<{
  (e: 'action'): void
}>()
</script>

<template>
  <div class="fm-empty-state">
    <div class="fm-empty-state-icon">
      <v-icon :icon="icon" size="36"></v-icon>
    </div>
    <div class="fm-empty-state-title">{{ title }}</div>
    <p v-if="description" class="fm-empty-state-desc">{{ description }}</p>

    <v-btn
      v-if="actionText"
      color="primary"
      variant="flat"
      :prepend-icon="actionIcon"
      class="mt-2 font-weight-bold"
      @click="$emit('action')"
    >
      {{ actionText }}
    </v-btn>
  </div>
</template>

<style scoped>
.fm-empty-state {
  padding: 56px 24px;
  text-align: center;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
}

.fm-empty-state-icon {
  width: 68px;
  height: 68px;
  border-radius: 50%;
  background-color: var(--fm-color-slate-100);
  border: 1px solid var(--fm-border-color);
  display: flex;
  align-items: center;
  justify-content: center;
  margin-bottom: 16px;
  color: var(--fm-color-slate-400);
}

.fm-empty-state-title {
  font-weight: 700;
  font-size: 1.125rem;
  color: var(--fm-color-slate-800);
}

.fm-empty-state-desc {
  font-size: 0.875rem;
  color: var(--fm-color-slate-500);
  max-width: 420px;
  margin-top: 4px;
  line-height: 1.6;
}
</style>
