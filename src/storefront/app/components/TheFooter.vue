<template>
  <footer class="bg-slate-900 text-slate-300 mt-auto pt-16 pb-8 border-t border-slate-800">
    <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
      <!-- Trust Badges -->
      <div class="grid grid-cols-2 md:grid-cols-4 gap-6 pb-12 border-b border-slate-800">
        <div class="flex items-center gap-3">
          <div class="w-12 h-12 rounded-xl bg-blue-900/40 text-blue-400 flex items-center justify-center flex-shrink-0">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">ضمانت اصالت کالا</h4>
            <p class="text-xs text-slate-400 mt-0.5">۱۰۰٪ اصل و معتبر</p>
          </div>
        </div>

        <div class="flex items-center gap-3">
          <div class="w-12 h-12 rounded-xl bg-blue-900/40 text-blue-400 flex items-center justify-center flex-shrink-0">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">ارسال سریع و اکسپرس</h4>
            <p class="text-xs text-slate-400 mt-0.5">تحویل در سریع‌ترین زمان</p>
          </div>
        </div>

        <div class="flex items-center gap-3">
          <div class="w-12 h-12 rounded-xl bg-blue-900/40 text-blue-400 flex items-center justify-center flex-shrink-0">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">۷ روز ضمانت بازگشت</h4>
            <p class="text-xs text-slate-400 mt-0.5">امکان مرجوعی کالا</p>
          </div>
        </div>

        <div class="flex items-center gap-3">
          <div class="w-12 h-12 rounded-xl bg-blue-900/40 text-blue-400 flex items-center justify-center flex-shrink-0">
            <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
            </svg>
          </div>
          <div>
            <h4 class="text-sm font-bold text-white">پرداخت امن آنلاین</h4>
            <p class="text-xs text-slate-400 mt-0.5">درگاه معتبر شاپرکی</p>
          </div>
        </div>
      </div>

      <!-- Links Grid -->
      <div class="grid grid-cols-1 md:grid-cols-4 gap-8 py-12">
        <div>
          <h3 class="text-white font-bold text-base mb-4">فروشگاه آنلاین</h3>
          <p class="text-sm text-slate-400 leading-relaxed">
            ما متعهد به ارائه برترین کالاهای دیجیتال، لوازم خانگی و پوشاک با تضمین اصالت و بهترین قیمت بازار هستیم. خرید لذت‌بخش و بی‌دغدغه هدف همیشگی ماست.
          </p>
        </div>

        <div>
          <h3 class="text-white font-bold text-base mb-4">دسترسی سریع</h3>
          <ul class="space-y-2.5 text-sm">
            <li><NuxtLink to="/products" class="hover:text-white transition">همه محصولات</NuxtLink></li>
            <li><NuxtLink to="/page/about-us" class="hover:text-white transition">درباره ما</NuxtLink></li>
            <li><NuxtLink to="/contact" class="hover:text-white transition">تماس با ما</NuxtLink></li>
            <li><NuxtLink to="/cart" class="hover:text-white transition">سبد خرید</NuxtLink></li>
          </ul>
        </div>

        <div>
          <h3 class="text-white font-bold text-base mb-4">خدمات مشتریان</h3>
          <ul class="space-y-2.5 text-sm">
            <li><NuxtLink to="/page/terms" class="hover:text-white transition">قوانین و مقررات</NuxtLink></li>
            <li><NuxtLink to="/page/privacy-policy" class="hover:text-white transition">حریم خصوصی</NuxtLink></li>
            <li><NuxtLink to="/profile/orders" class="hover:text-white transition">پیگیری سفارشات</NuxtLink></li>
            <li><NuxtLink to="/page/faq" class="hover:text-white transition">پرسش‌های متداول</NuxtLink></li>
          </ul>
        </div>

        <div>
          <h3 class="text-white font-bold text-base mb-4">تماس با پشتیبانی</h3>
          <ul class="space-y-3 text-sm text-slate-400">
            <li class="flex items-center gap-2">
              <svg class="w-5 h-5 text-blue-400 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 5a2 2 0 012-2h3.28a1 1 0 01.948.684l1.498 4.493a1 1 0 01-.502 1.21l-2.257 1.13a11.042 11.042 0 005.516 5.516l1.13-2.257a1 1 0 011.21-.502l4.493 1.498a1 1 0 01.684.949V19a2 2 0 01-2 2h-1C9.716 21 3 14.284 3 6V5z" />
              </svg>
              <span>۰۲۱-۸۸۸۸۹۹۹۹</span>
            </li>
            <li class="flex items-center gap-2">
              <svg class="w-5 h-5 text-blue-400 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 8l7.89 5.26a2 2 0 002.22 0L21 8M5 19h14a2 2 0 002-2V7a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z" />
              </svg>
              <span>support@shop.local</span>
            </li>
            <li class="flex items-start gap-2">
              <svg class="w-5 h-5 text-blue-400 flex-shrink-0 mt-0.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
              <span>تهران، خیابان ولیعصر، برج فناوری، طبقه ۴</span>
            </li>
          </ul>
        </div>
      </div>

      <!-- Copyright -->
      <div class="pt-8 border-t border-slate-800 text-center text-xs text-slate-500">
        <p>© تمامی حقوق مادی و معنوی این وب‌سایت متعلق به فروشگاه آنلاین می‌باشد.</p>
      </div>
    </div>
  </footer>
</template>
