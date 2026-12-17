<script setup lang="ts">
interface BreadcrumbItem {
  title: string
  to?: string
  disabled?: boolean
}

defineProps<{
  title: string
  description?: string
  breadcrumbs?: BreadcrumbItem[]
  badgeText?: string | number
}>()
</script>

<template>
  <div class="fm-page-header mb-6">
    <!-- Breadcrumbs -->
    <nav v-if="breadcrumbs && breadcrumbs.length" class="fm-breadcrumbs mb-2" aria-label="Breadcrumb">
      <ol class="d-flex align-center flex-wrap list-none pa-0 ma-0">
        <li v-for="(item, index) in breadcrumbs" :key="index" class="d-flex align-center">
          <router-link
            v-if="item.to && !item.disabled"
            :to="item.to"
            class="fm-breadcrumb-link text-decoration-none"
          >
            {{ item.title }}
          </router-link>
          <span v-else class="fm-breadcrumb-current">
            {{ item.title }}
          </span>

          <v-icon
            v-if="index < breadcrumbs.length - 1"
            icon="mdi-chevron-left"
            size="14"
            class="mx-1 text-slate-400"
          ></v-icon>
        </li>
      </ol>
    </nav>

    <!-- Main Header Content -->
    <div class="d-flex flex-column flex-sm-row align-sm-center justify-space-between gap-4">
      <div class="header-titles">
        <div class="d-flex align-center gap-3">
          <h1 class="fm-page-title ma-0">{{ title }}</h1>
          <span v-if="badgeText !== undefined" class="fm-header-counter">
            {{ typeof badgeText === 'number' ? new Intl.NumberFormat('fa-IR').format(badgeText) : badgeText }} کالا
          </span>
        </div>
        <p v-if="description" class="fm-page-description mt-1 mb-0">{{ description }}</p>
      </div>

      <!-- Action Buttons -->
      <div class="header-actions d-flex align-center flex-wrap gap-2">
        <slot name="actions"></slot>
      </div>
    </div>
  </div>
</template>

<style scoped>
.fm-page-header {
  position: relative;
}

.fm-breadcrumbs {
  font-size: 0.8125rem;
  color: var(--fm-color-slate-500);
}

.fm-breadcrumb-link {
  color: var(--fm-color-slate-500);
  transition: color 0.15s ease;
}

.fm-breadcrumb-link:hover {
  color: var(--fm-color-primary);
}

.fm-breadcrumb-current {
  color: var(--fm-color-slate-800);
  font-weight: 500;
}

.fm-page-title {
  font-size: 1.5rem;
  font-weight: var(--fm-weight-page-title);
  color: var(--fm-color-slate-900);
  letter-spacing: -0.01em;
}

.fm-header-counter {
  display: inline-flex;
  align-items: center;
  padding: 2px 10px;
  background-color: var(--fm-color-primary-50);
  color: var(--fm-color-primary);
  border: 1px solid var(--fm-color-primary-200);
  border-radius: var(--fm-radius-full);
  font-size: 0.8125rem;
  font-weight: 600;
}

.fm-page-description {
  font-size: 0.875rem;
  color: var(--fm-color-slate-500);
  font-weight: var(--fm-weight-secondary);
}

@media (max-width: 600px) {
  .fm-page-title {
    font-size: 1.25rem;
  }
}
</style>
