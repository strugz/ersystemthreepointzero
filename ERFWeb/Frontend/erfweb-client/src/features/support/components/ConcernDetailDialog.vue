<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { formatDateTime } from '@/shared/format';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { concernCategoryLabel } from '@/shared/concernCategories';
import { CONCERN_MESSAGE_MAX, concernStatusLabel, concernStatusTone, deliveryEventLabel, deliveryLabel, deliveryStatusTone } from '../labels';
import type { Concern } from '../types';

/**
 * One concern as a conversation: the message, then every reply. The sender and IMS (a recipient or the System
 * Administrator) write in the same box; only IMS closes, optionally with the box's text as the closing note.
 * The parent sends and passes back the updated concern.
 */
const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    concern: Concern | null;
    loading?: boolean;
    saving?: boolean;
    error?: string | null;
  }>(),
  { loading: false, saving: false, error: null },
);

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  reply: [message: string];
  close: [note: string | null];
  'record-fwms': [];
  'open-report': [reportId: string];
}>();

const { compact } = useLayoutMode();
const text = ref('');

watch(
  () => [props.modelValue, props.concern?.id],
  () => {
    text.value = '';
  },
);
// Clear the box once a reply or the closing went through (the concern comes back with one more reply or closed).
watch(
  () => [props.concern?.replies.length, props.concern?.status],
  () => {
    text.value = '';
  },
);

const isOpen = computed(() => props.concern?.status === 'Open');
const canWrite = computed(() => !!props.concern && isOpen.value && (props.concern.isMine || props.concern.canAnswer));
const tooLong = computed(() => text.value.trim().length > CONCERN_MESSAGE_MAX);
const canReply = computed(() => canWrite.value && !props.saving && text.value.trim().length > 0 && !tooLong.value);

function reply() {
  if (canReply.value) emit('reply', text.value.trim());
}

function closeConcern() {
  if (!props.concern?.canAnswer || !isOpen.value || props.saving || tooLong.value) return;
  emit('close', text.value.trim() || null);
}

function dismiss() {
  emit('update:modelValue', false);
}
</script>

