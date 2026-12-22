<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { VBottomSheet, VMenu } from 'vuetify/components';
import { formatBytes } from '@/shared/format';
import { hasCamera } from '@/shared/images';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import AppCameraCapture from '@/shared/ui/AppCameraCapture.vue';
import { expensesApi } from '../api';
import { attachmentTypeName, documentTypeIcon, fallbackDocumentTypes, formCodeText, formCodeTitle, hasFormCode, isApprovedForm } from '../labels';
import type { Attachment, AttachmentDocumentType, DocumentTypeOption } from '../types';

// `viewable`: a reviewer's panel; a file opens in the side-by-side check (emits `view`) instead of a new tab.
const props = withDefaults(
  defineProps<{ reportId: string; attachments: Attachment[]; editable: boolean; viewable?: boolean; uploading?: boolean; busyId?: number | null }>(),
  { viewable: false, uploading: false, busyId: null },
);

const emit = defineEmits<{
  upload: [file: File, documentType: AttachmentDocumentType];
  remove: [attachment: Attachment];
  view: [attachment: Attachment];
}>();

// What the next file is; Sponsorship and Demo lines need their document uploaded with its type.
const documentType = ref<AttachmentDocumentType>('Receipt');

// The choices are Master data -> Document types; a failed load keeps Receipt only, and the server checks the type anyway.
const documentTypes = ref<DocumentTypeOption[]>(fallbackDocumentTypes);
onMounted(async () => {
  if (!props.editable) return;
  try {
    const loaded = await expensesApi.documentTypes();
    if (loaded.length > 0) documentTypes.value = loaded;
  } catch {
    // Keep the fallback; the upload still works as a receipt.
  }
});

// The type list opens as a bottom sheet on phones and tablets and as a menu under the trigger on desktop.
const { compact } = useLayoutMode();
const typeOpen = ref(false);
const currentType = computed(() => documentTypes.value.find((o) => o.code === documentType.value) ?? documentTypes.value[0]);
const menuProps = { location: 'bottom end', offset: 6 } as const;

function chooseType(value: AttachmentDocumentType) {
  documentType.value = value;
  typeOpen.value = false;
}

const picker = ref<HTMLInputElement | null>(null);
const showCamera = hasCamera();
const cameraOpen = ref(false);
const dragging = ref(false);

function pick() {
  picker.value?.click();
}

function onPicked(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  if (file) {
    emit('upload', file, documentType.value);
  }
  input.value = '';
}

function onDrop(event: DragEvent) {
  dragging.value = false;
  const file = event.dataTransfer?.files?.[0];
  if (file && props.editable) {
    emit('upload', file, documentType.value);
  }
}

function icon(contentType: string): string {
  return contentType === 'application/pdf' ? 'mdi-file-pdf-box' : 'mdi-file-image-outline';
}
</script>

