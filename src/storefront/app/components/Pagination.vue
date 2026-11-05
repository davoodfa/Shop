<script setup lang="ts">
const props = defineProps<{
  pageNumber: number
  totalPages: number
  hasPreviousPage: boolean
  hasNextPage: boolean
}>()

const route = useRoute()

const getPageUrl = (page: number) => {
  return {
    path: route.path,
    query: {
      ...route.query,
      page: page === 1 ? undefined : page
    }
  }
}
</script>

<template>
  <div v-if="totalPages > 1" class="flex items-center justify-center gap-2 py-8">
    <!-- Previous Page -->
    <NuxtLink
      v-if="hasPreviousPage"
      :to="getPageUrl(pageNumber - 1)"
      class="px-4 py-2 text-sm font-medium text-slate-700 bg-white border border-slate-200 rounded-xl hover:bg-slate-50 transition"
      rel="prev"
    >
      قبلی
    </NuxtLink>
    <span
      v-else
      class="px-4 py-2 text-sm font-medium text-slate-300 bg-slate-50 border border-slate-100 rounded-xl cursor-not-allowed"
    >
      قبلی
    </span>

    <!-- Page Numbers -->
    <template v-for="p in totalPages" :key="p">
      <NuxtLink
        v-if="p === pageNumber"
        :to="getPageUrl(p)"
        class="w-10 h-10 flex items-center justify-center text-sm font-bold text-white bg-blue-600 rounded-xl shadow-sm"
        aria-current="page"
      >
        {{ p }}
      </NuxtLink>
      <NuxtLink
        v-else-if="p === 1 || p === totalPages || Math.abs(p - pageNumber) <= 2"
        :to="getPageUrl(p)"
        class="w-10 h-10 flex items-center justify-center text-sm font-medium text-slate-700 bg-white border border-slate-200 rounded-xl hover:bg-slate-50 transition"
      >
        {{ p }}
      </NuxtLink>
      <span
        v-else-if="Math.abs(p - pageNumber) === 3"
        class="w-6 text-center text-slate-400"
      >
        ...
      </span>
    </template>

    <!-- Next Page -->
    <NuxtLink
      v-if="hasNextPage"
      :to="getPageUrl(pageNumber + 1)"
      class="px-4 py-2 text-sm font-medium text-slate-700 bg-white border border-slate-200 rounded-xl hover:bg-slate-50 transition"
      rel="next"
    >
      بعدی
    </NuxtLink>
    <span
      v-else
      class="px-4 py-2 text-sm font-medium text-slate-300 bg-slate-50 border border-slate-100 rounded-xl cursor-not-allowed"
    >
      بعدی
    </span>
  </div>
</template>
