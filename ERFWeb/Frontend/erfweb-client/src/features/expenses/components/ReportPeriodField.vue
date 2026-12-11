<script setup lang="ts">
import { computed, ref } from 'vue';
import { formatDate } from '@/shared/format';

// The report period (Date from / Date to) as one required range. Errors for an empty date show
// only once the parent asks (after a submit attempt); a reversed range shows at once.
const props = defineProps<{ disabled?: boolean; showErrors?: boolean }>();
const from = defineModel<string | null>('from', { required: true });
const to = defineModel<string | null>('to', { required: true });

const iso = (d: Date) =>
  `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
const parse = (value: string) => {
  const [y, m, d] = value.split('-').map(Number);
  return new Date(y ?? 0, (m ?? 1) - 1, d ?? 1);
};

// Weeks run Monday to Sunday.
function presetRange(key: 'thisWeek' | 'lastWeek' | 'thisMonth' | 'lastMonth'): [string, string] {
  const today = new Date();
  const y = today.getFullYear();
  const m = today.getMonth();
  if (key === 'thisMonth') {
    return [iso(new Date(y, m, 1)), iso(new Date(y, m + 1, 0))];
  }
  if (key === 'lastMonth') {
    return [iso(new Date(y, m - 1, 1)), iso(new Date(y, m, 0))];
  }
  const monday = new Date(y, m, today.getDate() - ((today.getDay() + 6) % 7) - (key === 'lastWeek' ? 7 : 0));
  return [iso(monday), iso(new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + 6))];
}

const presets = [
  { key: 'thisWeek', title: 'This week' },
  { key: 'lastWeek', title: 'Last week' },
  { key: 'thisMonth', title: 'This month' },
  { key: 'lastMonth', title: 'Last month' },
] as const;

const activePreset = computed(() => presets.find((p) => {
  const [a, b] = presetRange(p.key);
  return a === from.value && b === to.value;
})?.key);

function applyPreset(key: (typeof presets)[number]['key']) {
  [from.value, to.value] = presetRange(key);
}

const reversed = computed(() => !!from.value && !!to.value && to.value < from.value);
const fromError = computed(() => (props.showErrors && !from.value ? 'Enter the first day.' : undefined));
const toError = computed(() => {
  if (reversed.value) {
    return 'Must be on or after the first day.';
  }
  return props.showErrors && !to.value ? 'Enter the last day.' : undefined;
});
const hasError = computed(() => !!fromError.value || !!toError.value);

const summary = computed(() => {
  if (!from.value || !to.value || reversed.value) {
    return null;
  }
  const days = Math.round((parse(to.value).getTime() - parse(from.value).getTime()) / 86_400_000) + 1;
  return { days: `${days} ${days === 1 ? 'day' : 'days'}`, range: `${formatDate(from.value)} – ${formatDate(to.value)}` };
});

const fromField = ref<{ focus: () => void } | null>(null);
const toField = ref<{ focus: () => void } | null>(null);

/** Moves focus to the first date that still needs fixing. */
function focusFirstError() {
  (!from.value ? fromField.value : toField.value)?.focus();
}

defineExpose({ focusFirstError });
</script>

<template>
  <fieldset class="period" :class="{ 'period--error': hasError }" :disabled="disabled">
    <legend class="period__legend">
      <span class="lbl">Report period</span>
      <span class="period__req">Required</span>
    </legend>

    <div class="period__range">
      <v-text-field
        ref="fromField"
        v-model="from"
        type="date"
        label="From"
        :max="to ?? undefined"
        :error-messages="fromError"
        hide-details="auto"
        aria-required="true"
      />
      <v-icon class="period__arrow" icon="mdi-arrow-right" size="18" aria-hidden="true" />
      <v-text-field
        ref="toField"
        v-model="to"
        type="date"
        label="To"
        :min="from ?? undefined"
        :error-messages="toError"
        hide-details="auto"
        aria-required="true"
      />
    </div>

    <div class="period__foot">
      <div class="period__presets" role="group" aria-label="Quick periods">
        <button
          v-for="p in presets"
          :key="p.key"
          type="button"
          class="period__preset press"
          :class="{ 'period__preset--on': activePreset === p.key }"
          :aria-pressed="activePreset === p.key"
          :disabled="disabled"
          @click="applyPreset(p.key)"
        >
          {{ p.title }}
        </button>
      </div>
      <p class="period__summary" aria-live="polite">
        <template v-if="summary">
          <strong>{{ summary.days }}</strong> · {{ summary.range }}
        </template>
        <template v-else>Expense lines must fall inside this period.</template>
      </p>
    </div>
  </fieldset>
</template>

<style scoped>
.period {
  border: 1px solid var(--line-2);
  border-radius: var(--radius);
  padding: 12px 14px 14px;
  margin: 0;
  min-width: 0;
  transition: border-color 160ms ease;
}
.period--error {
  border-color: rgb(var(--v-theme-error));
}
.period__legend {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 0 6px;
  margin-left: -6px;
}
.period__req {
  font-size: 11px;
  font-weight: 500;
  line-height: 1;
  padding: 3px 7px;
  border-radius: 999px;
  color: var(--brass);
  background: var(--brass-soft);
}
.period__range {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr);
  align-items: start;
  gap: 10px;
  margin-top: 6px;
}
.period__arrow {
  margin-top: 18px;
  color: var(--ink-3);
}
@media (max-width: 599.98px) {
  .period__range {
    grid-template-columns: minmax(0, 1fr);
  }
  .period__arrow {
    display: none;
  }
}
.period__foot {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px 16px;
  margin-top: 12px;
}
.period__presets {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.period__preset {
  font: inherit;
  font-size: 12px;
  line-height: 1;
  padding: 7px 11px;
  border-radius: 999px;
  border: 1px solid var(--line-2);
  background: transparent;
  color: var(--ink-2);
  cursor: pointer;
  transition: border-color 120ms ease, background-color 120ms ease, color 120ms ease, transform var(--dur-press) var(--ease-out);
}
.period__preset:disabled {
  cursor: default;
  opacity: 0.6;
}
.period__preset--on {
  border-color: var(--navy);
  background: var(--navy-soft);
  color: var(--navy);
}
.period__preset:focus-visible {
  outline: 2px solid var(--navy);
  outline-offset: 2px;
}
@media (hover: hover) and (pointer: fine) {
  .period__preset:not(:disabled):not(.period__preset--on):hover {
    border-color: var(--ink-3);
    color: var(--ink);
  }
}
.period__summary {
  margin: 0;
  font-size: 12px;
  color: var(--ink-3);
}
.period__summary strong {
  color: var(--ink);
  font-weight: 600;
}
</style>
