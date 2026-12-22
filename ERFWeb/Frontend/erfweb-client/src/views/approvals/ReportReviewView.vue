<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useDisplay } from 'vuetify';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import type { Crumb } from '@/layouts/AuthenticatedLayout.vue';
import { formatDate, formatDateTime, formatMoney } from '@/shared/format';
import { describeError, useSnackbar } from '@/shared/composables/useSnackbar';
import { ApiError } from '@/shared/api/client';
import { useSessionStore } from '@/app/stores/session';
import AppTestDeleteButton from '@/shared/ui/AppTestDeleteButton.vue';
import { expensesApi } from '@/features/expenses/api';
import { reportTypeLabel, usesCashAdvance } from '@/features/expenses/labels';
import ReportStatusChip from '@/features/expenses/components/ReportStatusChip.vue';
import ReportTotalsCard from '@/features/expenses/components/ReportTotalsCard.vue';
import ReportDetailsCard from '@/features/expenses/components/ReportDetailsCard.vue';
import ExpenseLinesTable from '@/features/expenses/components/ExpenseLinesTable.vue';
import CashAdvancesCard from '@/features/expenses/components/CashAdvancesCard.vue';
import AttachmentsPanel from '@/features/expenses/components/AttachmentsPanel.vue';
import ReceiptCheckDialog from '@/features/expenses/components/ReceiptCheckDialog.vue';
import ApprovalTimeline from '@/features/expenses/components/ApprovalTimeline.vue';
import FinanceSummaryCard from '@/features/expenses/components/FinanceSummaryCard.vue';
import type { Attachment, ExpenseLine, ExpenseReportDetail } from '@/features/expenses/types';
import { approvalsApi } from '@/features/approvals/api';
import { approvalActionCopy } from '@/features/approvals/labels';
import ApprovalActionDialog from '@/features/approvals/components/ApprovalActionDialog.vue';
import AdjustLineDialog from '@/features/approvals/components/AdjustLineDialog.vue';
import CrmCalendarCard from '@/features/approvals/components/CrmCalendarCard.vue';
import type { ApprovalActionKind } from '@/features/approvals/types';
import { verificationApi } from '@/features/verification/api';
import VerificationCard from '@/features/verification/components/VerificationCard.vue';
import VerificationActionDialog from '@/features/verification/components/VerificationActionDialog.vue';
import type { VerificationActionMode, VerificationActionPayload } from '@/features/verification/components/VerificationActionDialog.vue';
import type { Verification } from '@/features/verification/types';
import { financeApi } from '@/features/finance/api';
import FinanceQueueActions from '@/features/finance/components/FinanceQueueActions.vue';
import type { FinanceQueueItem } from '@/features/finance/types';
import { reviewOriginCrumb, reviewPdfLink } from './reviewCrumbs';

// Read-only review of someone else's report, for approvers, Finance, and Expense Verifiers. The API
// decides what the viewer may do (report.review, report.verification); these buttons only mirror it,
// and every refusal is surfaced.
const route = useRoute();
const router = useRouter();
const snack = useSnackbar();
const session = useSessionStore();
const { lgAndUp } = useDisplay();
const { compact } = useLayoutMode();
const reportId = String(route.params.id);

const report = ref<ExpenseReportDetail | null>(null);
const loading = ref(true);
const loadError = ref<string | null>(null);
const detailsOpen = ref(false);
// The claimant's CRM calendar is for signatories; the API refuses everyone else.
const isSignatory = computed(() => session.hasRole('SignatoryLevel1') || session.hasRole('SignatoryLevel2'));

async function load() {
  loading.value = true;
  loadError.value = null;
  try {
    report.value = await expensesApi.get(reportId);
    void loadFinanceItem();
  } catch (err) {
    loadError.value =
      err instanceof ApiError && err.status === 404
        ? 'Report not found.'
        : err instanceof ApiError && err.status === 403
          ? 'You are not allowed to view this report.'
          : 'Unable to load the report.';
  } finally {
    loading.value = false;
  }
}

