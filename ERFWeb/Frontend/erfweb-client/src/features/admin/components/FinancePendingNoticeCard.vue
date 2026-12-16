<script setup lang="ts">
import { computed, ref } from 'vue';
import type { FinancePendingNoticePreview } from '../types';

/**
 * One SMS and one email to every Finance user listing the fully approved reports still waiting for their
 * receipts. For reports approved before Finance got its own approval notice; each send goes out again.
 */
const props = withDefaults(
  defineProps<{
    preview: FinancePendingNoticePreview | null;
    loading?: boolean;
    sending?: boolean;
    error?: string | null;
  }>(),
  { loading: false, sending: false, error: null },
);

const emit = defineEmits<{ refresh: []; send: [] }>();

const confirming = ref(false);

const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

const blocked = computed(() => {
  const p = props.preview;
  if (!p) return 'Loading…';
  if (p.reports === 0) return 'No fully approved report is waiting for receipts.';
  if (p.financeUsers === 0) return 'Nobody holds the Finance role.';
  if (!p.smsConfigured && !p.emailConfigured) return 'Neither SMS nor email is set up on the server.';
  return null;
});

function confirm() {
  confirming.value = false;
  emit('send');
}
</script>

<template>
  <v-card class="mb-4">
    <div class="card-h">
      <span class="card-t">Notify Finance of approved reports</span>
      <v-btn class="press" size="small" variant="text" prepend-icon="mdi-refresh" :loading="loading" @click="emit('refresh')">
        Refresh
      </v-btn>
    </div>

    <v-alert v-if="error" type="error" variant="tonal" density="compact" class="ma-4">{{ error }}</v-alert>

    <div v-else class="pa-4 text-body-2">
      <p class="text-medium-emphasis mb-3">
        Finance now gets an SMS and email when a report is fully approved. Reports approved before that can be sent
        to Finance in one summary: one SMS and one email listing every fully approved report whose receipts are not
        received yet.
      </p>
      <dl v-if="preview" class="facts mb-4">
        <dt>Waiting for receipts</dt>
        <dd>{{ plural(preview.reports, 'report', 'reports') }}</dd>
        <dt>Finance</dt>
        <dd>
          {{ plural(preview.financeUsers, 'person', 'people') }} ·
          {{ preview.withMobile }} with a mobile no. · {{ preview.withEmail }} with an email
        </dd>
        <dt>Channels</dt>
        <dd>
          SMS {{ preview.smsConfigured ? 'set up' : 'not set up' }} · Email {{ preview.emailConfigured ? 'set up' : 'not set up' }}
        </dd>
      </dl>
      <v-btn
        class="press"
        color="primary"
        prepend-icon="mdi-send-outline"
        :disabled="!!blocked"
        :loading="sending"
        @click="confirming = true"
      >
        Notify Finance
      </v-btn>
      <span v-if="blocked && preview" class="text-medium-emphasis ml-3">{{ blocked }}</span>
    </div>

    <v-dialog v-model="confirming" max-width="440">
      <v-card v-if="preview">
        <v-card-title class="text-wrap">Notify Finance?</v-card-title>
        <v-card-text>
          {{ plural(preview.financeUsers, 'Finance user gets', 'Finance users get') }} one SMS and one email listing
          {{ plural(preview.reports, 'fully approved report', 'fully approved reports') }} waiting for receipts.
          Pressing this again sends it again.
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn class="press" variant="text" @click="confirming = false">Cancel</v-btn>
          <v-btn class="press" color="primary" variant="flat" @click="confirm">Send</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </v-card>
</template>

<style scoped>
.facts {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 6px 16px;
  margin: 0;
}
.facts dt {
  color: rgb(var(--v-theme-on-surface), var(--v-medium-emphasis-opacity));
}
.facts dd {
  margin: 0;
}
</style>
