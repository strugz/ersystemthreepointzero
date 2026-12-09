<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import type { RouteLocationRaw } from 'vue-router';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import type { Crumb } from '@/layouts/AuthenticatedLayout.vue';
import { reviewLink, reviewOriginCrumb } from '@/views/approvals/reviewCrumbs';
import { reportingApi } from '@/features/reporting/api';
import { expensesApi } from '@/features/expenses/api';
import { approvalsApi } from '@/features/approvals/api';
import { approvalActionCopy } from '@/features/approvals/labels';
import ApprovalActionDialog from '@/features/approvals/components/ApprovalActionDialog.vue';
import type { ApprovalActionKind } from '@/features/approvals/types';
import type { ExpenseReportDetail } from '@/features/expenses/types';
import type { ReportEmailDelivery } from '@/features/reporting/types';
import { newIdempotencyKey } from '@/features/notifications/api';
import { ApiError } from '@/shared/api/client';
import { useSnackbar, describeError } from '@/shared/composables/useSnackbar';
import { formatDateTime } from '@/shared/format';
import { openPdf, renderPdfPage } from '@/shared/pdfPreview';

const route = useRoute();
const router = useRouter();
const { compact } = useLayoutMode();
const reportId = String(route.params.id);

// Opened from a review (approver, Finance, verifier): lead back there, where the actions are,
// not to the claimant's editor.
const fromReview = route.query.via === 'review';
const reportLink: RouteLocationRaw = fromReview ? reviewLink(reportId, route.query.from) : { name: 'report-edit', params: { id: reportId } };
const crumbs: Crumb[] = [
  fromReview ? reviewOriginCrumb(route.query.from) : { title: 'My reports', to: { name: 'reports' } },
  { title: 'Expense report', to: reportLink },
  { title: 'R47 PDF' },
];

const pdfUrl = ref<string | null>(null);
const pdfBlob = ref<Blob | null>(null);
const loading = ref(true);
const error = ref<string | null>(null);
const frame = ref<HTMLIFrameElement | null>(null);
// Phones: the landscape R47 is tiny at portrait width; turning the viewer a quarter turn lets it fill the
// screen when the phone is held sideways, even with the phone's own rotation lock on.
const rotated = ref(false);
const snack = useSnackbar();

// Phones and tablets cannot frame a PDF (Android shows only a placeholder, iOS only page 1), so there
// each page is drawn as an image with pdf.js, page 1 first. Desktop keeps the frame, which can print.
const pageImages = ref<string[]>([]);
const drawing = ref(false);
const drawFailed = ref(false);
let drawToken = 0;

function clearPages() {
  for (const u of pageImages.value) URL.revokeObjectURL(u);
  pageImages.value = [];
}

async function drawPages() {
  const token = ++drawToken;
  const blob = pdfBlob.value;
  clearPages();
  drawFailed.value = false;
  if (!blob || !compact.value) return;
  drawing.value = true;
  try {
    const doc = await openPdf(blob);
    try {
      for (let n = 1; n <= doc.numPages; n++) {
        const u = URL.createObjectURL(await renderPdfPage(doc, n));
        if (token !== drawToken) {
          URL.revokeObjectURL(u);
          return;
        }
        pageImages.value = [...pageImages.value, u];
      }
    } finally {
      void doc.destroy();
    }
  } catch {
    if (token === drawToken) drawFailed.value = true;
  } finally {
    if (token === drawToken) drawing.value = false;
  }
}

watch([pdfBlob, compact], () => void drawPages());

const emails = ref<ReportEmailDelivery[]>([]);
const emailing = ref(false);
// Kept after a failed send so a retry cannot email twice; cleared once the send is settled.
let emailKey: string | null = null;
const KEEP_KEY_CODES = new Set(['email_gateway_failed', 'email_gateway_unconfirmed', 'email_in_progress']);

const lastEmail = computed(() => emails.value[0] ?? null);
const lastEmailText = computed(() => {
  const e = lastEmail.value;
  if (!e) return null;
  const what = e.kind === 'R47' ? `Emailed by ${e.sentByName}` : 'Emailed automatically';
  const status = e.status === 'Sent' ? `to ${e.recipientCount} recipient${e.recipientCount === 1 ? '' : 's'}` : `(${e.status.toLowerCase()})`;
  return `${what} ${status}, ${formatDateTime(e.completedAt ?? e.createdAt)}`;
});

async function loadEmails() {
  try {
    emails.value = await reportingApi.emailHistory(reportId);
  } catch {
    // The sent status is a hint; the PDF stays usable without it.
    emails.value = [];
  }
}