onMounted(load);

// Finance gets the queue's Follow up, Receipts and Clear for payment here too. The queue row carries
// the tracking row version those actions need; it is found by the reference no. and matched by id.
const financeItem = ref<FinanceQueueItem | null>(null);

async function loadFinanceItem() {
  const r = report.value;
  if (!r?.finance || !r.referenceNo || !session.hasRole('Finance') || r.employeeUserId === session.user?.userId) {
    financeItem.value = null;
    return;
  }
  try {
    const page = await financeApi.queue({ page: 1, pageSize: 20, search: r.referenceNo, openOnly: false });
    financeItem.value = page.items.find((i) => i.reportId === r.id && !i.isOwnReport) ?? null;
  } catch {
    // The report stays readable without the buttons; the Finance queue still has them.
    financeItem.value = null;
  }
}

const crumbs = computed<Crumb[]>(() => [
  reviewOriginCrumb(route.query.from),
  { title: report.value?.referenceNo || 'Expense report', mono: !!report.value?.referenceNo },
]);
const pdfLink = reviewPdfLink(reportId, route.query.from);

const subtitle = computed(() => {
  const r = report.value;
  if (!r) return '';
  const parts = [
    r.employeeName,
    r.departmentName,
    reportTypeLabel[r.reportType],
    r.dateFrom || r.dateTo ? `${formatDate(r.dateFrom)} – ${formatDate(r.dateTo)}` : null,
  ];
  return parts.filter(Boolean).join(' · ');
});

const review = computed(() => report.value?.review ?? null);
const isOwnReport = computed(() => !!report.value && report.value.employeeUserId === session.user?.userId);
const hasActions = computed(() => {
  const r = review.value;
  return !!r && (r.canApprove || r.canReturn || r.canReject || r.canOverride);
});

// ---- receipts side by side with the lines ------------------------------------
const checking = ref(false);
const checkAttachmentId = ref<number | null>(null);

function openCheck(attachment: Attachment | null = null) {
  checkAttachmentId.value = attachment?.id ?? null;
  checking.value = true;
}

// ---- approve / return / reject / override -----------------------------------
const action = ref<ApprovalActionKind | null>(null);
const acting = ref(false);
const actionError = ref<string | null>(null);

function startAction(kind: ApprovalActionKind) {
  actionError.value = null;
  action.value = kind;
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
      checking.value = false;
      await router.push({ name: 'approvals' });
    }
  } catch (err) {
    if (err instanceof ApiError && err.status === 400) {
      actionError.value = describeError(err);
    } else {
      // 403 / 409: the report moved on or is not ours to act on; show the current state.
      action.value = null;
      snack.fromError(err, 'Unable to complete the action.');
      await load();
    }
  } finally {
    acting.value = false;
  }
}

// ---- verification (Finance raises and queries, verifier finds, Level 2 decides) ----
const vMode = ref<VerificationActionMode | null>(null);
const vRequest = ref<Verification | null>(null);
const vSaving = ref(false);
const vError = ref<string | null>(null);
const vBusyId = ref<number | null>(null);

function startVerification(mode: VerificationActionMode, request: Verification | null = null) {
  vError.value = null;
  vRequest.value = request;
  vMode.value = mode;
}

function closeVerification() {
  vMode.value = null;
  vRequest.value = null;
}

async function pickUp(request: Verification) {
  vBusyId.value = request.id;
  try {
    report.value = await verificationApi.pickUp(request.id, request.rowVersion);
    snack.success('Picked up. Check the facts, then record your finding.');
  } catch (err) {
    snack.fromError(err, 'Unable to pick up the request.');
    await load();
  } finally {
    vBusyId.value = null;
  }
}

