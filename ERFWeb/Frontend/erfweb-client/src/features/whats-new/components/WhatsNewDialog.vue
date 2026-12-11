<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import type { WhatsNewItem } from '@/features/whats-new/releases';

// After sign-in it is mandatory: persistent (no outside click or Esc), no close button, Done only on the last slide.
// `closable` (Help → See what's new) adds a close button and lets Esc and an outside click close it.
const props = defineProps<{ open: boolean; slides: WhatsNewItem[]; closable?: boolean }>();
const emit = defineEmits<{ done: [] }>();

const { compact } = useLayoutMode();
const index = ref(0);
const slide = computed(() => props.slides[index.value]);
const isLast = computed(() => index.value === props.slides.length - 1);

watch(
  () => props.open,
  (open) => {
    if (open) index.value = 0;
  },
);
</script>

<template>
  <v-dialog
    :model-value="open"
    :persistent="!closable"
    max-width="520"
    :fullscreen="compact"
    @update:model-value="(v: boolean) => !v && emit('done')"
  >
    <v-card v-if="slide" class="whats-new">
      <div class="whats-new__head">
        <span class="whats-new__eyebrow">What's new · v{{ slide.version }}</span>
        <div class="whats-new__steps" :aria-label="`Update ${index + 1} of ${slides.length}`">
          <span v-for="i in slides.length" :key="i" class="whats-new__dot" :class="{ 'whats-new__dot--on': i - 1 === index }" />
        </div>
        <v-btn v-if="closable" icon="mdi-close" variant="text" size="small" class="whats-new__close" aria-label="Close" @click="emit('done')" />
      </div>
      <v-card-text class="whats-new__body">
        <v-icon :icon="slide.icon" size="48" class="whats-new__icon" aria-hidden="true" />
        <h2 class="whats-new__title">{{ slide.title }}</h2>
        <p class="whats-new__text">{{ slide.text }}</p>
      </v-card-text>
      <v-divider />
      <v-card-actions class="px-4 py-3">
        <v-btn v-if="index > 0" class="press" variant="text" prepend-icon="mdi-chevron-left" @click="index--">Back</v-btn>
        <v-spacer />
        <span class="text-body-2 text-medium-emphasis mr-2">{{ index + 1 }} of {{ slides.length }}</span>
        <!-- One button, so keyboard focus stays on it when Next becomes Done. -->
        <v-btn
          class="press"
          color="primary"
          variant="flat"
          :append-icon="isLast ? undefined : 'mdi-chevron-right'"
          autofocus
          @click="isLast ? emit('done') : index++"
        >
          {{ isLast ? 'Done' : 'Next' }}
        </v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.whats-new {
  display: flex;
  flex-direction: column;
}
.whats-new__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 18px 24px;
  color: var(--on-brand);
  background:
    radial-gradient(320px 140px at 100% 0%, rgba(120, 200, 140, 0.25), transparent 70%),
    linear-gradient(135deg, var(--brand-2), var(--brand-1));
}
.whats-new__eyebrow {
  font-size: 12px;
  letter-spacing: 0.06em;
  text-transform: uppercase;
  color: var(--brand-accent);
}
.whats-new__steps {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 6px;
  margin-left: auto;
}
.whats-new__close {
  margin: -8px -12px -8px 0;
  color: var(--on-brand);
}
.whats-new__dot {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  background: rgba(255, 255, 255, 0.35);
  transition: background 0.2s, transform 0.2s;
}
.whats-new__dot--on {
  background: var(--brand-accent);
  transform: scale(1.25);
}
.whats-new__body {
  flex: 1;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  padding: 32px 28px !important;
  min-height: 240px;
}
.whats-new__icon {
  color: var(--brass);
  margin-bottom: 12px;
}
.whats-new__title {
  margin: 0 0 8px;
  font-size: 20px;
  font-weight: 600;
  color: var(--ink);
}
.whats-new__text {
  margin: 0;
  font-size: 15px;
  line-height: 1.5;
  max-width: 400px;
  text-wrap: pretty;
}
</style>
