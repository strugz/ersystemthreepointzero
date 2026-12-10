<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { describeError } from '@/shared/composables/useSnackbar';
import { adminApi } from '../api';
import type { MdmpiAppCollector } from '../types';

/**
 * Links an account to the collector's MDMPI.App (Firebase) username, so the review page's Field calendar shows
 * their Collection activity. The list holds the collectors MDMPI.App has activity for (read by the ERFWeb server);
 * a collector with no activity yet, or a list that cannot load, is typed. One username links to one account.
 */
const props = withDefaults(
  defineProps<{
    modelValue: string;
    /** This account's ERFWeb username (edit), so its own link is not shown as taken. */
    accountUsername?: string | null;
    disabled?: boolean;
    errorMessages?: string[];
    /** What the form could (not) fill from MDMPI.App for the picked collector, shown as the field's hint. */
    note?: string | null;
  }>(),
  { accountUsername: null, disabled: false, errorMessages: undefined, note: null },
);

const emit = defineEmits<{
  'update:modelValue': [value: string];
  /** A collector from the list, so the form can offer their name. */
  picked: [collector: MdmpiAppCollector];
}>();

const collectors = ref<MdmpiAppCollector[]>([]);
const loading = ref(false);
const loadError = ref<string | null>(null);

onMounted(async () => {
  loading.value = true;
  try {
    collectors.value = await adminApi.mdmpiAppCollectors();
  } catch (err) {
    loadError.value = describeError(err, 'The MDMPI.App collector list could not be loaded; type the username instead.');
  } finally {
    loading.value = false;
  }
});

const takenElsewhere = (c: MdmpiAppCollector) =>
  !!c.linkedToUsername && c.linkedToUsername.toLowerCase() !== (props.accountUsername ?? '').toLowerCase();

const items = computed(() =>
  collectors.value.map((c) => ({
    value: c.username,
    title: c.name ? `${c.name} (${c.username})` : c.username,
    subtitle: [c.lastActivityOn ? `Last activity ${c.lastActivityOn}` : null, takenElsewhere(c) ? `Linked to ${c.linkedToUsername}` : null]
      .filter(Boolean)
      .join(' · '),
    props: { disabled: takenElsewhere(c) },
  })),
);

// A list that cannot load is not a form error: the field is optional and the username can still be typed.
const hint = computed(
  () => loadError.value ?? props.note ?? 'Collectors only: their MDMPI.App sign-in. Leave empty for everyone else.',
);

function onUpdate(value: unknown) {
  const username = typeof value === 'string' ? value.trim() : '';
  emit('update:modelValue', username);
  const collector = collectors.value.find((c) => c.username === username);
  if (collector) emit('picked', collector);
}
</script>

<template>
  <v-combobox
    :model-value="modelValue"
    :items="items"
    :return-object="false"
    :loading="loading"
    :disabled="disabled"
    :error-messages="errorMessages"
    label="MDMPI.App username"
    :hint="hint"
    persistent-hint
    maxlength="50"
    clearable
    autocomplete="off"
    @update:model-value="onUpdate"
  >
    <template #item="{ props: itemProps, item }">
      <v-list-item v-bind="itemProps" :subtitle="item.raw.subtitle || undefined" />
    </template>
  </v-combobox>
</template>