async function emailPdf() {
  emailing.value = true;
  emailKey ??= newIdempotencyKey();
  try {
    const sent = await reportingApi.emailPdf(reportId, emailKey);
    emailKey = null;
    if (sent.replayed) {
      snack.info('This R47 was already emailed.');
    } else {
      snack.success(`R47 emailed to ${sent.recipientCount} recipient${sent.recipientCount === 1 ? '' : 's'}.`);
    }
  } catch (err) {
    // Keep the key when the email may already be on its way (network error, still sending, unconfirmed)
    // or the server may retry it (refused by the mail server); any other refusal sent nothing.
    if (err instanceof ApiError && !KEEP_KEY_CODES.has(err.code ?? '')) {
      emailKey = null;
    }
    snack.error(describeError(err, 'Unable to email the R47.'));
  } finally {
    emailing.value = false;
    await loadEmails();
  }
}

// The claimant previewing a draft or returned report can go on to file it; the editor runs the
// filing checklist and confirmation (it opens them on ?file=1). An approver opened from a review can
// approve here; the API decides (report.review.canApprove) and refuses anything stale.
const report = ref<ExpenseReportDetail | null>(null);
const fileLink: RouteLocationRaw = { name: 'report-edit', params: { id: reportId }, query: { file: '1' } };
const fileLabel = computed(() => (report.value?.status === 'Returned' ? 'Re-file report' : 'File report'));
const canApprove = computed(() => fromReview && !!report.value?.review?.canApprove);

async function loadReport() {
  try {
    report.value = await expensesApi.get(reportId);
  } catch {
    // Only offers the File / Approve buttons; the preview works without them.
    report.value = null;
  }
}

async function loadPdf() {
  const blob = await reportingApi.fetchPdf(reportId);
  if (pdfUrl.value) URL.revokeObjectURL(pdfUrl.value);
  pdfUrl.value = URL.createObjectURL(blob);
  pdfBlob.value = blob;
}

const action = ref<ApprovalActionKind | null>(null);
const acting = ref(false);
const actionError = ref<string | null>(null);

function startApprove() {
  actionError.value = null;
  action.value = 'approve';
}

async function confirmAction(note: string | null) {
  if (!report.value || !action.value) return;
  const kind = action.value;
  acting.value = true;
  actionError.value = null;
  try {
    const result = await approvalsApi.act(reportId, kind, note, report.value.rowVersion);
    report.value = result.report;
    action.value = null;
    snack.success(
      kind === 'approve' && result.status === 'ForApproval' && result.nextApproverName
        ? `Approved. Next: ${result.nextApproverName}.`
        : approvalActionCopy[kind].done,
    );
    if (result.status !== 'ForApproval') {
      await router.push(reviewOriginCrumb(route.query.from).to ?? { name: 'approvals' });
      return;
    }
    // Still in approval (next level): show the R47 as it now stands.
    await loadPdf().catch(() => undefined);
  } catch (err) {
    if (err instanceof ApiError && err.status === 400) {
      actionError.value = describeError(err);
    } else {
      // 403 / 409: the report moved on or is not ours to act on; show the current state.
      action.value = null;
      snack.fromError(err, 'Unable to complete the action.');
      await loadReport();
    }
  } finally {
    acting.value = false;
  }
}

onMounted(async () => {
  try {
    await loadPdf();
    void loadEmails();
    void loadReport();
  } catch (err) {
    if (err instanceof ApiError) {
      error.value =
        err.status === 403
          ? 'You are not allowed to view this report.'
          : err.status === 404
            ? 'Report not found.'
            : err.message;
    } else {
      error.value = 'Unable to load the report.';
    }
  } finally {
    loading.value = false;
  }
});

onBeforeUnmount(() => {
  drawToken++;
  clearPages();
  if (pdfUrl.value) {
    URL.revokeObjectURL(pdfUrl.value);
  }
});

function print() {
  frame.value?.contentWindow?.print();
}
</script>

