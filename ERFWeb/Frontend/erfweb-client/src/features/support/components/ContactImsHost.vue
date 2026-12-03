<script setup lang="ts">
import { ref, watch } from 'vue';
import { APP_VERSION } from '@/shared/appVersion';
import { describeError, useSnackbar } from '@/shared/composables/useSnackbar';
import { supportApi } from '../api';
import type { ConcernReportOption, SubmitConcernInput } from '../types';
import { useContactIms } from '../useContactIms';
import { useSupportOptions } from '../useSupportOptions';
import ContactImsDialog from './ContactImsDialog.vue';

/**
 * The app's one Contact IMS form, placed in the layout so any page can open it (useContactIms). It loads the
 * sender's reports when it opens and sends the concern, with any screenshots, to IMS.
 */
const props = defineProps<{ loadReports: () => Promise<ConcernReportOption[]> }>();

const snack = useSnackbar();
const contact = useContactIms();
const { options, refresh } = useSupportOptions();

const sending = ref(false);
const error = ref<string | null>(null);
const reports = ref<ConcernReportOption[]>([]);

watch(contact.open, async (open) => {
  if (!open) return;
  error.value = null;
  void refresh();
  try {
    reports.value = await props.loadReports();
  } catch {
    reports.value = [];
  }
});

async function submit(input: SubmitConcernInput, screenshots: Blob[]) {
  sending.value = true;
  error.value = null;
  try {
    const concern = await supportApi.submit(input, screenshots);
    contact.setOpen(false);
    snack.success(`Sent to IMS as ${concern.referenceNo}.`);
    void refresh();
    contact.markSubmitted();
  } catch (err) {
    error.value = describeError(err, 'Unable to send the concern.');
  } finally {
    sending.value = false;
  }
}
</script>

<template>
  <ContactImsDialog
    :model-value="contact.open.value"
    :options="options"
    :reports="reports"
    :page="contact.page.value"
    :app-version="APP_VERSION"
    :screenshots="contact.screenshots.value"
    :saving="sending"
    :error="error"
    @update:model-value="contact.setOpen"
    @submit="submit"
  />
</template>
