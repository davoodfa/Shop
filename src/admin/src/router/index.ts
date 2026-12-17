import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/login',
      name: 'Login',
      component: () => import('@/views/LoginView.vue'),
      meta: { guestOnly: true }
    },
    {
      path: '/',
      component: () => import('@/layouts/AdminLayout.vue'),
      meta: { requiresAuth: true },
      children: [
        {
          path: '',
          redirect: '/dashboard'
        },
        {
          path: 'dashboard',
          name: 'Dashboard',
          component: () => import('@/views/DashboardView.vue'),
          meta: { title: 'داشبورد مدیریتی' }
        },
        {
          path: 'products',
          name: 'Products',
          component: () => import('@/views/products/ProductsView.vue'),
          meta: { title: 'مدیریت محصولات' }
        },
        {
          path: 'categories',
          name: 'Categories',
          component: () => import('@/views/categories/CategoriesView.vue'),
          meta: { title: 'دسته‌بندی‌های کاتالوگ' }
        },
        {
          path: 'brands',
          name: 'Brands',
          component: () => import('@/views/brands/BrandsView.vue'),
          meta: { title: 'برندها' }
        },
        {
          path: 'attributes',
          name: 'Attributes',
          component: () => import('@/views/attributes/AttributesView.vue'),
          meta: { title: 'ویژگی‌های کالا' }
        },
        {
          path: 'inventory',
          name: 'Inventory',
          component: () => import('@/views/inventory/InventoryView.vue'),
          meta: { title: 'مدیریت انبار و موجودی' }
        },
        {
          path: 'orders',
          name: 'Orders',
          component: () => import('@/views/orders/OrdersView.vue'),
          meta: { title: 'سفارش‌های فروشگاه' }
        },
        {
          path: 'payments',
          name: 'Payments',
          component: () => import('@/views/payments/PaymentsView.vue'),
          meta: { title: 'تراکنش‌های مالی و پرداخت' }
        },
        {
          path: 'payment-gateways',
          name: 'PaymentGateways',
          component: () => import('@/views/payments/PaymentGatewaysView.vue'),
          meta: { title: 'درگاه‌های پرداخت' }
        },
        {
          path: 'customers',
          name: 'Customers',
          component: () => import('@/views/customers/CustomersView.vue'),
          meta: { title: 'مدیریت مشتریان' }
        },
        {
          path: 'promotions',
          name: 'Promotions',
          component: () => import('@/views/promotions/PromotionsView.vue'),
          meta: { title: 'تخفیف‌ها و کمپین‌ها' }
        },
        {
          path: 'shipping',
          name: 'Shipping',
          component: () => import('@/views/shipping/ShippingView.vue'),
          meta: { title: 'روش‌ها و مناطق ارسال' }
        },
        {
          path: 'reviews',
          name: 'Reviews',
          component: () => import('@/views/reviews/ReviewsView.vue'),
          meta: { title: 'مدیریت نظرات خریداران' }
        },
        {
          path: 'sms',
          name: 'SmsManagement',
          component: () => import('@/views/sms/SmsManagementView.vue'),
          meta: { title: 'مدیریت سامانه پیامک و SMS.ir' }
        },
        {
          path: 'notifications',
          name: 'Notifications',
          component: () => import('@/views/sms/SmsManagementView.vue'),
          meta: { title: 'قالب‌ها و سیستم اطلاع‌رسانی' }
        },
        {
          path: 'cms',
          name: 'CMS',
          component: () => import('@/views/cms/CmsView.vue'),
          meta: { title: 'مدیریت صفحات محتوا و سکشن‌ها' }
        },
        {
          path: 'articles',
          name: 'Articles',
          component: () => import('@/views/articles/ArticlesView.vue'),
          meta: { title: 'مجله و مقالات فروشگاه' }
        },
        {
          path: 'seo',
          name: 'SEO',
          component: () => import('@/views/seo/SeoView.vue'),
          meta: { title: 'تنظیمات سئو و متادیتا' }
        },
        {
          path: 'users',
          name: 'UsersAndRoles',
          component: () => import('@/views/users/UsersRolesView.vue'),
          meta: { title: 'کاربران و نقش‌ها' }
        },
        {
          path: 'reports',
          name: 'Reports',
          component: () => import('@/views/reports/ReportsView.vue'),
          meta: { title: 'گزارش‌های فروش و آمار' }
        },
        {
          path: 'settings',
          name: 'Settings',
          component: () => import('@/views/settings/SettingsView.vue'),
          meta: { title: 'تنظیمات عمومی فروشگاه' }
        },
        {
          path: 'demo-data',
          name: 'DemoData',
          component: () => import('@/views/system/DemoDataManagerView.vue'),
          meta: { title: 'مدیریت اطلاعات نمونه و راه‌اندازی فروشگاه' }
        },
        {
          path: 'store-setup',
          name: 'StoreSetup',
          component: () => import('@/views/system/StoreSetupWizardView.vue'),
          meta: { title: 'راه‌اندازی فروشگاه جدید' }
        },
        {
          path: 'audit-logs',
          name: 'AuditLogs',
          component: () => import('@/views/audit/AuditLogsView.vue'),
          meta: { title: 'سوابق و لاگ‌های امنیتی (Audit)' }
        }
      ]
    }
  ]
})

router.beforeEach((to, _from, next) => {
  const authStore = useAuthStore()

  if (to.meta.requiresAuth && !authStore.isAuthenticated) {
    next({ name: 'Login', query: { redirect: to.fullPath } })
  } else if (to.meta.guestOnly && authStore.isAuthenticated) {
    next({ name: 'Dashboard' })
  } else {
    next()
  }
})

export default router
