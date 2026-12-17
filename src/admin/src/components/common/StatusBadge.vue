<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    type?: 'publication' | 'stock'
    status?: string | number
    isAvailable?: boolean
    quantity?: number
    size?: 'small' | 'default'
  }>(),
  {
    type: 'publication',
    size: 'default'
  }
)

const isPublished = computed(() => {
  return props.status === 'Published' || props.status === 1 || props.status === '1'
})

const isArchived = computed(() => {
  return props.status === 'Archived' || props.status === 2 || props.status === '2'
})

const formattedQuantity = computed(() => {
  if (props.quantity === undefined) return null
  return new Intl.NumberFormat('fa-IR').format(props.quantity)
})
</script>

<template>
  <!-- Publication Status -->
  <span
    v-if="type === 'publication'"
    class="fm-badge"
    :class="[
      isPublished ? 'fm-badge-published' : (isArchived ? 'fm-badge-archived' : 'fm-badge-draft'),
      size === 'small' ? 'fm-badge-sm' : ''
    ]"
  >
    <span class="fm-badge-dot"></span>
    <span>{{ isPublished ? 'منتشر شده' : (isArchived ? 'بایگانی شده' : 'پیش‌نویس') }}</span>
  </span>

  <!-- Stock Status -->
  <span
    v-else-if="type === 'stock'"
    class="fm-badge"
    :class="[
      isAvailable ? 'fm-badge-in-stock' : 'fm-badge-out-of-stock',
      size === 'small' ? 'fm-badge-sm' : ''
    ]"
  >
    <v-icon
      :icon="isAvailable ? 'mdi-check-circle-outline' : 'mdi-close-circle-outline'"
      size="12"
      class="me-1"
    ></v-icon>
    <span>
      {{ isAvailable ? 'موجود' : 'ناموجود' }}
      <template v-if="formattedQuantity !== null"> ({{ formattedQuantity }})</template>
    </span>
  </span>
</template>

<style scoped>
.fm-badge {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 3px 10px;
  border-radius: var(--fm-radius-full);
  font-size: 0.75rem;
  font-weight: 600;
  white-space: nowrap;
}

.fm-badge-sm {
  padding: 2px 7px;
  font-size: 0.7rem;
}

.fm-badge-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background-color: currentColor;
}
</style>