<template>
  <AuthenticatedLayout
    :crumbs="crumbs"
    :back="reportLink"
  >
    <template #actions>
      <v-btn class="press" variant="text" prepend-icon="mdi-printer-outline" :disabled="!pdfUrl" @click="print">Print</v-btn>
      <v-btn class="press" variant="text" prepend-icon="mdi-email-outline" :disabled="!pdfUrl" :loading="emailing" @click="emailPdf">Email</v-btn>
      <v-btn class="press" variant="outlined" prepend-icon="mdi-download-outline" :href="pdfUrl ?? undefined" :download="`ExpenseReport-${reportId}.pdf`" :disabled="!pdfUrl">Download</v-btn>
      <v-btn
        class="press"
        color="primary"
        :variant="report?.canFile || canApprove ? 'outlined' : 'flat'"
        prepend-icon="mdi-open-in-new"
        :href="reportingApi.pdfUrl(reportId)"
        target="_blank"
        rel="noopener"
        :disabled="!pdfUrl"
      >
        Open in new tab
      </v-btn>
      <v-btn v-if="report?.canFile" class="press" color="primary" variant="flat" prepend-icon="mdi-send-outline" :to="fileLink">{{ fileLabel }}</v-btn>
      <v-btn v-if="canApprove" class="press" color="success" variant="flat" prepend-icon="mdi-check" @click="startApprove">Approve</v-btn>
    </template>
    <template #bottom>
      <v-btn class="press" variant="text" prepend-icon="mdi-email-outline" :disabled="!pdfUrl" :loading="emailing" @click="emailPdf">Email</v-btn>
      <v-btn class="press" variant="outlined" prepend-icon="mdi-download-outline" :href="pdfUrl ?? undefined" :download="`ExpenseReport-${reportId}.pdf`" :disabled="!pdfUrl">Download</v-btn>
      <v-btn v-if="report?.canFile" class="press" color="primary" variant="flat" prepend-icon="mdi-send-outline" :to="fileLink">File</v-btn>
      <v-btn v-else-if="canApprove" class="press" color="success" variant="flat" prepend-icon="mdi-check" @click="startApprove">Approve</v-btn>
      <v-btn v-else class="press" color="primary" variant="flat" prepend-icon="mdi-open-in-new" :href="reportingApi.pdfUrl(reportId)" target="_blank" rel="noopener" :disabled="!pdfUrl">Open</v-btn>
    </template>

    <div v-if="!compact" class="mb-4">
      <h1 class="page-title">Expense report (R47)</h1>
      <p class="text-body-2 text-medium-emphasis mb-0">The controlled form exactly as it prints. Landscape, US Letter.</p>
    </div>
    <p v-if="lastEmailText" class="text-body-2 text-medium-emphasis mb-3" data-testid="email-status">
      <v-icon icon="mdi-email-check-outline" size="small" class="mr-1" />{{ lastEmailText }}
    </p>

    <v-progress-linear v-if="loading" indeterminate color="primary" class="mb-4" />
    <v-alert v-else-if="error" type="error">{{ error }}</v-alert>
    <template v-else>
      <div v-if="compact" class="rotate-bar">
        <span class="text-caption text-medium-emphasis">{{ rotated ? 'Turn your phone sideways to read.' : 'Landscape form: rotate to read it larger.' }}</span>
        <v-btn class="press" size="small" :variant="rotated ? 'flat' : 'outlined'" color="primary" prepend-icon="mdi-phone-rotate-landscape" :aria-pressed="rotated" @click="rotated = !rotated">
          {{ rotated ? 'Upright' : 'Rotate' }}
        </v-btn>
      </div>
      <v-card class="pdf-card" :class="{ 'pdf-card--rotated': compact && rotated }">
        <div v-if="compact" class="pdf-pages" role="document" aria-label="Expense Report PDF">
          <v-progress-linear v-if="drawing && !pageImages.length" indeterminate color="primary" />
          <v-alert v-else-if="drawFailed" type="warning" variant="tonal" density="compact">
            The R47 could not be shown on this device. Use Download to open it.
          </v-alert>
          <img v-for="(src, i) in pageImages" :key="src" :src="src" :alt="`R47 page ${i + 1}`" class="pdf-page" />
        </div>
        <iframe v-else :key="pdfUrl ?? undefined" ref="frame" :src="pdfUrl ?? undefined" title="Expense Report PDF" class="pdf-frame" />
      </v-card>
    </template>

    <ApprovalActionDialog :action="action" :loading="acting" :error="actionError" @close="action = null" @confirm="confirmAction" />
  </AuthenticatedLayout>
</template>

<style scoped>
.pdf-card {
  overflow: hidden;
}
.pdf-frame {
  width: 100%;
  height: 78vh;
  border: 0;
  display: block;
  background: #525659;
}
.pdf-pages {
  height: 70vh;
  overflow: auto;
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 8px;
  background: #525659;
}
.pdf-page {
  display: block;
  flex: none;
  width: 100%;
  height: auto;
  background: #fff;
}
.rotate-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 10px;
}
/* A quarter turn clockwise: the viewer's width becomes the card's height and vice versa (container query units),
   so the page's top sits on the right edge, which is the top when the phone is turned to the left. */
.pdf-card--rotated {
  position: relative;
  /* Header, the email line, the rotate bar and the bottom action bar stay in view. */
  height: calc(100dvh - 250px);
  container-type: size;
}
.pdf-card--rotated .pdf-pages {
  position: absolute;
  top: 0;
  left: 0;
  width: 100cqh;
  height: 100cqw;
  transform-origin: top left;
  transform: translateX(100cqw) rotate(90deg);
}
/* Rotated, each page fits the viewer whole; the next page is a scroll away. */
.pdf-card--rotated .pdf-page {
  height: calc(100cqw - 16px);
  object-fit: contain;
}
</style>
