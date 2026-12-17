<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    price: number
    compareAtPrice?: number | null
    currency?: string
    size?: 'small' | 'default' | 'large'
  }>(),
  {
    compareAtPrice: null,
    currency: 'تومان',
    size: 'default'
  }
)

const formattedPrice = computed(() => {
  return new Intl.NumberFormat('fa-IR').format(props.price || 0)
})

const formattedComparePrice = computed(() => {
  if (!props.compareAtPrice || props.compareAtPrice <= props.price) return null
  return new Intl.NumberFormat('fa-IR').format(props.compareAtPrice)
})

const discountPercent = computed(() => {
  if (!props.compareAtPrice || props.compareAtPrice <= props.price) return 0
  return Math.round(((props.compareAtPrice - props.price) / props.compareAtPrice) * 100)
})
</script>

<template>
  <div class="fm-price-wrapper d-inline-flex flex-column" :class="`size-${size}`">
    <div class="d-flex align-center gap-1">
      <span class="fm-price-value">{{ formattedPrice }}</span>
      <span class="fm-currency">{{ currency }}</span>
    </div>

    <div v-if="formattedComparePrice" class="d-flex align-center gap-1 mt-n1">
      <span class="fm-compare-price text-decoration-line-through">{{ formattedComparePrice }}</span>
      <span v-if="discountPercent > 0" class="fm-discount-pill">
        ٪{{ new Intl.NumberFormat('fa-IR').format(discountPercent) }}
      </span>
    </div>
  </div>
</template>

<style scoped>
.fm-price-wrapper {
  line-height: 1.3;
}

.fm-price-value {
  font-weight: var(--fm-weight-price);
  color: var(--fm-color-slate-900);
}

.fm-currency {
  font-size: 0.75rem;
  color: var(--fm-color-slate-500);
  font-weight: 400;
}

.fm-compare-price {
  font-size: 0.75rem;
  color: var(--fm-color-slate-400);
}

.fm-discount-pill {
  font-size: 0.65rem;
  font-weight: 700;
  padding: 1px 4px;
  background-color: var(--fm-color-danger-bg);
  color: var(--fm-color-danger);
  border-radius: var(--fm-radius-xs);
}

.size-small .fm-price-value {
  font-size: 0.875rem;
}

.size-default .fm-price-value {
  font-size: 0.95rem;
}

.size-large .fm-price-value {
  font-size: 1.25rem;
}
</style>