async function saveVerification(payload: VerificationActionPayload) {
  const mode = vMode.value;
  const request = vRequest.value;
  if (!mode) return;
  vSaving.value = true;
  vError.value = null;
  try {
    if (mode === 'raise' && payload.lineId !== undefined) {
      report.value = await verificationApi.raise(reportId, payload.lineId, payload.note ?? '');
      snack.success('Sent to the verifiers. Clearance waits until the check is done.');
    } else if (mode === 'finding' && request && payload.finding) {
      report.value = await verificationApi.recordFinding(request.id, payload.finding, payload.note, request.rowVersion);
      snack.success('Finding recorded and sent to Finance.');
    } else if (mode === 'query' && request) {
      report.value = await verificationApi.query(request.id, payload.note ?? '', request.rowVersion);
      snack.success('Query sent to the Level 2 Signatory.');
    } else if (mode === 'decide' && request && payload.disposition) {
      report.value = await verificationApi.decide(request.id, payload.disposition, payload.note, request.rowVersion);
      snack.success('Decision saved.');
    }
    closeVerification();
  } catch (err) {
    if (err instanceof ApiError && err.status === 400) {
      vError.value = describeError(err);
    } else {
      closeVerification();
      snack.fromError(err, 'Unable to complete the verification step.');
      await load();
    }
  } finally {
    vSaving.value = false;
  }
}

// ---- lower a line ------------------------------------------------------------
const adjusting = ref<ExpenseLine | null>(null);
const savingAdjust = ref(false);
const adjustError = ref<string | null>(null);

function startAdjust(line: ExpenseLine) {
  adjustError.value = null;
  adjusting.value = line;
}

async function saveAdjust(amount: number, reason: string) {
  const line = adjusting.value;
  if (!line) return;
  savingAdjust.value = true;
  adjustError.value = null;
  try {
    report.value = await approvalsApi.adjustLine(reportId, line.id, amount, reason, line.rowVersion);
    adjusting.value = null;
    snack.success('Line amount lowered.');
  } catch (err) {
    if (err instanceof ApiError && err.status === 400) {
      adjustError.value = describeError(err);
    } else {
      adjusting.value = null;
      snack.fromError(err, 'Unable to lower the amount.');
      await load();
    }
  } finally {
    savingAdjust.value = false;
  }
}
</script>