<template>
  <v-dialog :model-value="modelValue" max-width="720" :fullscreen="compact" scrollable :persistent="saving" @update:model-value="dismiss">
    <v-card>
      <v-card-title class="d-flex align-center ga-2 flex-wrap">
        <span class="text-subtitle-1 font-weight-bold">{{ concern ? concern.subject : 'Concern' }}</span>
        <v-spacer />
        <v-btn icon="mdi-close" variant="text" size="small" aria-label="Close" :disabled="saving" @click="dismiss" />
      </v-card-title>
      <v-progress-linear v-if="loading" indeterminate color="primary" height="2" />

      <v-card-text v-if="concern">
        <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>

        <div class="head mb-4">
          <span class="mono">{{ concern.referenceNo }}</span>
          <span class="pill" :class="concernStatusTone[concern.status]">{{ concernStatusLabel[concern.status] }}</span>
          <span class="pill pill--neutral">{{ concernCategoryLabel(concern.category) }}</span>
        </div>

        <dl class="facts mb-4">
          <dt>From</dt>
          <dd>{{ concern.senderName }}<span v-if="concern.senderPosition" class="text-medium-emphasis"> · {{ concern.senderPosition }}</span></dd>
          <dt>Sent</dt>
          <dd>{{ formatDateTime(concern.createdAt) }}</dd>
          <template v-if="concern.reportReferenceNo || concern.reportId">
            <dt>Report</dt>
            <dd>
              <a v-if="concern.isMine && concern.reportId" href="#" @click.prevent="emit('open-report', concern.reportId)">{{ concern.reportReferenceNo ?? 'Draft report' }}</a>
              <span v-else>{{ concern.reportReferenceNo ?? 'Draft report' }}</span>
            </dd>
          </template>
          <template v-if="concern.showImsDetails && concern.page">
            <dt>Page</dt>
            <dd class="mono">{{ concern.page }}</dd>
          </template>
          <template v-if="concern.showImsDetails && concern.appVersion">
            <dt>ERS version</dt>
            <dd class="mono">{{ concern.appVersion }}</dd>
          </template>
          <template v-if="concern.closedAt">
            <dt>Closed</dt>
            <dd>{{ formatDateTime(concern.closedAt) }}<span v-if="concern.closedByName"> by {{ concern.closedByName }}</span></dd>
          </template>
          <template v-if="concern.fwmsTtpNo">
            <dt>FWMS</dt>
            <dd>Recorded as TTP #<span class="mono">{{ concern.fwmsTtpNo }}</span></dd>
          </template>
        </dl>

        <ol class="thread">
          <li class="msg msg--sender">
            <div class="msg__who">{{ concern.isMine ? 'You' : concern.senderName }} <span class="msg__at">{{ formatDateTime(concern.createdAt) }}</span></div>
            <div class="msg__text">{{ concern.message }}</div>
          </li>
          <li v-for="r in concern.replies" :key="r.id" class="msg" :class="r.fromSender ? 'msg--sender' : 'msg--ims'">
            <div class="msg__who">
              {{ r.fromSender && concern.isMine ? 'You' : r.authorName }}<span v-if="!r.fromSender" class="text-medium-emphasis"> · IMS</span>
              <span class="msg__at">{{ formatDateTime(r.createdAt) }}</span>
            </div>
            <div class="msg__text">{{ r.message }}</div>
          </li>
        </ol>

        <template v-if="canWrite">
          <v-textarea
            v-model="text"
            class="mt-4"
            :label="concern.canAnswer && !concern.isMine ? 'Reply to the sender' : 'Add to your concern'"
            rows="3"
            auto-grow
            :counter="CONCERN_MESSAGE_MAX"
            :error-messages="tooLong ? [`Use at most ${CONCERN_MESSAGE_MAX} characters.`] : undefined"
            :disabled="saving"
          />
          <p class="text-caption text-medium-emphasis mb-0">
            {{ concern.canAnswer && !concern.isMine ? 'The sender gets it by SMS and email.' : 'IMS gets it by SMS and email.' }}
            <template v-if="concern.canAnswer"> Close sends the text above, if any, as the closing note.</template>
          </p>
        </template>
        <p v-else-if="isOpen && concern.showImsDetails" class="text-body-2 text-medium-emphasis mt-4 mb-0">You can view this concern only; the IMS recipients set on the Rules page answer it.</p>
        <p v-else-if="!isOpen" class="text-body-2 text-medium-emphasis mt-4 mb-0">This concern is closed. If you still need help, send a new one from the Help page.</p>

        <template v-if="concern.showImsDetails && concern.deliveries.length">
          <div class="lbl mt-5 mb-1">Messages sent</div>
          <ul class="deliveries">
            <li v-for="(d, i) in concern.deliveries" :key="i">
              <span>{{ deliveryEventLabel(d.eventKey) }} · {{ deliveryLabel(d) }}</span>
              <span class="pill pill--sm" :class="deliveryStatusTone[d.status]">{{ d.status }}</span>
              <span class="text-medium-emphasis">{{ d.recipientCount }} recipient{{ d.recipientCount === 1 ? '' : 's' }}</span>
            </li>
          </ul>
        </template>
      </v-card-text>

      <v-card-actions v-if="concern?.canRecordInFwms">
        <span class="text-caption text-medium-emphasis">Not recorded in FWMS yet.</span>
        <v-spacer />
        <v-btn class="press" color="primary" variant="tonal" prepend-icon="mdi-file-send-outline" :loading="saving" @click="emit('record-fwms')">Record in FWMS</v-btn>
      </v-card-actions>
      <v-card-actions v-if="concern && isOpen">
        <v-btn v-if="concern.canAnswer" class="press" variant="text" color="error" :disabled="saving || tooLong" @click="closeConcern">Close concern</v-btn>
        <v-spacer />
        <v-btn v-if="canWrite" class="press" color="primary" variant="flat" prepend-icon="mdi-send" :loading="saving" :disabled="!canReply" @click="reply">Send reply</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.head {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  font-size: 13px;
}
.facts {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 4px 16px;
  margin: 0;
  font-size: 13px;
}
.facts dt {
  color: var(--ink-3);
}
.facts dd {
  margin: 0;
  min-width: 0;
  overflow-wrap: anywhere;
}
.thread {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 10px;
}
.msg {
  padding: 10px 12px;
  border-radius: 8px;
  border: 1px solid var(--line);
  max-width: 92%;
}
.msg--sender {
  align-self: flex-start;
  background: var(--paper);
}
.msg--ims {
  align-self: flex-end;
  background: color-mix(in srgb, var(--navy) 8%, transparent);
}
.msg__who {
  font-size: 12px;
  font-weight: 500;
  margin-bottom: 4px;
}
.msg__at {
  font-weight: 400;
  color: var(--ink-3);
  margin-left: 6px;
}
.msg__text {
  font-size: 14px;
  white-space: pre-line;
  overflow-wrap: anywhere;
}
.lbl {
  font-size: 12px;
  color: var(--ink-3);
}
.deliveries {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 4px;
  font-size: 13px;
}
.deliveries li {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
</style>
