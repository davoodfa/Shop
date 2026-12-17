<script setup lang="ts">
import type { StorefrontMenuDto } from '~/types/api'

const api = useApi()
const { settings, resolveAssetUrl } = useStoreSettings()

const { data: footerMenus } = await useAsyncData('footer-menus', async () => {
  const [quickLinks, support] = await Promise.all([
    api.get<StorefrontMenuDto>('/api/v1/storefront/cms/menus/footer-quick-links').catch(() => null),
    api.get<StorefrontMenuDto>('/api/v1/storefront/cms/menus/footer-support').catch(() => null)
  ])
  return {
    quickLinks: quickLinks?.items || [],
    support: support?.items || []
  }
}, { default: () => ({ quickLinks: [], support: [] }) })
</script>

<template>
  <footer class="bg-slate-900 text-slate-300 mt-auto pt-16 pb-12 border-t border-slate-800">
    <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
      <!-- Trust Badges (Grocery Oriented) -->
      <div class="grid grid-cols-2 md:grid-cols-4 gap-6 pb-12 border-b border-slate-800">
        <div class="flex items-center gap-3.5">
          <div class="w-12 h-12 rounded-2xl bg-primary-900/50 text-primary-400 flex items-center justify-center flex-shrink-0 shadow-inner">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">ارسال اکسپرس زیر ۲ ساعت</h4>
            <p class="text-xs text-slate-400 mt-0.5">با ناوگان اختصاصی و خنک‌کننده</p>
          </div>
        </div>

        <div class="flex items-center gap-3.5">
          <div class="w-12 h-12 rounded-2xl bg-primary-900/50 text-primary-400 flex items-center justify-center flex-shrink-0 shadow-inner">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">تضمین ۱۰۰٪ تازگی</h4>
            <p class="text-xs text-slate-400 mt-0.5">دستچین روز با کنترل کیفی دقیق</p>
          </div>
        </div>

        <div class="flex items-center gap-3.5">
          <div class="w-12 h-12 rounded-2xl bg-primary-900/50 text-primary-400 flex items-center justify-center flex-shrink-0 shadow-inner">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">ضمانت بازگشت کالا</h4>
            <p class="text-xs text-slate-400 mt-0.5">امکان مرجوعی بدون قید و شرط</p>
          </div>
        </div>

        <div class="flex items-center gap-3.5">
          <div class="w-12 h-12 rounded-2xl bg-primary-900/50 text-primary-400 flex items-center justify-center flex-shrink-0 shadow-inner">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 10h18M7 15h1m4 0h1m-7 4h12a3 3 0 003-3V8a3 3 0 00-3-3H6a3 3 0 00-3 3v8a3 3 0 003 3z" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">پرداخت آسان و امن</h4>
            <p class="text-xs text-slate-400 mt-0.5">درگاه شاپرک یا پرداخت در محل</p>
          </div>
        </div>
      </div>

      <!-- Links Grid -->
      <div class="grid grid-cols-1 md:grid-cols-4 gap-8 py-12">
        <div>
          <div class="flex items-center gap-3 mb-4">
            <div class="w-11 h-11 rounded-full bg-white flex items-center justify-center p-1 shadow">
              <img
                :src="resolveAssetUrl(settings.logoUrl, '/images/logo.png')"
                :alt="settings.storeName"
                class="w-full h-full object-contain"
              />
            </div>
            <h3 class="text-white font-black text-lg">{{ settings.storeName }}</h3>
          </div>
          <p class="text-sm text-slate-400 leading-relaxed">
            {{ settings.description || 'فروشگاه اینترنتی با تضمین اصالت کالا، قیمت مناسب و ارسال سریع.' }}
          </p>
        </div>

        <!-- Quick Links / Categories -->
        <div>
          <h3 class="text-white font-bold text-base mb-4">دسترسی سریع</h3>
          <ul v-if="footerMenus?.quickLinks && footerMenus.quickLinks.length > 0" class="space-y-2.5 text-sm">
            <li v-for="item in footerMenus.quickLinks" :key="item.id">
              <NuxtLink :to="item.url" :target="item.target || '_self'" class="hover:text-primary-400 transition">
                {{ item.title }}
              </NuxtLink>
            </li>
          </ul>
          <ul v-else class="space-y-2.5 text-sm">
            <li><NuxtLink to="/c/fresh-fruits" class="hover:text-primary-400 transition">میوه تازه دستچین</NuxtLink></li>
            <li><NuxtLink to="/c/fresh-vegetables" class="hover:text-primary-400 transition">سبزیجات و صیفی‌جات روز</NuxtLink></li>
            <li><NuxtLink to="/c/dairy-and-eggs" class="hover:text-primary-400 transition">لبنیات و فرآورده‌های شیری</NuxtLink></li>
            <li><NuxtLink to="/c/meat-and-poultry" class="hover:text-primary-400 transition">گوشت قرمز و مرغ گرم</NuxtLink></li>
            <li><NuxtLink to="/c/rice-and-grains" class="hover:text-primary-400 transition">برنج اصیل شمال و غلات</NuxtLink></li>
          </ul>
        </div>

        <!-- Customer Services / Dynamic Support Menu -->
        <div>
          <h3 class="text-white font-bold text-base mb-4">خدمات مشتریان</h3>
          <ul v-if="footerMenus?.support && footerMenus.support.length > 0" class="space-y-2.5 text-sm">
            <li v-for="item in footerMenus.support" :key="item.id">
              <NuxtLink :to="item.url" :target="item.target || '_self'" class="hover:text-primary-400 transition">
                {{ item.title }}
              </NuxtLink>
            </li>
          </ul>
          <ul v-else class="space-y-2.5 text-sm">
            <li><NuxtLink to="/blog" class="hover:text-primary-400 transition">مجله و راهنماهای خرید</NuxtLink></li>
            <li><NuxtLink to="/page/about-us" class="hover:text-primary-400 transition">درباره {{ settings.storeName }}</NuxtLink></li>
            <li><NuxtLink to="/page/faq" class="hover:text-primary-400 transition">پرسش‌های متداول (FAQ)</NuxtLink></li>
            <li><NuxtLink to="/page/terms" class="hover:text-primary-400 transition">قوانین و رویه‌های مرجوعی</NuxtLink></li>
            <li><NuxtLink to="/page/privacy-policy" class="hover:text-primary-400 transition">حفظ حریم خصوصی</NuxtLink></li>
            <li><NuxtLink to="/contact" class="hover:text-primary-400 transition">تماس و پشتیبانی</NuxtLink></li>
          </ul>
        </div>

        <div>
          <h3 class="text-white font-bold text-base mb-4">تماس و نشانی</h3>
          <ul class="space-y-3 text-sm text-slate-400">
            <li v-if="settings.contactPhone" class="flex items-center gap-2.5">
              <svg class="w-5 h-5 text-primary-400 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 5a2 2 0 012-2h3.28a1 1 0 01.948.684l1.498 4.493a1 1 0 01-.502 1.21l-2.257 1.13a11.042 11.042 0 005.516 5.516l1.13-2.257a1 1 0 011.21-.502l4.493 1.498a1 1 0 01.684.949V19a2 2 0 01-2 2h-1C9.716 21 3 14.284 3 6V5z" />
              </svg>
              <span>مرکز تماس: <bdi dir="ltr" class="text-white font-bold">{{ settings.contactPhone }}</bdi></span>
            </li>
            <li v-if="settings.contactEmail" class="flex items-center gap-2.5">
              <svg class="w-5 h-5 text-primary-400 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 8l7.89 5.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
              </svg>
              <bdi dir="ltr" class="text-slate-300">{{ settings.contactEmail }}</bdi>
            </li>
            <li v-if="settings.address" class="flex items-start gap-2.5">
              <svg class="w-5 h-5 text-primary-400 flex-shrink-0 mt-0.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
              <span>{{ settings.address }}</span>
            </li>
            <li v-if="!settings.contactPhone && !settings.contactEmail && !settings.address">
              <NuxtLink to="/contact" class="hover:text-primary-400 transition">
                ارسال پیام و ارتباط با پشتیبانی
              </NuxtLink>
            </li>
          </ul>
        </div>
      </div>

      <!-- Bottom Bar -->
      <div class="pt-8 border-t border-slate-800 text-center text-xs text-slate-500 flex flex-col sm:flex-row items-center justify-between gap-4">
        <div>
          © تمامی حقوق این سامانه متعلق به {{ settings.storeName }} می‌باشد.
        </div>
        <div class="bg-white rounded-xl p-2 flex items-center justify-center shadow-sm">
          <a referrerpolicy='origin' target='_blank' href='https://trustseal.enamad.ir/?id=9192153&Code=smBjpaLfJ7z9dBcr7omF2AiufhQeopnA'><img referrerpolicy='origin' src='https://trustseal.enamad.ir/logo.aspx?id=9192153&Code=smBjpaLfJ7z9dBcr7omF2AiufhQeopnA' alt='' style='cursor:pointer' code='smBjpaLfJ7z9dBcr7omF2AiufhQeopnA'></a>
        </div>
      </div>
    </div>
  </footer>
</template>