<template>
  <AuthenticatedLayout :crumbs="crumbs">
    <template #actions>
      <template v-if="report">
        <v-btn class="press" variant="text" prepend-icon="mdi-printer-outline" :to="pdfLink">R47 PDF</v-btn>
        <AppTestDeleteButton
          v-if="session.hasRole('SystemAdministrator')"
          text
          kind="reports"
          :id="report.id"
          :label="`the report ${report.referenceNo ?? '(draft)'}`"
          @deleted="router.push({ name: 'approvals' })"
        />
        <template v-if="review">
          <v-btn v-if="review.canReject" class="press" variant="text" color="error" @click="startAction('reject')">Reject</v-btn>
          <v-btn v-if="review.canReturn" class="press" variant="outlined" color="warning" prepend-icon="mdi-undo-variant" @click="startAction('return')">Return</v-btn>
          <v-btn v-if="review.canOverride" class="press" variant="outlined" color="primary" @click="startAction('override')">Override</v-btn>
          <v-btn v-if="review.canApprove" class="press" variant="flat" color="success" prepend-icon="mdi-check" @click="startAction('approve')">Approve</v-btn>
        </template>
      </template>
    </template>

    <template #title-mobile>
      <div v-if="report" class="text-body-1 font-weight-medium text-truncate mono">{{ report.referenceNo || 'Expense report' }}</div>
      <div v-if="report" class="text-caption text-medium-emphasis text-truncate">{{ subtitle }}</div>
    </template>
    <template #actions-mobile>
      <template v-if="report">
        <ReportStatusChip :status="report.status" />
        <v-menu location="bottom end" :offset="6">
          <template #activator="{ props: menu }">
            <v-btn v-bind="menu" class="press" icon="mdi-dots-vertical" variant="text" aria-label="More actions" />
          </template>
          <v-card min-width="220" class="pa-1">
            <v-list density="compact" class="py-0">
              <v-list-item prepend-icon="mdi-printer-outline" title="R47 PDF" :to="pdfLink" />
              <v-list-item v-if="report.attachments.length" prepend-icon="mdi-file-compare" title="Check receipts" @click="openCheck()" />
              <v-list-item v-if="review?.canOverride" prepend-icon="mdi-debug-step-over" title="Override Level 1" @click="startAction('override')" />
              <v-list-item v-if="review?.canReject" prepend-icon="mdi-close-octagon-outline" title="Reject" base-color="error" @click="startAction('reject')" />
            </v-list>
          </v-card>
        </v-menu>
      </template>
    </template>

    <template v-if="report && review && (review.canApprove || review.canReturn)" #bottom>
      <v-btn v-if="review.canReturn" class="press" variant="outlined" color="warning" prepend-icon="mdi-undo-variant" @click="startAction('return')">Return</v-btn>
      <v-btn v-if="review.canApprove" class="press" variant="flat" color="success" prepend-icon="mdi-check" @click="startAction('approve')">Approve</v-btn>
    </template>

    <v-progress-linear v-if="loading && !report" indeterminate color="primary" class="mb-4" />
    <v-alert v-else-if="loadError" type="error">{{ loadError }}</v-alert>

    <div v-else-if="report" class="review" :class="{ 'review--wide': lgAndUp }">
      <div class="review__main">
        <div v-if="!compact" class="title-row">
          <h1 class="page-title">{{ report.employeeName }}</h1>
          <ReportStatusChip :status="report.status" />
          <span class="text-body-2 text-medium-emphasis">
            {{ reportTypeLabel[report.reportType] }}<span v-if="report.departmentName"> · {{ report.departmentName }}</span><span v-if="report.filedAt"> · filed {{ formatDateTime(report.filedAt) }}</span>
          </span>
        </div>

        <v-alert v-if="isOwnReport" type="info" density="compact">This is your own report. Nobody approves their own report.</v-alert>
        <v-alert v-else-if="report.status === 'ForApproval' && !hasActions" type="info" density="compact">
          You have no action on this report right now. It is waiting for another step, or your step is done.
        </v-alert>
        <v-alert v-if="review?.canAdjustLines" type="info" variant="tonal" density="compact" icon="mdi-arrow-down-bold-circle-outline">
          <template v-if="compact">Tap a line marked <v-icon icon="mdi-arrow-down-bold-circle-outline" size="16" color="primary" /> to lower its amount, with a reason, before you approve.</template>
          <template v-else>You can lower a line amount, with a reason, before you approve.</template>
          Amounts lock after the first approval.
        </v-alert>
        <v-alert v-if="report.status === 'Rejected' || report.status === 'Returned'" :type="report.status === 'Rejected' ? 'error' : 'warning'" density="compact">
          <div class="font-weight-medium">{{ report.status === 'Rejected' ? 'Rejected' : 'Returned to the employee' }}</div>
          <div v-if="report.cancelNote" class="text-body-2" style="white-space: pre-line">{{ report.cancelNote }}</div>
        </v-alert>

        <ReportTotalsCard v-if="!lgAndUp" :total="report.totalAmount" :cash-advance="report.cashAdvanceTotal" :variant="compact ? 'card' : 'strip'" />

        <ReportDetailsCard v-model:open="detailsOpen" :report="report" :editable="false" :saving="false" />

        <CashAdvancesCard v-if="usesCashAdvance(report.reportType)" :lines="report.cashAdvances" :editable="false" />

        <v-card>
          <div class="card-h">
            <div class="d-flex align-baseline ga-3 flex-wrap">
              <span class="card-t">Expense lines</span>
              <span class="card-meta">{{ report.lines.length }} line{{ report.lines.length === 1 ? '' : 's' }}</span>
            </div>
            <div class="d-flex align-center ga-2">
              <v-btn
                v-if="report.attachments.length && report.lines.length"
                class="press"
                size="small"
                variant="tonal"
                color="primary"
                prepend-icon="mdi-file-compare"
                @click="openCheck()"
              >
                {{ compact ? 'Receipts' : 'Check receipts side by side' }}
              </v-btn>
              <span v-if="compact" class="mono card-t">{{ formatMoney(report.totalAmount) }}</span>
            </div>
          </div>
          <ExpenseLinesTable
            :lines="report.lines"
            :editable="false"
            :adjustable="!!review?.canAdjustLines"
            :busy-line-id="savingAdjust ? (adjusting?.id ?? null) : null"
            @adjust="startAdjust"
          />
        </v-card>

        <CrmCalendarCard v-if="isSignatory && !isOwnReport" :report-id="report.id" :start-open="!compact" />

        <VerificationCard
          v-if="report.verification"
          :panel="report.verification"
          :busy-id="vBusyId"
          @request="startVerification('raise')"
          @pick-up="pickUp"
          @finding="startVerification('finding', $event)"
          @query="startVerification('query', $event)"
          @decide="startVerification('decide', $event)"
        />

        <div v-if="!lgAndUp" class="review__two-up">
          <ApprovalTimeline :steps="report.approvalSteps" :status="report.status" :cycle="report.currentCycle" />
          <FinanceSummaryCard v-if="report.finance" :finance="report.finance" :credit-date="report.creditDate">
            <FinanceQueueActions v-if="financeItem" :item="financeItem" @changed="load" />
          </FinanceSummaryCard>
          <AttachmentsPanel class="review__span" :report-id="report.id" :attachments="report.attachments" :editable="false" viewable @view="openCheck" />
        </div>
      </div>

      <aside v-if="lgAndUp" class="review__side">
        <ReportTotalsCard :total="report.totalAmount" :cash-advance="report.cashAdvanceTotal" />
        <ApprovalTimeline :steps="report.approvalSteps" :status="report.status" :cycle="report.currentCycle" />
        <FinanceSummaryCard v-if="report.finance" :finance="report.finance" :credit-date="report.creditDate">
          <FinanceQueueActions v-if="financeItem" :item="financeItem" @changed="load" />
        </FinanceSummaryCard>
        <AttachmentsPanel :report-id="report.id" :attachments="report.attachments" :editable="false" viewable @view="openCheck" />
      </aside>

      <ReceiptCheckDialog
        v-model="checking"
        :report="report"
        :start-attachment-id="checkAttachmentId"
        @approve="startAction('approve')"
        @return="startAction('return')"
        @adjust="startAdjust"
      />

      <ApprovalActionDialog :action="action" :loading="acting" :error="actionError" @close="action = null" @confirm="confirmAction" />
      <VerificationActionDialog
        :mode="vMode"
        :request="vRequest"
        :lines="report.lines"
        :saving="vSaving"
        :error="vError"
        @close="closeVerification"
        @save="saveVerification"
      />
      <AdjustLineDialog :line="adjusting" :saving="savingAdjust" :error="adjustError" @close="adjusting = null" @save="saveAdjust" />
    </div>
  </AuthenticatedLayout>
</template>

<style scoped>
.review {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 32px;
  align-items: start;
}
.review--wide {
  grid-template-columns: minmax(0, 1fr) 340px;
}
.review__main,
.review__side {
  display: flex;
  flex-direction: column;
  gap: 20px;
  min-width: 0;
}
.review__side {
  gap: 16px;
  position: sticky;
  top: calc(var(--shell-header) + 28px);
  /* Taller than a short window, the panel scrolls on its own so Receipts stays reachable. */
  max-height: calc(100vh - var(--shell-header) - 48px);
  overflow-y: auto;
  overscroll-behavior: contain;
}
.review__side > * {
  flex-shrink: 0;
}
.title-row {
  display: flex;
  align-items: baseline;
  gap: 14px;
  flex-wrap: wrap;
}
.review__two-up {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}
.review__span {
  grid-column: span 2;
}
@media (max-width: 959.98px) {
  .review__main {
    gap: 14px;
  }
  .review__two-up {
    grid-template-columns: 1fr;
    gap: 14px;
  }
  .review__span {
    grid-column: span 1;
  }
}
</style>