<template>
  <v-card>
    <div class="card-h">
      <span class="card-t">Receipts</span>
      <span class="card-meta">{{ attachments.length }} file{{ attachments.length === 1 ? '' : 's' }}</span>
    </div>

    <ul class="files" :class="{ 'files--empty': attachments.length === 0 }">
      <li v-if="attachments.length === 0" class="files__none text-body-2 text-medium-emphasis">No scans attached yet.</li>
      <li v-for="(a, i) in attachments" :key="a.id" class="file stagger-in" :style="{ '--i': Math.min(i, 8) }">
        <v-icon :icon="icon(a.contentType)" size="18" class="file__icon" />
        <button v-if="viewable" type="button" class="file__name file__name--btn" :title="`${a.uploadedBy}`" @click="emit('view', a)">
          {{ a.fileName }}
        </button>
        <a v-else class="file__name" :href="expensesApi.attachmentUrl(props.reportId, a.id)" target="_blank" rel="noopener" :title="`${a.uploadedBy}`">
          {{ a.fileName }}
        </a>
        <span v-if="a.documentType && a.documentType !== 'Receipt'" class="pill pill--neutral">{{ attachmentTypeName(a) }}</span>
        <span
          v-if="hasFormCode(a.documentType)"
          class="pill"
          :class="a.formCodeCheck === 'Found' ? 'pill--success' : 'pill--warning'"
          :title="formCodeTitle[a.formCodeCheck ?? 'None']"
        >
          {{ formCodeText[a.formCodeCheck ?? 'None'] }}
        </span>
        <span class="file__size mono">{{ formatBytes(a.sizeBytes) }}</span>
        <v-btn
          v-if="editable"
          class="press file__del"
          icon="mdi-close"
          size="x-small"
          variant="text"
          aria-label="Delete attachment"
          :loading="busyId === a.id"
          @click="emit('remove', a)"
        />
      </li>
    </ul>

    <div v-if="editable" class="upload">
      <component :is="compact ? VBottomSheet : VMenu" v-model="typeOpen" v-bind="compact ? {} : menuProps">
        <template #activator="{ props: activator }">
          <button type="button" class="upload__type" v-bind="activator" :disabled="uploading">
            <span class="upload__type-label">This file is a</span>
            <v-icon :icon="documentTypeIcon(currentType.code)" size="18" class="upload__type-icon" />
            <span class="upload__type-value">{{ currentType.name }}</span>
            <v-icon icon="mdi-chevron-down" size="18" class="upload__type-chev" :class="{ 'upload__type-chev--open': typeOpen }" />
          </button>
        </template>
        <v-card class="types" :class="{ 'types--sheet': compact }">
          <template v-if="compact">
            <div class="types__grabber" aria-hidden="true" />
            <div class="types__head">This file is a</div>
          </template>
          <v-list density="comfortable" class="py-1" aria-label="This file is a">
            <v-list-item
              v-for="o in documentTypes"
              :key="o.code"
              :active="o.code === documentType"
              color="primary"
              :prepend-icon="documentTypeIcon(o.code)"
              :title="o.name"
              :subtitle="o.hint ?? undefined"
              min-height="56"
              @click="chooseType(o.code)"
            >
              <template v-if="o.code === documentType" #append>
                <v-icon icon="mdi-check" color="primary" size="20" />
              </template>
            </v-list-item>
          </v-list>
        </v-card>
      </component>
      <v-alert v-if="isApprovedForm(currentType.code)" type="warning" variant="tonal" density="compact" rounded="0" role="status">
        <strong>Upload the approved form only.</strong> It must already be signed by the approver.<template v-if="currentType.code === 'JobOrder'"> The Expense Verifier will not verify a Vehicle emergency purchase line unless the admin has been notified about this Job Order (JO).</template>
      </v-alert>
      <div class="upload__body">
        <div v-if="showCamera" class="sources">
          <button type="button" class="source source--primary press" :disabled="uploading" @click="cameraOpen = true">
            <v-progress-circular v-if="uploading" indeterminate size="20" width="2" />
            <v-icon v-else icon="mdi-camera-outline" size="22" />
            <span>{{ uploading ? 'Uploading…' : 'Take photo' }}</span>
          </button>
          <button type="button" class="source press" :disabled="uploading" @click="pick">
            <v-icon icon="mdi-file-upload-outline" size="22" />
            <span>Choose file</span>
          </button>
        </div>
        <button
          v-else
          type="button"
          class="drop press"
          :class="{ 'drop--active': dragging }"
          :disabled="uploading"
          @click="pick"
          @dragover.prevent="dragging = true"
          @dragleave="dragging = false"
          @drop.prevent="onDrop"
        >
          <span class="drop__icon">
            <v-progress-circular v-if="uploading" indeterminate size="18" width="2" />
            <v-icon v-else icon="mdi-tray-arrow-up" size="20" />
          </span>
          <span class="drop__text">
            <span class="drop__title">{{ uploading ? 'Uploading…' : dragging ? 'Drop to upload' : 'Choose a file' }}</span>
            <span class="drop__sub">or drop it here · JPEG, PNG or PDF</span>
          </span>
        </button>
      </div>
      <input ref="picker" type="file" accept="image/jpeg,image/png,application/pdf" hidden @change="onPicked" />
      <AppCameraCapture
        v-if="showCamera"
        v-model="cameraOpen"
        :title="currentType.name"
        @capture="(file: File) => emit('upload', file, documentType)"
      />
    </div>
    <p class="files__hint text-caption text-medium-emphasis">Photos are shrunk before upload to save space. Finance still needs the original receipts.</p>
  </v-card>
</template>

