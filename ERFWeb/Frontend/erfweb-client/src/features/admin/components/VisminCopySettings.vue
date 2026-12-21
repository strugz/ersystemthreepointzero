<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { adminApi } from '../api';
import type { UserListItem, VisminCopy } from '../types';

/** The VISMIN copy card on the Rules page: on/off and who gets the copy. Part of the Rules form; the parent saves. */
const props = defineProps<{
  modelValue: VisminCopy;
  fieldErrors: (field: string) => string[] | undefined;
  /** The parent's own check, shown under the recipients. */
  localError: string | null;
}>();

const emit = defineEmits<{ 'update:modelValue': [value: VisminCopy] }>();

// Same limit as the server (Domain VisminCopyRules).
const MAX_RECIPIENTS = 10;

const users = ref<UserListItem[]>([]);
const usersLoading = ref(false);
const usersError = ref<string | null>(null);

// Every active account, a page at a time (the list endpoint caps a page at 100).
onMounted(async () => {
  usersLoading.value = true;
  try {
    const all: UserListItem[] = [];
    for (let page = 1; page <= 20; page++) {
      const result = await adminApi.listUsers({ page, pageSize: 100, isActive: true, sort: 'fullname', direction: 'Asc' });
      all.push(...result.items);
      if (page >= result.totalPages) break;
    }
    users.value = all;
  } catch {
    usersError.value = 'Unable to load the accounts.';
  } finally {
    usersLoading.value = false;
  }
});

const items = computed(() =>
  users.value.map((u) => ({ value: u.id, title: u.fullName, subtitle: [u.position, u.departmentName].filter(Boolean).join(' · ') || u.username })),
);

/** Recipients who will miss part of the copy: no number, no email, or an account that is no longer active. */
const warnings = computed(() => {
  if (usersLoading.value) return [];
  const byId = new Map(users.value.map((u) => [u.id, u]));
  return props.modelValue.recipientUserIds.flatMap((id) => {
    const u = byId.get(id);
    if (!u) return [`Account ${id} is inactive or removed: gets nothing`];
    const out: string[] = [];
    if (!u.mobileNo) out.push(`${u.fullName}: no mobile number, SMS skipped`);
    if (!u.email) out.push(`${u.fullName}: no email, no R47 copy`);
    return out;
  });
});

function patch(p: Partial<VisminCopy>) {
  emit('update:modelValue', { ...props.modelValue, ...p });
}
</script>

<template>
  <div>
    <p class="text-body-2 text-medium-emphasis mb-3">
      When a report marked <strong>VISMIN report</strong> in Report details is fully approved, the accounts below get a copy by SMS and
      email with the R47 attached. A copy only: the approval route does not change, and the email has no link to the report.
    </p>

    <v-switch
      :model-value="modelValue.enabled"
      color="primary"
      label="Send the VISMIN copy"
      hide-details
      class="mb-2"
      @update:model-value="(v) => patch({ enabled: !!v })"
    />

    <v-alert v-if="usersError" type="error" variant="tonal" density="compact" class="mb-2">{{ usersError }}</v-alert>
    <v-autocomplete
      :model-value="modelValue.recipientUserIds"
      :items="items"
      item-props
      label="Recipients"
      :loading="usersLoading"
      multiple
      chips
      closable-chips
      :hint="`Up to ${MAX_RECIPIENTS} accounts`"
      persistent-hint
      :error-messages="fieldErrors('visminCopy.recipientUserIds') ?? (localError ? [localError] : undefined)"
      @update:model-value="(v) => patch({ recipientUserIds: (v as number[]).map(Number) })"
    />
    <div v-if="warnings.length" class="d-flex flex-wrap ga-1 mt-2">
      <span v-for="w in warnings" :key="w" class="pill pill--sm pill--warning">{{ w }}</span>
    </div>
  </div>
</template>
