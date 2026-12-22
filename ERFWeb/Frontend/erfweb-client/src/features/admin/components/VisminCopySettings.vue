<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { adminApi } from '../api';
import type { UserListItem, VisminCopy } from '../types';

/** The VISMIN copy card on the Rules page: on/off and which employees may send one. Part of the Rules form; the parent saves. */
const props = defineProps<{
  modelValue: VisminCopy;
  fieldErrors: (field: string) => string[] | undefined;
  /** The parent's own check, shown under the employees. */
  localError: string | null;
}>();

const emit = defineEmits<{ 'update:modelValue': [value: VisminCopy] }>();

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

/** Narrows the list only; not part of the setting. */
const department = ref<string | null>(null);
const departments = computed(() =>
  [...new Set(users.value.map((u) => u.departmentName).filter((name): name is string => !!name))].sort((a, b) => a.localeCompare(b)),
);

// The filtered employees first; those already picked from other departments stay listed so their chips keep their names.
const listed = computed(() => {
  if (!department.value) return users.value;
  const inDepartment = (u: UserListItem) => u.departmentName === department.value;
  const picked = new Set(props.modelValue.senderUserIds);
  return [...users.value.filter(inDepartment), ...users.value.filter((u) => !inDepartment(u) && picked.has(u.id))];
});

const items = computed(() =>
  listed.value.map((u) => ({ value: u.id, title: u.fullName, subtitle: [u.position, u.departmentName].filter(Boolean).join(' · ') || u.username })),
);

/** Listed accounts that are no longer active, so they can be taken off. */
const inactiveCount = computed(() => {
  if (usersLoading.value || usersError.value) return 0;
  const active = new Set(users.value.map((u) => u.id));
  return props.modelValue.senderUserIds.filter((id) => !active.has(id)).length;
});

function patch(p: Partial<VisminCopy>) {
  emit('update:modelValue', { ...props.modelValue, ...p });
}
</script>

<template>
  <div>
    <p class="text-body-2 text-medium-emphasis mb-3">
      The employees below see a <strong>VISMIN report</strong> switch in Report details and pick who gets a copy of their report. When it
      is fully approved, those people get an SMS and an email with the R47 attached. A copy only: the approval route does not change, and the
      email has no link to the report. While this is off, no one sees the switch and no copy is sent.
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
      v-model="department"
      :items="departments"
      label="Department"
      placeholder="All departments"
      persistent-placeholder
      :loading="usersLoading"
      clearable
      hint="Shows only this department's employees in the list below. Employees already added stay."
      persistent-hint
      class="mb-3"
    />
    <v-autocomplete
      :model-value="modelValue.senderUserIds"
      :items="items"
      item-props
      label="Employees who can send a copy"
      :loading="usersLoading"
      multiple
      chips
      closable-chips
      hint="They choose the recipients on each report."
      persistent-hint
      :error-messages="fieldErrors('visminCopy.senderUserIds') ?? (localError ? [localError] : undefined)"
      @update:model-value="(v) => patch({ senderUserIds: (v as number[]).map(Number) })"
    />
    <div v-if="inactiveCount > 0" class="mt-2">
      <span class="pill pill--sm pill--warning">{{ inactiveCount }} listed account{{ inactiveCount === 1 ? ' is' : 's are' }} inactive or removed</span>
    </div>
  </div>
</template>
