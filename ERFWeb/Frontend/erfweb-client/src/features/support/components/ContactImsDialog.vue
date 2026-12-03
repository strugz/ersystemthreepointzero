<script setup lang="ts">
import { computed, onBeforeUnmount, reactive, ref, watch } from 'vue';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { CONCERN_CATEGORIES } from '@/shared/concernCategories';
import type { ConcernCategory } from '@/shared/concernCategories';
import { CONCERN_MESSAGE_MAX, CONCERN_SUBJECT_MAX } from '../labels';
import { SCREENSHOT_MAX_BYTES, SCREENSHOT_MAX_COUNT, SCREENSHOT_TYPES, shrinkImage } from '../screenshots';
import type { ConcernReportOption, SubmitConcernInput, SupportOptions } from '../types';

/**
 * The Contact IMS form. The parent sends it (and passes the server's refusal back as `error`); the page and the
 * app version go along so IMS knows where the user was. The report list is the sender's own, loaded by the parent.
 * Screenshots (a page capture passed in, or images the user uploads or pastes) go only with the IMS email.
 */
const props = withDefaults(
  defineProps<{
    modelValue: boolean;
    options: SupportOptions | null;
    reports: ConcernReportOption[];
    page: string | null;
    appVersion: string;
    /** Taken before the form opened (Report a problem). */
    screenshots?: Blob[];
    saving?: boolean;
    error?: string | null;
  }>(),
  { screenshots: () => [], saving: false, error: null },
);

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  submit: [input: SubmitConcernInput, screenshots: Blob[]];
}>();

interface Shot {
  blob: Blob;
  url: string;
}

const shots = ref<Shot[]>([]);
const shotError = ref<string | null>(null);
const adding = ref(false);
const fileInput = ref<HTMLInputElement | null>(null);

function clearShots() {
  shots.value.forEach((s) => URL.revokeObjectURL(s.url));
  shots.value = [];
}

function addBlob(blob: Blob) {
  shots.value = [...shots.value, { blob, url: URL.createObjectURL(blob) }];
}

function removeShot(index: number) {
  URL.revokeObjectURL(shots.value[index].url);
  shots.value = shots.value.filter((_, i) => i !== index);
}

/** Shrinks and adds images up to the limit; anything unreadable or still too large is skipped with a message. */
async function addImages(files: Blob[]) {
  shotError.value = null;
  const room = SCREENSHOT_MAX_COUNT - shots.value.length;
  if (files.length > room) shotError.value = `At most ${SCREENSHOT_MAX_COUNT} screenshots.`;
  adding.value = true;
  try {
    for (const file of files.slice(0, Math.max(0, room))) {
      try {
        const blob = await shrinkImage(file);
        if (blob.size > SCREENSHOT_MAX_BYTES) shotError.value = 'A screenshot is too large even after shrinking.';
        else addBlob(blob);
      } catch {
        shotError.value = 'That file is not an image ERS can read. Use PNG, JPEG or WebP.';
      }
    }
  } finally {
    adding.value = false;
  }
}

function onPick(event: Event) {
  const input = event.target as HTMLInputElement;
  void addImages(Array.from(input.files ?? []));
  input.value = '';
}

function onPaste(event: ClipboardEvent) {
  const images = Array.from(event.clipboardData?.items ?? [])
    .filter((item) => item.kind === 'file' && item.type.startsWith('image/'))
    .map((item) => item.getAsFile())
    .filter((f): f is File => f !== null);
  if (images.length === 0) return;
  event.preventDefault();
  void addImages(images);
}

onBeforeUnmount(clearShots);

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
    clearShots();
    shotError.value = null;
    if (open) {
      Object.assign(form, { category: null, subject: '', message: '', reportId: null });
      touched.value = false;
      props.screenshots.slice(0, SCREENSHOT_MAX_COUNT).forEach(addBlob);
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
const canSend = computed(
  () => !props.saving && !adding.value && !!form.category && !subjectError.value && !messageError.value && left.value !== 0,
);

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
  }, shots.value.map((s) => s.blob));
}

function close() {
  emit('update:modelValue', false);
}
</script>

<template>
  <v-dialog :model-value="modelValue" max-width="600" :fullscreen="compact" scrollable :persistent="saving" @update:model-value="close">
    <v-card @paste="onPaste">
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
            item-value="id"
            item-title="title"
            label="Report (optional)"
            hint="Pick the report the concern is about, if any."
            persistent-hint
            clearable
            no-data-text="No reports"
          />
        </v-form>

        <div class="shots mt-4">
          <div class="d-flex align-center flex-wrap ga-2 mb-2">
            <span class="lbl">Screenshots (optional, up to {{ SCREENSHOT_MAX_COUNT }})</span>
            <v-spacer />
            <v-btn
              class="press"
              size="small"
              variant="tonal"
              prepend-icon="mdi-image-plus"
              :loading="adding"
              :disabled="saving || shots.length >= SCREENSHOT_MAX_COUNT"
              @click="fileInput?.click()"
            >
              Add image
            </v-btn>
            <input ref="fileInput" type="file" :accept="SCREENSHOT_TYPES" multiple hidden @change="onPick" />
          </div>
          <div v-if="shots.length" class="shots__list">
            <div v-for="(s, i) in shots" :key="s.url" class="shot">
              <img :src="s.url" :alt="`Screenshot ${i + 1}`" class="shot__img" />
              <v-btn
                class="shot__remove"
                icon="mdi-close"
                size="x-small"
                variant="flat"
                :aria-label="`Remove screenshot ${i + 1}`"
                :disabled="saving"
                @click="removeShot(i)"
              />
            </div>
          </div>
          <p class="text-caption text-medium-emphasis mb-0">
            <template v-if="!compact">Paste a screenshot here with Ctrl+V, or add an image. </template>
            <template v-if="!screenshots.length">To capture an ERS page, use Report a problem at the top of that page. </template>
            Screenshots go only with the email to IMS and are not kept in ERS. Check they show nothing private.
          </p>
          <div v-if="shotError" class="text-caption text-error mt-1">{{ shotError }}</div>
        </div>

        <p class="text-caption text-medium-emphasis mt-4 mb-0">
          Sent with the page you are on<span v-if="page"> ({{ page }})</span> and the ERS version {{ appVersion }}.
          <template v-if="left !== null && left > 0"> You can send {{ left }} more today.</template>
        </p>
      </v-card-text>

      <v-card-actions>
        <v-spacer />
        <v-btn class="press" variant="text" :disabled="saving" @click="close">Cancel</v-btn>
        <v-btn class="press" color="primary" variant="flat" prepend-icon="mdi-send" :loading="saving" :disabled="left === 0 || adding" @click="send">Send to IMS</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.lbl {
  font-size: 12px;
  color: var(--ink-3);
}
.shots__list {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 8px;
}
.shot {
  position: relative;
  width: 120px;
  height: 80px;
  border: 1px solid var(--line);
  border-radius: 6px;
  overflow: hidden;
  background: var(--paper);
}
.shot__img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: top left;
}
.shot__remove {
  position: absolute;
  top: 4px;
  right: 4px;
}
</style>
