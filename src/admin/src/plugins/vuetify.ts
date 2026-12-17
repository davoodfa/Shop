import 'vuetify/styles'
import '@mdi/font/css/materialdesignicons.css'
import { createVuetify } from 'vuetify'
import { fa } from 'vuetify/locale'

export default createVuetify({
  locale: {
    locale: 'fa',
    fallback: 'fa',
    messages: { fa },
    rtl: {
      fa: true
    }
  },
  theme: {
    defaultTheme: 'light',
    themes: {
      light: {
        dark: false,
        colors: {
          primary: '#16a34a',
          'primary-darken-1': '#15803d',
          'primary-lighten-1': '#22c55e',
          'primary-lighten-5': '#f0fdf4',
          secondary: '#334155',
          accent: '#0d9488',
          success: '#16a34a',
          warning: '#d97706',
          error: '#dc2626',
          info: '#0284c7',
          background: '#f8fafc',
          surface: '#ffffff',
          'surface-variant': '#f1f5f9',
          'on-surface-variant': '#64748b'
        }
      }
    }
  },
  defaults: {
    VCard: {
      elevation: 0,
      rounded: 'xl'
    },
    VBtn: {
      elevation: 0,
      rounded: 'lg'
    },
    VTextField: {
      variant: 'outlined',
      density: 'compact'
    },
    VSelect: {
      variant: 'outlined',
      density: 'compact'
    },
    VTextarea: {
      variant: 'outlined',
      density: 'compact'
    },
    VTable: {
      density: 'comfortable'
    }
  }
})
