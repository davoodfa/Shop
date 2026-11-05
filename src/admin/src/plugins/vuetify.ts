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
          primary: '#1976D2',
          secondary: '#455A64',
          accent: '#00B0FF',
          success: '#2E7D32',
          warning: '#F57C00',
          error: '#D32F2F',
          info: '#0288D1',
          background: '#F8FAFC',
          surface: '#FFFFFF'
        }
      }
    }
  }
})
