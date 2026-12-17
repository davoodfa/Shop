<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'

// Managers
import PagesManager from './components/PagesManager.vue'
import HomepageBuilder from './components/HomepageBuilder.vue'
import MediaLibraryManager from './components/MediaLibraryManager.vue'
import BannersManager from './components/BannersManager.vue'
import ArticlesManager from './components/ArticlesManager.vue'
import MenusManager from './components/MenusManager.vue'
import LandingPagesManager from './components/LandingPagesManager.vue'
import SeoPublishingManager from './components/SeoPublishingManager.vue'

const route = useRoute()
const router = useRouter()

const activeTab = ref('pages')

const tabs = [
  { id: 'pages', label: 'صفحات سایت', icon: 'mdi-file-document-outline', badge: null },
  { id: 'homepage', label: 'سازنده صفحه اصلی', icon: 'mdi-view-dashboard-outline', badge: 'تعاملی' },
  { id: 'media', label: 'کتابخانه رسانه', icon: 'mdi-folder-image', badge: null },
  { id: 'banners', label: 'بنرها و کمپین‌ها', icon: 'mdi-image-multiple-outline', badge: null },
  { id: 'articles', label: 'وبلاگ و مقالات', icon: 'mdi-post-outline', badge: null },
  { id: 'menus', label: 'منوهای ناوبری', icon: 'mdi-menu', badge: null },
  { id: 'landing', label: 'صفحات فرود (Landing)', icon: 'mdi-rocket-launch-outline', badge: null },
  { id: 'seo', label: 'سئو و انتشار', icon: 'mdi-google', badge: null }
]

// Sync with route query
onMounted(() => {
  const queryTab = route.query.tab as string
  if (queryTab && tabs.some(t => t.id === queryTab)) {
    activeTab.value = queryTab
  }
})

watch(activeTab, (newTab) => {
  if (route.query.tab !== newTab) {
    router.replace({ query: { ...route.query, tab: newTab } })
  }
})
</script>

<template>
  <div class="cms-view-container">
    <!-- Header -->
    <div class="cms-header">
      <div class="cms-header-content">
        <div class="d-flex align-center gap-3">
          <div class="header-icon-box">
            <v-icon icon="mdi-newspaper-variant-multiple-outline" size="28" color="primary" />
          </div>
          <div>
            <h1 class="header-title">مدیریت محتوا و ویترین فروشگاه</h1>
            <p class="header-subtitle">
              سامانه جامع مدیریت محتوای FreshMart — طراحی صفحات، بنرها، چیدمان صفحه اصلی، مقالات وبلاگ و سئو بدون نیاز به کدنویسی
            </p>
          </div>
        </div>
      </div>

      <!-- Navigation Tabs -->
      <div class="cms-tabs-bar">
        <v-tabs
          v-model="activeTab"
          color="primary"
          show-arrows
          align-tabs="start"
          density="comfortable"
          class="cms-tabs"
        >
          <v-tab
            v-for="t in tabs"
            :key="t.id"
            :value="t.id"
            class="cms-tab-item"
          >
            <v-icon :icon="t.icon" start size="19" />
            <span class="tab-label">{{ t.label }}</span>
            <v-chip
              v-if="t.badge"
              size="x-small"
              color="primary"
              variant="flat"
              class="mr-2"
            >
              {{ t.badge }}
            </v-chip>
          </v-tab>
        </v-tabs>
      </div>
    </div>

    <!-- Tab Content -->
    <div class="cms-content-body mt-4">
      <div v-show="activeTab === 'pages'">
        <PagesManager />
      </div>

      <div v-show="activeTab === 'homepage'">
        <HomepageBuilder />
      </div>

      <div v-show="activeTab === 'media'">
        <MediaLibraryManager />
      </div>

      <div v-show="activeTab === 'banners'">
        <BannersManager />
      </div>

      <div v-show="activeTab === 'articles'">
        <ArticlesManager />
      </div>

      <div v-show="activeTab === 'menus'">
        <MenusManager />
      </div>

      <div v-show="activeTab === 'landing'">
        <LandingPagesManager />
      </div>

      <div v-show="activeTab === 'seo'">
        <SeoPublishingManager />
      </div>
    </div>
  </div>
</template>

<style scoped>
.cms-view-container {
  display: flex;
  flex-direction: column;
  min-height: 100%;
  direction: rtl;
}

.cms-header {
  background: rgb(var(--v-theme-surface));
  border-radius: 12px;
  border: 1px solid rgba(var(--v-border-color), 0.12);
  padding: 20px 24px 0 24px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.04);
}

.cms-header-content {
  margin-bottom: 16px;
}

.header-icon-box {
  width: 52px;
  height: 52px;
  border-radius: 12px;
  background: rgba(var(--v-theme-primary), 0.1);
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.header-title {
  font-size: 1.25rem;
  font-weight: 700;
  color: rgb(var(--v-theme-on-surface));
  margin: 0;
}

.header-subtitle {
  font-size: 0.875rem;
  color: rgb(var(--v-theme-on-surface-variant));
  margin: 4px 0 0 0;
}

.cms-tabs-bar {
  border-top: 1px solid rgba(var(--v-border-color), 0.08);
}

.cms-tabs {
  margin-bottom: -1px;
}

.cms-tab-item {
  font-weight: 600;
  font-size: 0.875rem;
  text-transform: none;
  letter-spacing: normal;
  min-height: 48px;
}

.tab-label {
  margin-inline-start: 4px;
}

.cms-content-body {
  flex: 1;
}
</style>
