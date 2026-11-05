<script setup lang="ts">
import type { BreadcrumbItem } from '~/composables/useSeo'

defineProps<{
  items: BreadcrumbItem[]
}>()
</script>

<template>
  <nav aria-label="مسیر راهنما" class="py-3 px-1 text-xs text-slate-500">
    <ol class="flex items-center flex-wrap gap-2" itemscope itemtype="https://schema.org/BreadcrumbList">
      <li class="flex items-center gap-2" itemprop="itemListElement" itemscope itemtype="https://schema.org/ListItem">
        <NuxtLink to="/" class="hover:text-blue-600 transition" itemprop="item">
          <span itemprop="name">خانه</span>
        </NuxtLink>
        <meta itemprop="position" content="1" />
        <span class="text-slate-300">/</span>
      </li>

      <li
        v-for="(item, index) in items"
        :key="item.path"
        class="flex items-center gap-2"
        itemprop="itemListElement"
        itemscope
        itemtype="https://schema.org/ListItem"
      >
        <template v-if="index === items.length - 1">
          <span class="text-slate-800 font-medium truncate max-w-xs" itemprop="name">
            {{ item.name }}
          </span>
          <meta itemprop="item" :content="item.path" />
        </template>
        <template v-else>
          <NuxtLink :to="item.path" class="hover:text-blue-600 transition" itemprop="item">
            <span itemprop="name">{{ item.name }}</span>
          </NuxtLink>
          <span class="text-slate-300">/</span>
        </template>
        <meta itemprop="position" :content="String(index + 2)" />
      </li>
    </ol>
  </nav>
</template>
