<script setup lang="ts">
defineProps<{
  title: string
  description?: string
  icon?: string
}>()
</script>

<template>
  <div class="fm-form-section mb-6">
    <div class="section-header d-flex align-center justify-space-between mb-4 pb-2 border-b">
      <div class="d-flex align-center gap-2">
        <v-icon v-if="icon" :icon="icon" color="primary" size="20"></v-icon>
        <div>
          <h3 class="section-title text-subtitle-1 font-weight-bold ma-0">{{ title }}</h3>
          <p v-if="description" class="section-desc text-caption text-slate-500 ma-0">{{ description }}</p>
        </div>
      </div>
      <div>
        <slot name="actions"></slot>
      </div>
    </div>

    <div class="section-content">
      <slot></slot>
    </div>
  </div>
</template>

<style scoped>
.fm-form-section {
  position: relative;
}

.border-b {
  border-bottom: 1px solid var(--fm-border-color);
}

.section-title {
  color: var(--fm-color-slate-900);
}
</style>
