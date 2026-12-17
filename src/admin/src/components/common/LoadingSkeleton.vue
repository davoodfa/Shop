<script setup lang="ts">
withDefaults(
  defineProps<{
    rows?: number
  }>(),
  {
    rows: 6
  }
)
</script>

<template>
  <div class="fm-loading-skeleton pa-4">
    <div v-for="i in rows" :key="i" class="skeleton-row d-flex align-center gap-4 py-3">
      <!-- Thumbnail skeleton -->
      <div class="skeleton-thumb"></div>

      <!-- Main content skeletons -->
      <div class="d-flex flex-column gap-2 flex-grow-1">
        <div class="skeleton-line line-long"></div>
        <div class="skeleton-line line-short"></div>
      </div>

      <!-- Pill skeleton -->
      <div class="skeleton-pill"></div>

      <!-- Price skeleton -->
      <div class="skeleton-line line-price"></div>

      <!-- Actions skeleton -->
      <div class="d-flex gap-2">
        <div class="skeleton-action"></div>
        <div class="skeleton-action"></div>
        <div class="skeleton-action"></div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.fm-loading-skeleton {
  width: 100%;
}

.skeleton-row {
  border-bottom: 1px solid var(--fm-border-subtle);
}

.skeleton-row:last-child {
  border-bottom: none;
}

.skeleton-thumb {
  width: 44px;
  height: 44px;
  border-radius: var(--fm-radius-md);
  background: linear-gradient(90deg, #f1f5f9 25%, #e2e8f0 50%, #f1f5f9 75%);
  background-size: 200% 100%;
  animation: skeleton-pulse 1.5s infinite;
  flex-shrink: 0;
}

.skeleton-line {
  height: 14px;
  border-radius: 4px;
  background: linear-gradient(90deg, #f1f5f9 25%, #e2e8f0 50%, #f1f5f9 75%);
  background-size: 200% 100%;
  animation: skeleton-pulse 1.5s infinite;
}

.line-long {
  width: 60%;
  max-width: 240px;
}

.line-short {
  width: 35%;
  max-width: 140px;
  height: 10px;
}

.line-price {
  width: 80px;
}

.skeleton-pill {
  width: 70px;
  height: 24px;
  border-radius: 12px;
  background: linear-gradient(90deg, #f1f5f9 25%, #e2e8f0 50%, #f1f5f9 75%);
  background-size: 200% 100%;
  animation: skeleton-pulse 1.5s infinite;
}

.skeleton-action {
  width: 28px;
  height: 28px;
  border-radius: 6px;
  background: linear-gradient(90deg, #f1f5f9 25%, #e2e8f0 50%, #f1f5f9 75%);
  background-size: 200% 100%;
  animation: skeleton-pulse 1.5s infinite;
}

@keyframes skeleton-pulse {
  0% {
    background-position: 200% 0;
  }
  100% {
    background-position: -200% 0;
  }
}
</style>
