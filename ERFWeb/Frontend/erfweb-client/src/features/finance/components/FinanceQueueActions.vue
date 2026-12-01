<script setup lang="ts">
import { ref } from 'vue';
import AppConfirmDialog from '@/shared/ui/AppConfirmDialog.vue';
import { formatMoney } from '@/shared/format';
import { describeError, useSnackbar } from '@/shared/composables/useSnackbar';
import { ApiError } from '@/shared/api/client';
import { financeStatusLabel } from '@/features/expenses/labels';
import { smsApi } from '@/features/notifications/api';
import SendSmsDialog from '@/features/notifications/components/SendSmsDialog.vue';
import { financeApi } from '../api';
import type { FinanceQueueItem, ReceiptStatus } from '../types';
import ReceiptsDialog from './ReceiptsDialog.vue';

// Follow up, Receipts and Clear for payment for one Finance queue item, shared by the queue and the
// report page. The API refuses out-of-order steps (409) and Finance's own reports (403); after every
// change, or a 409/404, the parent reloads through `changed`.
const props = withDefaults(defineProps<{ item: FinanceQueueItem; disabled?: boolean }>(), { disabled: false });
const emit = defineEmits<{ changed: []; busy: [busy: boolean] }>();

const snack = useSnackbar();
const busy = ref(false);

function setBusy(value: boolean) {
  busy.value = value;
  emit('busy', value);
}

const awaitsReceipts = () => props.item.status === 'Pending' || props.item.status === 'ReceiptsIncomplete';

async function onActionError(err: unknown, fallback: string) {
  snack.fromError(err, fallback);
  if (err instanceof ApiError && (err.status === 409 || err.status === 404)) {
    emit('changed');
  }
}

// ---- receipts ------------------------------------------------------------------
const recording = ref<FinanceQueueItem | null>(null);
const savingReceipts = ref(false);
const receiptsError = ref<string | null>(null);

function startReceipts() {
  receiptsError.value = null;
  recording.value = props.item;
}

async function saveReceipts(next: ReceiptStatus, remarks: string | null) {
  const item = recording.value;
  if (!item) return;
  savingReceipts.value = true;
  receiptsError.value = null;
  try {
    await financeApi.recordReceipts(item.reportId, next, remarks, item.rowVersion);
    recording.value = null;
    snack.success(`${item.referenceNo}: ${financeStatusLabel[next].toLowerCase()}.`);
    emit('changed');
  } catch (err) {
    if (err instanceof ApiError && err.status === 400) {
      receiptsError.value = describeError(err);
    } else {
      recording.value = null;
      await onActionError(err, 'Unable to record the receipts.');
    }
  } finally {
    savingReceipts.value = false;
  }
}

// ---- clear for payment -----------------------------------------------------------
const clearing = ref(false);
const clearRemarks = ref('');

function startClear() {
  clearRemarks.value = '';
  clearing.value = true;
}

async function confirmClear() {
  const item = props.item;
  setBusy(true);
  try {
    await financeApi.clear(item.reportId, clearRemarks.value.trim() || null, item.rowVersion);
    clearing.value = false;
    snack.success(`${item.referenceNo} cleared for payment.`);
    emit('changed');
  } catch (err) {
    clearing.value = false;
    await onActionError(err, 'Unable to clear the report for payment.');
  } finally {
    setBusy(false);
  }
}

// ---- follow-up ----------------------------------------------------------------------
// Follow up = an SMS to the claimant and the report's Level 1 and Level 2 signatories (whoever has a
// mobile number on file; the server picks them), then the follow-up is counted on the report. The SMS
// endpoint never sends the same message twice for one idempotency key, so a retry from the dialog is safe.
const followingUp = ref(false);
const sendingSms = ref(false);
const smsError = ref<string | null>(null);

function startFollowUp() {
  smsError.value = null;
  followingUp.value = true;
}

const followUpMessage = (item: FinanceQueueItem) =>
  `Hi ${item.employeeName}, Finance has not yet received the original receipts for ${item.referenceNo ?? 'your expense report'}. Please submit them to Finance. Thank you.`;

async function sendFollowUp(message: string, idempotencyKey: string) {
  const item = props.item;
  sendingSms.value = true;
  smsError.value = null;
  try {
    const sent = await smsApi.send({ contactId: item.employeeUserId, message, idempotencyKey, reportId: item.reportId });
    followingUp.value = false;
    if (sent.replayed) {
      snack.info(`That SMS was already sent to ${item.employeeName}.`);
      return;
    }
    setBusy(true);
    try {
      const updated = await financeApi.followUp(item.reportId, null);
      snack.success(`SMS sent to ${sent.recipientCount} number${sent.recipientCount === 1 ? '' : 's'} (${updated.followUpCount} follow-up${updated.followUpCount === 1 ? '' : 's'} so far).`);
    } catch (err) {
      snack.info(`SMS sent to ${item.employeeName}, but the follow-up could not be recorded on the report.`);
      await onActionError(err, 'Unable to record the follow-up.');
    } finally {
      setBusy(false);
    }
    emit('changed');
  } catch (err) {
    // Keep the dialog open with the server's message (not configured, no mobile number, gateway down...).
    smsError.value = describeError(err, 'Unable to send the SMS.');
  } finally {
    sendingSms.value = false;
  }
}
</script>

<template>
  <div class="fin-actions">
    <v-btn v-if="awaitsReceipts()" class="press" size="small" variant="text" prepend-icon="mdi-bell-ring-outline" :disabled="disabled || busy" @click="startFollowUp">Follow up</v-btn>
    <v-btn v-if="awaitsReceipts()" class="press" size="small" variant="outlined" color="primary" :disabled="disabled || busy" @click="startReceipts">Receipts</v-btn>
    <v-btn v-if="item.status === 'ReceiptsReceived' && !item.openVerifications" class="press" size="small" variant="flat" color="success" prepend-icon="mdi-cash-check" :disabled="disabled" :loading="busy" @click="startClear">Clear for payment</v-btn>
    <span v-else-if="item.status === 'ReceiptsReceived'" class="text-caption text-medium-emphasis">Clear after the verification is resolved</span>

    <ReceiptsDialog :item="recording" :saving="savingReceipts" :error="receiptsError" @close="recording = null" @save="saveReceipts" />

    <SendSmsDialog
      :open="followingUp"
      :recipient-name="item.employeeName"
      :context="item.referenceNo"
      recipient-note="Also sent to the report's Level 1 and Level 2 signatories. Only people with a mobile number on file receive it."
      :initial-message="followingUp ? followUpMessage(item) : ''"
      :sending="sendingSms"
      :error="smsError"
      @close="followingUp = false"
      @send="sendFollowUp"
    />

    <AppConfirmDialog
      :model-value="clearing"
      title="Clear this report for payment?"
      :message="`${item.referenceNo} · ${item.employeeName} · ${formatMoney(item.totalAmount)}\n\nClearing is final.`"
      confirm-text="Clear for payment"
      confirm-color="success"
      :loading="busy"
      @update:model-value="(v: boolean) => !v && (clearing = false)"
      @confirm="confirmClear"
    >
      <v-textarea v-model="clearRemarks" label="Remarks (optional)" rows="2" auto-grow counter="1000" maxlength="1000" />
    </AppConfirmDialog>
  </div>
</template>

<style scoped>
.fin-actions {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
  justify-content: flex-end;
  align-items: center;
}
</style>
