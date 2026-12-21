<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { adminEntriesApi, type AdminEntryKind } from '@/shared/api/adminEntries';
import { useSnackbar } from '@/shared/composables/useSnackbar';
import AppConfirmDialog from '@/shared/ui/AppConfirmDialog.vue';

// The System Administrator's delete for Scope, Rates and Master data entries, in any app mode. The parent decides
// who sees it (the API allows the System Administrator only); the API refuses (409) what a report still uses.
const props = withDefaults(
  defineProps<{
    kind: AdminEntryKind;
    id: string | number;
    /** What is deleted, for the confirmation ("the department Sales"). */
    label: string;
    /** Text button instead of an icon, for page headers. */
    text?: boolean;
  }>(),
  { text: false },
);

const emit = defineEmits<{ deleted: [] }>();

// What goes with each kind (AdminEntryService); kinds not listed go on their own.
const goesWith: Partial<Record<AdminEntryKind, string>> = {
  'scope-assignments': 'its named people',
  'rate-profiles': 'its rate lines and assignments',
  departments: 'its scope and rate assignments and R47 signatories; users and cost centers in it lose the department',
  'cost-centers': 'its budgets; users in it lose the cost center',
  'job-grades': 'its Grade rate assignments; users with it lose the grade',
};
const message = computed(() => {
  const extra = goesWith[props.kind];
  return `This permanently deletes ${props.label}${extra ? `, with ${extra}` : ''}. It cannot be undone.\n\nIf a report uses it, it is not deleted: deactivate it instead.`;
});

const snackbar = useSnackbar();
const confirmOpen = ref(false);
const typed = ref('');
const deleting = ref(false);

watch(confirmOpen, (open) => {
  if (open) typed.value = '';
});

async function remove() {
  deleting.value = true;
  try {
    await adminEntriesApi.delete(props.kind, props.id);
    confirmOpen.value = false;
    snackbar.success(`Deleted ${props.label}.`);
    emit('deleted');
  } catch (err) {
    snackbar.fromError(err, `Could not delete ${props.label}.`);
  } finally {
    deleting.value = false;
  }
}
</script>

<template>
  <v-btn
    v-if="props.text"
    class="press"
    color="error"
    variant="outlined"
    prepend-icon="mdi-delete-forever-outline"
    @click.stop="confirmOpen = true"
  >
    Delete
  </v-btn>
  <v-btn
    v-else
    class="press"
    color="error"
    variant="text"
    size="small"
    icon="mdi-delete-forever-outline"
    :aria-label="`Delete ${props.label}`"
    v-tooltip="'Delete'"
    @click.stop="confirmOpen = true"
  />
  <AppConfirmDialog
    v-model="confirmOpen"
    :title="`Delete ${props.label}?`"
    :message="message"
    confirm-text="Delete"
    confirm-color="error"
    :confirm-disabled="typed.trim() !== 'DELETE'"
    :loading="deleting"
    @confirm="remove"
  >
    <v-text-field
      v-model="typed"
      label="Type DELETE to confirm"
      density="compact"
      hide-details
      autocomplete="off"
      @click.stop
      @keydown.enter="typed.trim() === 'DELETE' && !deleting && remove()"
    />
  </AppConfirmDialog>
</template>
