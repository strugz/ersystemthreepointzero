<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { expensesApi } from '../api';
import type { CopyRecipient, CopyRecipientOption } from '../types';

/** Picks who gets the VISMIN copy of a report. The server searches, since it lists only the first 50 accounts. */
const props = withDefaults(
  defineProps<{
    modelValue: number[];
    /** The people already picked, so their names show before any search. */
    known?: CopyRecipient[];
    errorMessages?: string[];
  }>(),
  { known: () => [], errorMessages: undefined },
);
const emit = defineEmits<{ 'update:modelValue': [value: number[]] }>();

const SEARCH_DELAY_MS = 300;

const found = ref<CopyRecipientOption[]>([]);
const names = ref(new Map<number, string>());
const search = ref('');
const loading = ref(false);
const failed = ref(false);
let timer: ReturnType<typeof setTimeout> | undefined;
let latest = 0;

watch(
  () => props.known,
  (people) => people.forEach((p) => names.value.set(p.userId, p.fullName)),
  { immediate: true },
);

async function load(term: string) {
  const request = ++latest;
  loading.value = true;
  try {
    const result = await expensesApi.copyRecipients(term || undefined);
    if (request !== latest) return;
    found.value = result;
    result.forEach((p) => names.value.set(p.userId, p.fullName));
    failed.value = false;
  } catch {
    if (request === latest) failed.value = true;
  } finally {
    if (request === latest) loading.value = false;
  }
}

onMounted(() => load(''));
watch(search, (value) => {
  clearTimeout(timer);
  timer = setTimeout(() => load(value.trim()), SEARCH_DELAY_MS);
});
onBeforeUnmount(() => clearTimeout(timer));

// People already picked stay listed while a search shows others, so their chips keep their names.
const items = computed(() => {
  const listed = new Set(found.value.map((p) => p.userId));
  return [
    ...found.value.map((p) => ({ value: p.userId, title: p.fullName, subtitle: [p.position, p.department].filter(Boolean).join(' · ') || undefined })),
    ...props.modelValue
      .filter((id) => !listed.has(id))
      .map((id) => ({ value: id, title: names.value.get(id) ?? 'Loading…', subtitle: undefined })),
  ];
});
</script>

<template>
  <v-autocomplete
    v-model:search="search"
    :model-value="modelValue"
    :items="items"
    item-props
    no-filter
    multiple
    chips
    closable-chips
    clear-on-select
    label="Send the R47 copy to"
    placeholder="Search a name"
    hint="They get an SMS and an email with the R47 when this report is fully approved. Up to 10 people."
    persistent-hint
    :loading="loading"
    :no-data-text="failed ? 'Unable to load the names. Try again.' : loading ? 'Searching…' : 'No one found'"
    :error-messages="errorMessages"
    @update:model-value="(v) => emit('update:modelValue', v as number[])"
  />
</template>
