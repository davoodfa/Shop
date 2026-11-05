<script setup lang="ts">
const route = useRoute()
const slug = computed(() => route.params.slug as string)
const { setPageSeo } = useSeo()

interface CmsPage {
  title: string
  description: string
  content: string
}

const pagesData: Record<string, CmsPage> = {
  'about-us': {
    title: 'درباره ما',
    description: 'آشنایی با تاریخچه، اهداف و مأموریت فروشگاه آنلاین ما در ارائه بهترین خدمات تجارت الکترونیک.',
    content: `
      <p class="leading-relaxed mb-4">فروشگاه آنلاین ما با هدف ایجاد بستری امن، سریع و لذت‌بخش برای خرید انواع کالاهای اصل و باکیفیت بنیان نهاده شده است. ما با همکاری مستقیم با معتبرترین تأمین‌کنندگان و تولیدکنندگان کشور، توانسته‌ایم واسطه‌ها را حذف کرده و کالاها را با رقابتی‌ترین قیمت به دست مشتریان گرامی برسانیم.</p>
      <h3 class="text-base font-bold text-slate-800 mb-2">اصول کاری ما:</h3>
      <ul class="list-disc list-inside space-y-2 mb-4">
        <li>تضمین ۱۰۰٪ اصالت و سلامت تمامی کالاها</li>
        <li>سرعت بالا در پردازش و تحویل سفارش‌ها</li>
        <li>پشتیبانی همه‌روزه و پاسخگویی مسئولانه به مشتریان</li>
        <li>شفافیت کامل در قیمت‌گذاری و مالیات</li>
      </ul>
    `
  },
  'privacy-policy': {
    title: 'سیاست حفظ حریم خصوصی',
    description: 'قوانین و رویه‌های ما در حفاظت از اطلاعات شخصی و محرمانه کاربران فروشگاه.',
    content: `
      <p class="leading-relaxed mb-4">ما به حریم خصوصی کاربران خود نهایت احترام را می‌گذاریم. اطلاعات ثبت‌شده توسط کاربران (شامل نام، نشانی، شماره تماس و ایمیل) صرفاً جهت پردازش، صدور فاکتور و ارسال سفارش‌ها مورد استفاده قرار گرفته و تحت هیچ شرایطی در اختیار اشخاص ثالث قرار داده نخواهد شد.</p>
      <p class="leading-relaxed mb-4">تمامی رمزهای عبور کاربران به صورت رمزنگاری‌شده و غیرقابل بازگشت (BCrypt Hash) ذخیره می‌گردند و کارکنان فروشگاه نیز دسترسی به رمز عبور شما نخواهند داشت.</p>
    `
  },
  'terms': {
    title: 'شرایط و قوانین استفاده',
    description: 'مقررات عمومی و حقوقی حاکم بر خرید و تعاملات کاربران در فروشگاه اینترنتی.',
    content: `
      <p class="leading-relaxed mb-4">ورود کاربران به وب‌سایت و ثبت سفارش به معنای آگاهی کامل و پذیرش شرایط و قوانین فروشگاه است.</p>
      <h3 class="text-base font-bold text-slate-800 mb-2">قوانین ثبت سفارش و انبارداری:</h3>
      <ul class="list-disc list-inside space-y-2 mb-4">
        <li>رزرو کالا به مدت معین پس از ایجاد سفارش نگهداری شده و در صورت عدم پرداخت در مهلت قانونی، به طور خودکار آزاد خواهد شد.</li>
        <li>قیمت کالاها دقیقاً همان رقم درج‌شده در فاکتور رسمی در لحظه ثبت سفارش می‌باشد.</li>
        <li>امکان انصراف از خرید تا پیش از ارسال مرسوله برای خریدار میسر است.</li>
      </ul>
    `
  },
  'faq': {
    title: 'پرسش‌های متداول',
    description: 'پاسخ به سوالات متداول خریداران پیرامون سفارش، نحوه پرداخت و پیگیری مرسولات.',
    content: `
      <div class="space-y-4">
        <div class="border border-slate-100 p-4 rounded-2xl bg-slate-50">
          <h4 class="font-bold text-slate-800 mb-1">چگونه سفارش خود را پیگیری کنم؟</h4>
          <p class="text-xs text-slate-600">پس از ارسال کالا، کد رهگیری پستی پیامک شده و در بخش «سفارش‌های من» در پروفایل کاربری نیز قابل مشاهده و استعلام آنلاین است.</p>
        </div>
        <div class="border border-slate-100 p-4 rounded-2xl bg-slate-50">
          <h4 class="font-bold text-slate-800 mb-1">شرایط ارسال رایگان چگونه است؟</h4>
          <p class="text-xs text-slate-600">برای خریدهای بالای ۲ میلیون تومان، هزینه ارسال به سراسر کشور رایگان محاسبه خواهد شد.</p>
        </div>
        <div class="border border-slate-100 p-4 rounded-2xl bg-slate-50">
          <h4 class="font-bold text-slate-800 mb-1">آیا امکان بازگشت کالا وجود دارد؟</h4>
          <p class="text-xs text-slate-600">بله، تمامی کالاها دارای ۷ روز ضمانت بازگشت طبق ضوابط سلامت بسته‌بندی هستند.</p>
        </div>
      </div>
    `
  }
}

const pageData = computed(() => pagesData[slug.value] || null)

if (!pageData.value) {
  throw createError({ statusCode: 404, statusMessage: 'صفحه درخواستی یافت نشد.' })
}

setPageSeo({
  title: pageData.value.title,
  description: pageData.value.description,
  canonicalPath: `/page/${slug.value}`,
  breadcrumbs: [
    { name: pageData.value.title, path: `/page/${slug.value}` }
  ]
})
</script>

<template>
  <div v-if="pageData" class="max-w-4xl mx-auto px-4 py-8 space-y-6">
    <Breadcrumbs :items="[{ name: pageData.title, path: `/page/${slug}` }]" />

    <div class="bg-white p-8 sm:p-12 rounded-3xl border border-slate-100 shadow-sm space-y-6">
      <h1 class="text-2xl sm:text-3xl font-black text-slate-800 pb-4 border-b border-slate-100">
        {{ pageData.title }}
      </h1>

      <div class="prose max-w-none text-slate-600 text-sm leading-relaxed" v-html="pageData.content"></div>
    </div>
  </div>
</template>