<style scoped>
.files {
  list-style: none;
  margin: 0;
  padding: 6px 20px 0;
  display: flex;
  flex-direction: column;
}
.files--empty {
  padding-top: 12px;
}
.file {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 40px;
  font-size: 13px;
  border-bottom: 1px solid var(--line);
}
.file:last-child {
  border-bottom: 0;
}
.file__icon {
  color: var(--ink-2);
}
.file__name {
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: var(--ink);
  text-decoration: none;
}
.file__name--btn {
  background: none;
  border: 0;
  padding: 0;
  font: inherit;
  text-align: left;
  cursor: pointer;
}
.file__name:hover {
  text-decoration: underline;
}
.file__size {
  color: var(--ink-3);
  font-size: 12px;
}
.upload {
  margin: 12px 20px 0;
  border: 1px solid var(--line);
  border-radius: 10px;
  overflow: hidden;
}
.upload__type {
  width: 100%;
  min-height: 44px;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 0 12px 0 14px;
  border: 0;
  border-bottom: 1px solid var(--line);
  background: transparent;
  color: var(--ink);
  font: inherit;
  text-align: left;
  cursor: pointer;
  -webkit-tap-highlight-color: transparent;
  transition: background-color 120ms ease;
}
.upload__type:active {
  background: var(--navy-soft);
}
@media (hover: hover) and (pointer: fine) {
  .upload__type:hover {
    background: var(--navy-soft);
  }
}
.upload .upload__type:focus-visible {
  outline-offset: -2px;
}
.upload__type:disabled {
  opacity: 0.6;
  cursor: default;
}
.upload__type-label {
  flex: 1;
  font-size: 12px;
  color: var(--ink-3);
  white-space: nowrap;
}
.upload__type-icon {
  color: var(--navy);
}
.upload__type-value {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 600;
}
.upload__type-chev {
  color: var(--ink-3);
  transition: transform 200ms var(--ease-out);
}
.upload__type-chev--open {
  transform: rotate(180deg);
}
.upload__body {
  padding: 10px;
}
.drop {
  width: 100%;
  min-height: 64px;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 14px;
  border: 1px dashed var(--line-2);
  border-radius: 8px;
  background: transparent;
  font: inherit;
  text-align: left;
  cursor: pointer;
  -webkit-tap-highlight-color: transparent;
  transition: border-color 120ms ease, background-color 120ms ease, transform var(--dur-press) var(--ease-out);
}
/* Children would fire dragleave as the pointer crosses them. */
.drop > * {
  pointer-events: none;
}
@media (hover: hover) and (pointer: fine) {
  .drop:hover:not(:disabled) {
    border-color: var(--navy);
  }
}
.drop--active {
  border-color: var(--navy);
  background: var(--navy-soft);
}
.drop:disabled {
  cursor: default;
}
.drop__icon {
  flex: none;
  width: 36px;
  height: 36px;
  border-radius: 50%;
  display: grid;
  place-items: center;
  background: var(--navy-soft);
  color: var(--navy);
  transition: transform 200ms var(--ease-out);
}
.drop--active .drop__icon {
  transform: translateY(-2px);
}
.drop__text {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}
.drop__title {
  font-size: 13px;
  font-weight: 600;
  color: var(--ink);
}
.drop__sub {
  font-size: 12px;
  color: var(--ink-3);
}
.types {
  min-width: 300px;
  max-height: min(80vh, 560px);
  overflow-y: auto;
}
.types--sheet {
  min-width: 0;
  border-radius: 16px 16px 0 0 !important;
  padding-bottom: env(safe-area-inset-bottom);
}
.types__grabber {
  width: 36px;
  height: 4px;
  margin: 8px auto 4px;
  border-radius: 2px;
  background: var(--line-2);
}
.types__head {
  padding: 6px 20px 2px;
  font-size: 13px;
  font-weight: 700;
  color: var(--ink-2);
}
.sources {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
}
.source {
  min-height: 72px;
  border-radius: 10px;
  border: 1px dashed var(--line-2);
  background: transparent;
  color: var(--ink-2);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 6px;
  cursor: pointer;
  -webkit-tap-highlight-color: transparent;
}
.source--primary {
  border: 0;
  background: var(--navy);
  color: #fff;
}
.source:disabled {
  opacity: 0.6;
  cursor: default;
}
.source:focus-visible,
.drop:focus-visible,
.upload__type:focus-visible {
  outline: 2px solid var(--navy);
  outline-offset: 2px;
}
.files__hint {
  margin: 0;
  padding: 10px 20px 16px;
}
</style>
