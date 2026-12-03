<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { CONCERN_CATEGORIES } from '@/shared/concernCategories';
import type { ConcernCategory } from '@/shared/concernCategories';
import { CONCERN_MESSAGE_MAX, CONCERN_SUBJECT_MAX } from '../labels';
import type { ConcernReportOption, SubmitConcernInput, SupportOptions } from '../types';

/**
 * The Contact IMS form. The parent sends it (and passes the server's refusal back as `error`); the page and the
 * app version go along so IMS knows where the user was. The report list is the sender's own, loaded by the parent.
 */
const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    options: SupportOptions | null;
    reports: ConcernReportOption[];
    page: string | null;
    appVersion: string;
    saving?: boolean;
    error?: string | null;
  }>(),
  { saving: false, error: null },
);

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  submit: [input: SubmitConcernInput];
}>();

const { compact } = useLayoutMode();

interface Form {
  category: ConcernCategory | null;
  subject: string;
  message: string;
  reportId: string | null;
}

const form = reactive<Form>({ category: null, subject: '', message: '', reportId: null });
const touched = ref(false);

watch(
  () => props.modelValue,
  (open) => {
    if (open) {
      Object.assign(form, { category: null, subject: '', message: '', reportId: null });
      touched.value = false;
    }
  },
);

const left = computed(() => (props.options ? Math.max(0, props.options.dailyLimit - props.options.sentLast24Hours) : null));
const subjectError = computed(() => {
  const v = form.subject.trim();
  if (!v) return 'Enter a short subject.';
  return v.length > CONCERN_SUBJECT_MAX ? `Use at most ${CONCERN_SUBJECT_MAX} characters.` : null;
});
const messageError = computed(() => {
  const v = form.message.trim();
  if (!v) return 'Describe the concern.';
  return v.length > CONCERN_MESSAGE_MAX ? `Use at most ${CONCERN_MESSAGE_MAX} characters.` : null;
});
const canSend = computed(() => !props.saving && !!form.category && !subjectError.value && !messageError.value && left.value !== 0);

function send() {
  touched.value = true;
  if (!canSend.value || !form.category) return;
  emit('submit', {
    category: form.category,
    subject: form.subject.trim(),
    message: form.message.trim(),
    reportId: form.reportId,
    page: props.page,
    appVersion: props.appVersion,
  });
}

function close() {
  emit('update:modelValue', false);
}
</script>

<template>
  <v-dialog :model-value="modelValue" max-width="600" :fullscreen="compact" scrollable :persistent="saving" @update:model-value="close">
    <v-card>
      <v-card-title class="text-subtitle-1 font-weight-bold">Contact IMS</v-card-title>

      <v-card-text>
        <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>
        <v-alert v-else-if="left === 0" type="warning" variant="tonal" density="compact" class="mb-4">
          You have sent the most concerns allowed in 24 hours.
          <template v-if="options?.officePhone"> Please call IMS at {{ options.officePhone }}.</template>
        </v-alert>

        <p class="text-body-2 text-medium-emphasis mb-4">
          IMS gets your concern by SMS and email and answers here; you get their reply by SMS and email too.
          <template v-if="options?.officePhone">
            For something urgent, call <a :href="`tel:${options.officePhone.replace(/[^\d+]/g, '')}`">{{ options.officePhone }}</a>
            <span v-if="options.officeHours"> ({{ options.officeHours }})</span>.
          </template>
        </p>

        <v-form :disabled="saving" @submit.prevent="send">
          <v-select
            v-model="form.category"
            :items="CONCERN_CATEGORIES"
            label="What is it about? *"
            :error-messages="touched && !form.category ? ['Choose what the concern is about.'] : undefined"
            class="mb-2"
          />
          <v-text-field
            v-model="form.subject"
            label="Subject *"
            placeholder="e.g. The File button does nothing"
            :counter="CONCERN_SUBJECT_MAX"
            :maxlength="CONCERN_SUBJECT_MAX"
            :error-messages="touched && subjectError ? [subjectError] : undefined"
            class="mb-2"
          />
          <v-textarea
            v-model="form.message"
            label="Message *"
            placeholder="What happened, what you expected, and any error message you saw."
            rows="5"
            auto-grow
            :counter="CONCERN_MESSAGE_MAX"
            :maxlength="CONCERN_MESSAGE_MAX"
            :error-messages="touched && messageError ? [messageError] : undefined"
            class="mb-2"
          />
          <v-autocomplete
            v-model="form.reportId"
            :items="reports"
            item-props
            label="Report (optional)"
            hint="Pick the report the concern is about, if any."
            persistent-hint
            clearable
            no-data-text="No reports"
          />
        </v-form>

        <p class="text-caption text-medium-emphasis mt-4 mb-0">
          Sent with the page you are on<span v-if="page"> ({{ page }})</span> and the ERS version {{ appVersion }}.
          <template v-if="left !== null && left > 0"> You can send {{ left }} more today.</template>
        </p>
      </v-card-text>

      <v-card-actions>
        <v-spacer />
        <v-btn class="press" variant="text" :disabled="saving" @click="close">Cancel</v-btn>
        <v-btn class="press" color="primary" variant="flat" prepend-icon="mdi-send" :loading="saving" :disabled="left === 0" @click="send">Send to IMS</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>
