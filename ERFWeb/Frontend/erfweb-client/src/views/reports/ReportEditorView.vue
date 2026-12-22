<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useDisplay } from 'vuetify';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import type { Crumb } from '@/layouts/AuthenticatedLayout.vue';
import AppConfirmDialog from '@/shared/ui/AppConfirmDialog.vue';
import AppTestDeleteButton from '@/shared/ui/AppTestDeleteButton.vue';
import { useSessionStore } from '@/app/stores/session';
import { formatBytes, formatDate, formatDateTime, formatMoney } from '@/shared/format';
import { creditDayText, cutoffText } from '@/shared/creditSchedule';
import { describeError, useSnackbar } from '@/shared/composables/useSnackbar';
import { ApiError } from '@/shared/api/client';
import { expensesApi } from '@/features/expenses/api';
import {
  categoryLabel,
  countedDocumentType,
  isVehicleCategory,
  normalizePlate,
  reportTypeLabel,
  usesCashAdvance,
  usesRevolvingFund,
  vehicleParts,
} from '@/features/expenses/labels';
import { lineSortOptions, sortedLineIds, type LineSort } from '@/features/expenses/lineOrder';
import ReportStatusChip from '@/features/expenses/components/ReportStatusChip.vue';
import ReportDetailsCard from '@/features/expenses/components/ReportDetailsCard.vue';
import ReportTotalsCard from '@/features/expenses/components/ReportTotalsCard.vue';
import FilingChecklist from '@/features/expenses/components/FilingChecklist.vue';
import type { ChecklistItem } from '@/features/expenses/components/FilingChecklist.vue';
import ExpenseLinesTable from '@/features/expenses/components/ExpenseLinesTable.vue';
import ExpenseLineDialog from '@/features/expenses/components/ExpenseLineDialog.vue';
import CashAdvancesCard from '@/features/expenses/components/CashAdvancesCard.vue';
import CashAdvanceDialog from '@/features/expenses/components/CashAdvanceDialog.vue';
import AttachmentsPanel from '@/features/expenses/components/AttachmentsPanel.vue';
import { compressImage } from '@/shared/images';
import ApprovalTimeline from '@/features/expenses/components/ApprovalTimeline.vue';
import FinanceSummaryCard from '@/features/expenses/components/FinanceSummaryCard.vue';
import VerificationCard from '@/features/verification/components/VerificationCard.vue';
import type {
  Attachment,
  AttachmentDocumentType,
  CashAdvanceLine,
  CrmActivityPickList,
  EmployeeRates,
  ExpenseLine,
  ExpenseReportDetail,
  FareModeOption,
  FilingReadiness,
  TollGateOption,
  TollRateOption,
  MyVehicle,
  ReportHeaderInput,
  SaveCashAdvanceLineInput,
  SaveExpenseLineInput,
  WorkWithOption,
} from '@/features/expenses/types';

const route = useRoute();
const router = useRouter();
const session = useSessionStore();
const isAdmin = computed(() => session.hasRole('SystemAdministrator'));
const snack = useSnackbar();
const { lgAndUp } = useDisplay();
const { compact } = useLayoutMode();
const reportId = String(route.params.id);

const report = ref<ExpenseReportDetail | null>(null);
const loading = ref(true);
const loadError = ref<string | null>(null);

const workWith = ref<WorkWithOption[]>([]);
const rates = ref<EmployeeRates | null>(null);
const fareModes = ref<FareModeOption[]>([]);
const tollGates = ref<TollGateOption[]>([]);
const tollRates = ref<TollRateOption[]>([]);
const readiness = ref<FilingReadiness | null>(null);

async function load() {
  loading.value = true;
  loadError.value = null;
  try {
    report.value = await expensesApi.get(reportId);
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

async function loadLookups() {
  const [ww, fr, fm, mv, tg, tr] = await Promise.allSettled([
    expensesApi.workWith(),
    expensesApi.filingReadiness(report.value?.departmentId),
    expensesApi.fareModes(),
    expensesApi.myVehicle(),
    expensesApi.tollGates(),
    expensesApi.tollRates(),
  ]);
  if (ww.status === 'fulfilled') workWith.value = ww.value;
  if (fr.status === 'fulfilled') readiness.value = fr.value;
  if (fm.status === 'fulfilled') fareModes.value = fm.value;
  if (mv.status === 'fulfilled') savedVehicle.value = mv.value;
  if (tg.status === 'fulfilled') tollGates.value = tg.value;
  if (tr.status === 'fulfilled') tollRates.value = tr.value;
}

// ---- saved vehicle --------------------------------------------------------------------------
// After a Gas or Vehicle emergency purchase line is saved with a vehicle the employee has not saved (or a different
// one), offer to keep it in their details so new lines fill it in. Not offered when the saved vehicle could not be
// loaded; "Cancel" remembers the plate in this browser so the same plate is not offered again.
const savedVehicle = ref<MyVehicle | null>(null);
const vehicleOffer = ref<{ model: string; plateNo: string } | null>(null);
const savingVehicle = ref(false);
const DECLINED_PLATES_KEY = 'erfweb.declinedVehiclePlates';

function declinedPlates(): string[] {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(DECLINED_PLATES_KEY) ?? '[]');
    return Array.isArray(value) ? value.filter((p): p is string => typeof p === 'string') : [];
  } catch {
    return [];
  }
}

function offerVehicle(input: SaveExpenseLineInput) {
  if (!savedVehicle.value || !isVehicleCategory(input.category)) return;
  const parts = vehicleParts(input.particulars ?? '');
  const plateNo = normalizePlate(parts.plate);
  if (!parts.model || !plateNo) return;
  const saved = savedVehicle.value;
  if ((saved.model === parts.model && saved.plateNo === plateNo) || declinedPlates().includes(plateNo)) return;
  vehicleOffer.value = { model: parts.model, plateNo };
}

const vehicleOfferMessage = computed(() => {
  const offer = vehicleOffer.value;
  if (!offer) return '';
  const offered = `${offer.model} · ${offer.plateNo}`;
  const saved = savedVehicle.value;
  return saved?.model && saved.plateNo
    ? `Replace your saved vehicle (${saved.model} · ${saved.plateNo}) with ${offered}?`
    : `Save ${offered} to your details? Your next Gas and Vehicle emergency purchase lines will fill it in.`;
});

function closeVehicleOffer(open: boolean) {
  if (open || savingVehicle.value || !vehicleOffer.value) return;
  try {
    localStorage.setItem(DECLINED_PLATES_KEY, JSON.stringify([...declinedPlates(), vehicleOffer.value.plateNo].slice(-20)));
  } catch {
    // Not remembered: the offer may come back for this plate, which is harmless.
  }
  vehicleOffer.value = null;
}

async function saveVehicle() {
  if (!vehicleOffer.value) return;
  savingVehicle.value = true;
  try {
    savedVehicle.value = await expensesApi.updateMyVehicle(vehicleOffer.value);
    snack.success('Vehicle saved to your details.');
    vehicleOffer.value = null;
  } catch (err) {
    snack.error(describeError(err, 'Unable to save the vehicle.'));
  } finally {
    savingVehicle.value = false;
  }
}

// Rates are versioned by date, so they follow the line dialog's date. Debounced while typing; a
// failed fetch keeps the last good rates, and a late response for an older date is ignored.
let ratesTimer: ReturnType<typeof setTimeout> | undefined;
let ratesRequest = 0;
let ratesDate: string | null = null;

function onLineDateChange(date: string) {
  clearTimeout(ratesTimer);
  if (date === ratesDate && rates.value) {
    ratesRequest++; // Drop any in-flight fetch for a date the user has moved away from.
    return;
  }
  // The first fetch (dialog just opened) goes out immediately; edits while typing are debounced.
  const delay = rates.value ? 300 : 0;
  ratesTimer = setTimeout(async () => {
    const request = ++ratesRequest;
    try {
      const result = await expensesApi.myRates(date, report.value?.departmentId);
      if (request === ratesRequest) {
        rates.value = result;
        ratesDate = date;
      }
    } catch {
      // Keep the last good rates: they only pre-fill amounts, and the server validates the line.
    }
  }, delay);
}
onBeforeUnmount(() => clearTimeout(ratesTimer));

// "File report" on the R47 preview lands here (?file=1) so filing keeps one checklist and one confirmation.
const fileRequested = route.query.file === '1';

onMounted(async () => {
  await load();
  let lookups: Promise<unknown> = Promise.resolve();
  if (report.value?.canEdit) {
    lookups = loadLookups();
  } else if (report.value) {
    lookups = expensesApi.filingReadiness(report.value.departmentId).then((v) => (readiness.value = v)).catch(() => undefined);
  }
  if (fileRequested) {
    void router.replace({ query: { ...route.query, file: undefined } });
    await lookups;
    if (canFileNow.value) {
      fileDialog.value = true;
    } else if (report.value?.canFile) {
      snack.info('Finish the filing checklist before you file.');
    }
  }
});

// A 409 means someone else changed the report; reload so the user sees the current state.
async function handleMutationError(err: unknown, fallback: string) {
  snack.fromError(err, fallback);
  if (err instanceof ApiError && err.status === 409) {
    await load();
  }
}

const crumbs = computed<Crumb[]>(() => [
  { title: 'My reports', to: { name: 'reports' } },
  { title: report.value?.referenceNo || 'Expense report', mono: !!report.value?.referenceNo },
]);

const periodLabel = computed(() => {
  const r = report.value;
  return r && (r.dateFrom || r.dateTo) ? `${formatDate(r.dateFrom)} – ${formatDate(r.dateTo)}` : '';
});
const subtitle = computed(() => {
  const r = report.value;
  if (!r) return '';
  return [reportTypeLabel[r.reportType], periodLabel.value].filter(Boolean).join(' · ');
});

// ---- header ---------------------------------------------------------------
const detailsOpen = ref(false);
const savingHeader = ref(false);

async function saveHeader(input: ReportHeaderInput) {
  if (!report.value) return;
  savingHeader.value = true;
  try {
    const departmentBefore = report.value.departmentId;
    report.value = await expensesApi.update(reportId, { ...input, rowVersion: report.value.rowVersion });
    crmList.value = null;
    // Another department means other approvers (and maybe other rates): refresh the checklist and drop cached rates.
    if (report.value.departmentId !== departmentBefore) {
      rates.value = null;
      ratesDate = null;
      expensesApi.filingReadiness(report.value.departmentId).then((v) => (readiness.value = v)).catch(() => undefined);
    }
    detailsOpen.value = false;
    snack.success('Report details saved.');
  } catch (err) {
    await handleMutationError(err, 'Unable to save the report details.');
  } finally {
    savingHeader.value = false;
  }
}

// ---- lines ----------------------------------------------------------------
const lineDialog = ref(false);
const lineDialogRef = ref<InstanceType<typeof ExpenseLineDialog> | null>(null);
const editingLine = ref<ExpenseLine | null>(null);
const savingLine = ref(false);
const lineErrors = ref<Record<string, string[]> | null>(null);
const busyLineId = ref<number | null>(null);
const removingLine = ref<ExpenseLine | null>(null);

function removeFromDialog(line: ExpenseLine) {
  lineDialog.value = false;
  removingLine.value = line;
}

const lastLineDate = computed(() => {
  const lines = report.value?.lines ?? [];
  return lines.length ? lines[lines.length - 1]?.transactionDate ?? null : report.value?.dateFrom ?? null;
});

function openAddLine() {
  editingLine.value = null;
  lineErrors.value = null;
  lineDialog.value = true;
}

function openEditLine(line: ExpenseLine) {
  editingLine.value = line;
  lineErrors.value = null;
  lineDialog.value = true;
}

// CRM activities for the line editor: the day of the line's date, loaded when the employee opens the
// picker and kept for that day until a line or the report period changes (both change what is claimed).
const crmList = ref<CrmActivityPickList | null>(null);
const crmLoading = ref(false);
const crmError = ref<string | null>(null);

async function loadCrmActivities(date: string) {
  if (crmLoading.value || crmList.value?.date === date) return;
  crmList.value = null;
  crmLoading.value = true;
  crmError.value = null;
  try {
    crmList.value = await expensesApi.crmActivities(reportId, date);
  } catch (err) {
    crmError.value = describeError(err, 'Unable to reach the CRM.');
  } finally {
    crmLoading.value = false;
  }
}

async function saveLine(input: SaveExpenseLineInput) {
  if (!report.value) return;
  savingLine.value = true;
  lineErrors.value = null;
  try {
    if (input.crmActivityIds.length || editingLine.value?.crmActivityIds?.length) crmList.value = null;
    if (editingLine.value) {
      await expensesApi.updateLine(reportId, editingLine.value.id, input);
      snack.success('Expense line updated.');
      offerVehicle(input);
      lineDialog.value = false;
      await load();
    } else {
      await expensesApi.addLine(reportId, input);
      snack.success('Expense line added.');
      offerVehicle(input);
      // Stay open for the next line: reload first so the default date follows the line just added; the dialog then
      // asks whether the next line goes on the next date.
      await load();
      lineDialogRef.value?.reset(input.transactionDate);
    }
  } catch (err) {
    if (err instanceof ApiError && err.status === 400 && err.problem?.errors) {
      lineErrors.value = err.problem.errors;
    }
    await handleMutationError(err, 'Unable to save the expense line.');
  } finally {
    savingLine.value = false;
  }
}

async function confirmRemoveLine() {
  const line = removingLine.value;
  if (!line) return;
  busyLineId.value = line.id;
  try {
    await expensesApi.removeLine(reportId, line.id);
    removingLine.value = null;
    snack.success('Expense line removed.');
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to remove the expense line.');
  } finally {
    busyLineId.value = null;
  }
}

// The R47 prints lines in their saved order, so sorting saves a new order rather than only re-sorting the screen.
const reordering = ref(false);

async function sortLines(sort: LineSort) {
  if (!report.value) return;
  reordering.value = true;
  try {
    await expensesApi.reorderLines(reportId, sortedLineIds(report.value.lines, sort));
    snack.success('Line order saved. The R47 prints in this order.');
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to sort the expense lines.');
  } finally {
    reordering.value = false;
  }
}

// ---- cash advances --------------------------------------------------------
const cashDialog = ref(false);
const cashDialogRef = ref<InstanceType<typeof CashAdvanceDialog> | null>(null);
const editingCash = ref<CashAdvanceLine | null>(null);
const savingCash = ref(false);
const cashErrors = ref<Record<string, string[]> | null>(null);
const busyCashId = ref<number | null>(null);
const removingCash = ref<CashAdvanceLine | null>(null);

function removeCashFromDialog(line: CashAdvanceLine) {
  cashDialog.value = false;
  removingCash.value = line;
}

function openAddCash() {
  editingCash.value = null;
  cashErrors.value = null;
  cashDialog.value = true;
}

function openEditCash(line: CashAdvanceLine) {
  editingCash.value = line;
  cashErrors.value = null;
  cashDialog.value = true;
}

async function saveCash(input: SaveCashAdvanceLineInput) {
  if (!report.value) return;
  savingCash.value = true;
  cashErrors.value = null;
  try {
    if (editingCash.value) {
      await expensesApi.updateCashAdvance(reportId, editingCash.value.id, input);
      snack.success('Cash advance updated.');
      cashDialog.value = false;
      await load();
    } else {
      await expensesApi.addCashAdvance(reportId, input);
      snack.success('Cash advance added.');
      // Stay open for the next advance.
      await load();
      cashDialogRef.value?.reset();
    }
  } catch (err) {
    if (err instanceof ApiError && err.status === 400 && err.problem?.errors) {
      cashErrors.value = err.problem.errors;
    }
    await handleMutationError(err, 'Unable to save the cash advance.');
  } finally {
    savingCash.value = false;
  }
}

async function confirmRemoveCash() {
  const line = removingCash.value;
  if (!line) return;
  busyCashId.value = line.id;
  try {
    await expensesApi.removeCashAdvance(reportId, line.id);
    removingCash.value = null;
    snack.success('Cash advance removed.');
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to remove the cash advance.');
  } finally {
    busyCashId.value = null;
  }
}

// ---- attachments ----------------------------------------------------------
const uploading = ref(false);
const busyAttachmentId = ref<number | null>(null);

// An attendance sheet (R94) or Job Order (R42) whose form code is not in its PDF text waits here for the employee to confirm it.
const formCodeDialog = ref(false);
const formCodeMessage = ref('');
const pendingSheet = ref<{ file: File; note: string; documentType: AttachmentDocumentType } | null>(null);

const UNCONFIRMED_UPLOAD =
  'The connection dropped before ERS answered, and the file is not in Receipts yet. Reload the page in a minute and check Receipts before you upload it again.';

// When no answer reaches the browser (a lost connection, or an nginx timeout page the browser hides from a
// cross-site request), the API may still save the file a few seconds later. Look for it before calling the
// upload failed, so the employee does not upload the same receipt twice.
async function sendAttachment(file: File, documentType: AttachmentDocumentType, formCodeConfirmed = false): Promise<boolean> {
  const before = new Set(report.value?.attachments.map((a) => a.id) ?? []);
  try {
    await expensesApi.upload(reportId, file, documentType, formCodeConfirmed);
    return true;
  } catch (err) {
    if (err instanceof ApiError) throw err;
  }
  for (let check = 0; check < 4; check++) {
    await new Promise((resolve) => setTimeout(resolve, 3000));
    try {
      const list = await expensesApi.attachments(reportId);
      if (list.some((a) => !before.has(a.id) && a.fileName === file.name.trim() && a.sizeBytes === file.size)) {
        return true;
      }
    } catch {
      // Still offline; try again on the next check.
    }
  }
  return false;
}

async function upload(picked: File, documentType: AttachmentDocumentType) {
  uploading.value = true;
  try {
    // Shrink phone photos in the browser before they leave the device; PDFs pass through.
    const { file, originalBytes, compressed } = await compressImage(picked);
    const note = compressed ? ` (${formatBytes(originalBytes)} → ${formatBytes(file.size)})` : '';
    try {
      if (!(await sendAttachment(file, documentType))) {
        snack.error(UNCONFIRMED_UPLOAD);
        await load();
        return;
      }
    } catch (err) {
      const formCodeError = err instanceof ApiError && err.status === 400 ? err.problem?.errors?.formCodeConfirmed?.[0] : undefined;
      if (!formCodeError) throw err;
      formCodeMessage.value = formCodeError;
      pendingSheet.value = { file, note, documentType };
      formCodeDialog.value = true;
      return;
    }
    snack.success(`Uploaded ${file.name}${note}.`);
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to upload the file.');
  } finally {
    uploading.value = false;
  }
}

async function confirmFormCode() {
  const sheet = pendingSheet.value;
  if (!sheet) return;
  uploading.value = true;
  try {
    const saved = await sendAttachment(sheet.file, sheet.documentType, true);
    formCodeDialog.value = false;
    pendingSheet.value = null;
    if (!saved) {
      snack.error(UNCONFIRMED_UPLOAD);
      await load();
      return;
    }
    snack.success(`Uploaded ${sheet.file.name}${sheet.note}.`);
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to upload the file.');
  } finally {
    uploading.value = false;
  }
}

async function removeAttachment(a: Attachment) {
  busyAttachmentId.value = a.id;
  try {
    await expensesApi.removeAttachment(reportId, a.id);
    snack.success('Attachment deleted.');
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to delete the attachment.');
  } finally {
    busyAttachmentId.value = null;
  }
}

// ---- workflow -------------------------------------------------------------
const fileDialog = ref(false);
const reopenDialog = ref(false);
const deleteDialog = ref(false);
const acting = ref(false);

// Finance's credit schedule: the credit day an ER fully approved before the cutoff makes. A notice only.
const creditNotice = computed(() => {
  const week = readiness.value?.nextCredit;
  if (!week) return null;
  const holiday = week.isOverride ? ` (${week.note || 'earlier cutoff this week'})` : '';
  return `Credited ${creditDayText(week.creditDate)} if fully approved by ${cutoffText(week.cutoffAt)}${holiday}`;
});

const checklist = computed<ChecklistItem[]>(() => {
  const r = report.value;
  if (!r) return [];
  const items: ChecklistItem[] = [
    { ok: r.lines.length > 0, text: r.lines.length > 0 ? `${r.lines.length} expense line${r.lines.length === 1 ? '' : 's'} added` : 'Add at least one expense line' },
    { ok: !!r.purpose?.trim() && !!r.dateFrom && !!r.dateTo, text: r.purpose?.trim() && r.dateFrom && r.dateTo ? 'Purpose and period set' : 'Set the purpose and period' },
  ];
  if (usesCashAdvance(r.reportType)) {
    items.push({ ok: r.cashAdvanceTotal > 0, text: r.cashAdvanceTotal > 0 ? 'Cash advance recorded' : 'Add at least one cash advance' });
  }
  if (usesRevolvingFund(r.reportType)) {
    items.push({ ok: r.revolvingFundAmount > 0, text: r.revolvingFundAmount > 0 ? 'Revolving fund amount recorded' : 'Enter the revolving fund amount' });
  }
  if (readiness.value) {
    // Optional: the claimant can sign the printed R47 they send to Finance instead.
    items.push({
      ok: readiness.value.hasSignature,
      optional: true,
      text: readiness.value.hasSignature ? 'Signature on file' : 'No signature on file (optional; sign the printed R47)',
    });
    const routeOk = readiness.value.approverCount > 0 && !readiness.value.routingProblem;
    items.push({
      ok: routeOk,
      text: routeOk
        ? `Approval route: ${readiness.value.approverCount} approver${readiness.value.approverCount === 1 ? '' : 's'}`
        : (readiness.value.routingProblem ?? 'No approval route is configured for you'),
    });
    items.push({
      ok: readiness.value.coolingPeriodElapsed,
      text: readiness.value.coolingPeriodElapsed
        ? 'Cooling period over'
        : `Account cooling period ends ${formatDateTime(readiness.value.coolingPeriodEndsAt)}`,
    });
    // Finance rules: a Sponsorship or Demo line needs its document attached (CategoryDocumentRules).
    for (const doc of readiness.value.requiredDocuments ?? []) {
      if (!r.lines.some((l) => l.category === doc.category)) continue;
      const attached = r.attachments.some((a) => countedDocumentType(a) === doc.documentType);
      items.push({
        ok: attached,
        text: attached ? `${categoryLabel[doc.category]}: ${doc.label} attached` : `${categoryLabel[doc.category]} line: attach the ${doc.label}`,
      });
    }
    if (creditNotice.value) {
      items.push({ ok: true, optional: true, text: creditNotice.value });
    }
  }
  return items;
});
const canFileNow = computed(() => !!report.value?.canFile && checklist.value.every((i) => i.ok || i.optional));

async function fileReport() {
  acting.value = true;
  try {
    const result = await expensesApi.file(reportId);
    fileDialog.value = false;
    snack.success(result.nextApproverName ? `Filed. Awaiting approval by ${result.nextApproverName}.` : 'Report filed for approval.');
    await load();
  } catch (err) {
    await handleMutationError(err, 'Unable to file the report.');
  } finally {
    acting.value = false;
  }
}

async function reopenReport() {
  acting.value = true;
  try {
    report.value = await expensesApi.reopen(reportId);
    reopenDialog.value = false;
    snack.info('Report reopened. Approval will restart when you file it again.');
    void loadLookups();
  } catch (err) {
    await handleMutationError(err, 'Unable to reopen the report.');
  } finally {
    acting.value = false;
  }
}

async function deleteReport() {
  acting.value = true;
  try {
    await expensesApi.remove(reportId);
    snack.success('Report deleted.');
    await router.replace({ name: 'reports' });
  } catch (err) {
    await handleMutationError(err, 'Unable to delete the report.');
  } finally {
    acting.value = false;
  }
}

const fileLabel = computed(() => (report.value?.status === 'Returned' ? 'Re-file report' : 'File report'));
</script>

<template>
  <AuthenticatedLayout :crumbs="crumbs">
    <!-- Desktop / tablet header actions -->
    <template #actions>
      <template v-if="report">
        <v-btn class="press" variant="text" prepend-icon="mdi-printer-outline" :to="{ name: 'report-pdf', params: { id: report.id } }">R47 PDF</v-btn>
        <v-btn v-if="report.canDelete" class="press" variant="text" color="error" @click="deleteDialog = true">Delete</v-btn>
        <AppTestDeleteButton
          v-if="isAdmin"
          text
          kind="reports"
          :id="report.id"
          :label="`the report ${report.referenceNo ?? '(draft)'}`"
          @deleted="router.replace({ name: 'reports' })"
        />
        <v-btn v-if="report.canReopen" class="press" variant="outlined" color="warning" prepend-icon="mdi-lock-open-variant-outline" @click="reopenDialog = true">Reopen</v-btn>
        <v-btn v-if="report.canFile" class="press" color="primary" variant="flat" prepend-icon="mdi-send-outline" :disabled="!canFileNow" @click="fileDialog = true">{{ fileLabel }}</v-btn>
      </template>
    </template>

    <!-- Phone header -->
    <template #title-mobile>
      <div v-if="report" class="text-body-1 font-weight-medium text-truncate" :class="{ mono: !!report.referenceNo }">{{ report.referenceNo || 'Expense report' }}</div>
      <div v-if="report" class="text-caption text-medium-emphasis text-truncate">{{ periodLabel || subtitle }}</div>
    </template>
    <template #actions-mobile>
      <template v-if="report">
        <ReportStatusChip :status="report.status" class="mr-1" />
        <!-- The R47 is one tap away; Reopen sits in the read-only banner that explains it; only Delete stays in a menu. -->
        <v-btn class="press" icon="mdi-printer-outline" variant="text" aria-label="R47 PDF" :to="{ name: 'report-pdf', params: { id: report.id } }" />
        <v-menu v-if="report.canDelete" location="bottom end" :offset="6">
          <template #activator="{ props: menu }">
            <v-btn v-bind="menu" class="press" icon="mdi-dots-vertical" variant="text" aria-label="More actions" />
          </template>
          <v-list density="compact" class="py-1" min-width="200">
            <v-list-item prepend-icon="mdi-delete-outline" title="Delete report" base-color="error" @click="deleteDialog = true" />
          </v-list>
        </v-menu>
      </template>
    </template>

    <!-- Phone sticky actions -->
    <template v-if="report && (report.canEdit || report.canFile)" #bottom>
      <v-btn class="press" variant="outlined" prepend-icon="mdi-plus" :disabled="!report.canEdit" @click="openAddLine">Add line</v-btn>
      <v-btn class="press" color="primary" variant="flat" prepend-icon="mdi-send-outline" :disabled="!canFileNow" @click="fileDialog = true">{{ fileLabel }}</v-btn>
    </template>

    <v-progress-linear v-if="loading && !report" indeterminate color="primary" class="mb-4" />
    <v-alert v-else-if="loadError" type="error">{{ loadError }}</v-alert>

    <div v-else-if="report" class="editor" :class="{ 'editor--wide': lgAndUp }">
      <!-- Main column -->
      <div class="editor__main">
        <div v-if="!compact" class="title-row">
          <h1 class="page-title">Expense report</h1>
          <ReportStatusChip :status="report.status" />
          <span class="text-body-2 text-medium-emphasis">
            {{ subtitle }}<span v-if="report.filedAt"> · filed {{ formatDateTime(report.filedAt) }}</span>
          </span>
        </div>

        <v-alert v-if="report.status === 'Returned'" type="error" icon="mdi-undo-variant">
          <div class="font-weight-medium">Returned by your approver</div>
          <div class="text-body-2" style="white-space: pre-line">{{ report.cancelNote || 'No reason was given.' }}</div>
          <div class="text-caption mt-1">Correct the report and re-file it. Approval restarts from the first approver.</div>
        </v-alert>
        <v-alert v-else-if="report.status === 'Rejected'" type="error" icon="mdi-close-octagon-outline">
          <div class="font-weight-medium">Rejected by your approver</div>
          <div class="text-body-2" style="white-space: pre-line">{{ report.cancelNote || 'No reason was given.' }}</div>
          <div class="text-caption mt-1">A rejected report is final and cannot be re-filed.</div>
        </v-alert>
        <v-alert v-else-if="!report.canEdit && report.canReopen" type="info" density="compact">
          This report is awaiting approval and is read-only. No approver has acted yet, so you can still reopen it to make changes.
          <div v-if="compact" class="mt-2">
            <v-btn class="press" size="small" variant="flat" color="primary" prepend-icon="mdi-lock-open-variant-outline" @click="reopenDialog = true">Reopen to edit</v-btn>
          </div>
        </v-alert>
        <v-alert v-else-if="report.status === 'ForApproval'" type="info" density="compact">
          An approver has already acted, so the amounts are locked. Ask your approver to return the report if something must change.
        </v-alert>
        <template v-for="line in report.lines.filter((l) => l.adjustment)" :key="`adj-${line.id}`">
          <v-alert type="warning" variant="tonal" density="compact" icon="mdi-arrow-down-bold-circle-outline">
            {{ line.particulars }}: lowered from {{ formatMoney(line.adjustment!.originalTotal) }} to {{ formatMoney(line.totalAmount) }}<span v-if="line.adjustment!.adjustedByName"> by {{ line.adjustment!.adjustedByName }}</span><span v-if="line.adjustment!.reason"> ({{ line.adjustment!.reason }})</span>.
          </v-alert>
        </template>

        <!-- Totals move above the document when there is no side column -->
        <ReportTotalsCard v-if="!lgAndUp" :total="report.totalAmount" :cash-advance="report.cashAdvanceTotal" :variant="compact ? 'card' : 'strip'" />

        <ReportDetailsCard
          v-model:open="detailsOpen"
          class="editor__details"
          :report="report"
          :editable="report.canEdit"
          :departments="readiness?.departments ?? []"
          :can-send-vismin-copy="readiness?.canSendVisminCopy ?? false"
          :saving="savingHeader"
          @save="saveHeader"
        />

        <CashAdvancesCard
          v-if="usesCashAdvance(report.reportType)"
          class="editor__details"
          :lines="report.cashAdvances"
          :editable="report.canEdit"
          :busy-id="busyCashId"
          @add="openAddCash"
          @edit="openEditCash"
          @remove="removingCash = $event"
        />

        <v-card class="editor__lines">
          <div class="card-h">
            <div class="d-flex align-baseline ga-3 flex-wrap">
              <span class="card-t">Expense lines</span>
              <span class="card-meta">{{ report.lines.length }} line{{ report.lines.length === 1 ? '' : 's' }}<span class="d-none d-md-inline"> · in the order the R47 prints them</span></span>
            </div>
            <div class="d-flex align-center ga-2">
              <v-menu v-if="report.canEdit && report.lines.length > 1" location="bottom end">
                <template #activator="{ props: menuProps }">
                  <v-btn v-bind="menuProps" class="press" size="small" variant="text" prepend-icon="mdi-sort" :loading="reordering">Sort</v-btn>
                </template>
                <v-list density="compact">
                  <v-list-subheader>Sort the R47 by</v-list-subheader>
                  <v-list-item v-for="o in lineSortOptions" :key="o.value" :title="o.label" @click="sortLines(o.value)" />
                </v-list>
              </v-menu>
              <v-btn v-if="report.canEdit && report.lines.length && !compact" class="press" size="small" variant="outlined" prepend-icon="mdi-plus" @click="openAddLine">Add line</v-btn>
              <span v-else-if="compact" class="mono card-t">{{ formatMoney(report.totalAmount) }}</span>
            </div>
          </div>
          <ExpenseLinesTable :lines="report.lines" :editable="report.canEdit" :busy-line-id="busyLineId" @add="openAddLine" @edit="openEditLine" @remove="removingLine = $event" />
        </v-card>

        <!-- Below-the-document cards on tablet / small desktop -->
        <div v-if="!lgAndUp" class="editor__two-up editor__after">
          <FilingChecklist v-if="report.canFile" :items="checklist" :approver-names="readiness?.approverNames ?? []" />
          <ApprovalTimeline :steps="report.approvalSteps" :status="report.status" :cycle="report.currentCycle" />
          <FinanceSummaryCard v-if="report.finance" :finance="report.finance" :credit-date="report.creditDate" />
          <VerificationCard v-if="report.verification?.requests.length" :panel="report.verification" />
          <AttachmentsPanel
            class="editor__span editor__receipts"
            :report-id="report.id"
            :attachments="report.attachments"
            :editable="report.canEdit"
            :uploading="uploading"
            :busy-id="busyAttachmentId"
            @upload="upload"
            @remove="removeAttachment"
          />
        </div>
      </div>

      <!-- Side column (desktop) -->
      <aside v-if="lgAndUp" class="editor__side">
        <ReportTotalsCard :total="report.totalAmount" :cash-advance="report.cashAdvanceTotal" />
        <FilingChecklist v-if="report.canFile" :items="checklist" :approver-names="readiness?.approverNames ?? []" />
        <ApprovalTimeline :steps="report.approvalSteps" :status="report.status" :cycle="report.currentCycle" />
        <FinanceSummaryCard v-if="report.finance" :finance="report.finance" :credit-date="report.creditDate" />
        <VerificationCard v-if="report.verification?.requests.length" :panel="report.verification" />
        <AttachmentsPanel
          :report-id="report.id"
          :attachments="report.attachments"
          :editable="report.canEdit"
          :uploading="uploading"
          :busy-id="busyAttachmentId"
          @upload="upload"
          @remove="removeAttachment"
        />
      </aside>

      <ExpenseLineDialog
        ref="lineDialogRef"
        v-model="lineDialog"
        :line="editingLine"
        :default-date="lastLineDate"
        :work-with-options="workWith"
        :rates="rates"
        :fare-modes="fareModes"
        :toll-gates="tollGates"
        :toll-rates="tollRates"
        :saving="savingLine"
        :errors="lineErrors"
        :crm-available="!!readiness?.crmActivitiesAvailable"
        :unavailable-categories="readiness?.unavailableCategories ?? []"
        :required-documents="readiness?.requiredDocuments ?? []"
        :work-with-notice="readiness?.workWithNotice ?? null"
        :fleet-card-gas-reasons="readiness?.fleetCardGasReasons ?? null"
        :fleet-card-other-reason-allowed="readiness?.fleetCardOtherReasonAllowed ?? false"
        :attached-document-types="report?.attachments.map(countedDocumentType) ?? []"
        :uploading-document="uploading"
        :saved-vehicle="savedVehicle"
        @upload-document="upload"
        @remove="removeFromDialog"
        :crm-list="crmList"
        :crm-loading="crmLoading"
        :crm-error="crmError"
        :period-from="report?.dateFrom ?? null"
        :period-to="report?.dateTo ?? null"
        @save="saveLine"
        @date-change="onLineDateChange"
        @crm-load="loadCrmActivities"
      />

      <CashAdvanceDialog
        ref="cashDialogRef"
        v-model="cashDialog"
        :line="editingCash"
        :saving="savingCash"
        :errors="cashErrors"
        @save="saveCash"
        @remove="removeCashFromDialog"
      />

      <AppConfirmDialog
        :model-value="vehicleOffer !== null"
        title="Save your vehicle?"
        :message="vehicleOfferMessage"
        confirm-text="Save to my details"
        :loading="savingVehicle"
        @update:model-value="closeVehicleOffer"
        @confirm="saveVehicle"
      />

      <AppConfirmDialog
        :model-value="removingCash !== null"
        title="Remove cash advance?"
        :message="removingCash ? `The ${formatMoney(removingCash.amount)} advance${removingCash.referenceNo ? ` (${removingCash.referenceNo})` : ''} will be removed from this report.` : ''"
        confirm-text="Remove"
        confirm-color="error"
        :loading="busyCashId !== null"
        @update:model-value="(v: boolean) => !v && (removingCash = null)"
        @confirm="confirmRemoveCash"
      />

      <AppConfirmDialog
        :model-value="removingLine !== null"
        title="Remove expense line?"
        :message="removingLine ? `“${removingLine.particulars}” (${formatMoney(removingLine.totalAmount)}) will be removed from this report.` : ''"
        confirm-text="Remove"
        confirm-color="error"
        :loading="busyLineId !== null"
        @update:model-value="(v: boolean) => !v && (removingLine = null)"
        @confirm="confirmRemoveLine"
      />

      <AppConfirmDialog
        v-model="fileDialog"
        :title="report.status === 'Returned' ? 'Re-file this expense report?' : 'File this expense report?'"
        :message="`Total ${formatMoney(report.totalAmount)} across ${report.lines.length} line(s).\n\nYou cannot update the expenses once you file. The report goes to ${readiness?.approverNames[0] ?? 'your first approver'} for approval.`"
        :confirm-text="report.status === 'Returned' ? 'Re-file' : 'File report'"
        :loading="acting"
        @confirm="fileReport"
      >
        <v-alert
          v-if="readiness?.nextCredit"
          :type="readiness.nextCredit.isOverride ? 'warning' : 'info'"
          variant="tonal"
          border="start"
          prominent
          :title="`Credited ${creditDayText(readiness.nextCredit.creditDate)} if approved in time`"
        >
          Finance credits ERs that are fully approved by <strong>{{ cutoffText(readiness.nextCredit.cutoffAt) }}</strong>; later approvals go into
          the next week.
          <template v-if="readiness.nextCredit.isOverride"> {{ readiness.nextCredit.note || 'Earlier cutoff this week.' }}</template>
        </v-alert>
      </AppConfirmDialog>

      <AppConfirmDialog
        v-model="reopenDialog"
        title="Reopen this report for editing?"
        message="The report goes back to draft so you can change it. Approval starts again from the first approver when you re-file it."
        confirm-text="Reopen"
        confirm-color="warning"
        :loading="acting"
        @confirm="reopenReport"
      />

      <AppConfirmDialog
        v-model="formCodeDialog"
        :title="pendingSheet?.documentType === 'JobOrder' ? 'Is this the Job Order?' : 'Is this the attendance sheet?'"
        :message="`${formCodeMessage}\n\nPhotos and scans cannot be searched. Upload it only if it is the form; Finance checks it against the original.`"
        confirm-text="Yes, it is the form"
        :loading="uploading"
        @confirm="confirmFormCode"
      />

      <AppConfirmDialog
        v-model="deleteDialog"
        title="Delete this report?"
        message="The report, its expense lines and attachments will be deleted. This cannot be undone."
        confirm-text="Delete"
        confirm-color="error"
        :loading="acting"
        @confirm="deleteReport"
      />
    </div>
  </AuthenticatedLayout>
</template>

<style scoped>
.editor {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 32px;
  align-items: start;
}
.editor--wide {
  grid-template-columns: minmax(0, 1fr) 340px;
}
.editor__main,
.editor__side {
  display: flex;
  flex-direction: column;
  gap: 20px;
  min-width: 0;
}
.editor__side {
  gap: 16px;
  position: sticky;
  top: calc(var(--shell-header) + 28px);
  /* Taller than a short window, the panel scrolls on its own so Receipts stays reachable. */
  max-height: calc(100vh - var(--shell-header) - 48px);
  overflow-y: auto;
  overscroll-behavior: contain;
}
.editor__side > * {
  flex-shrink: 0;
}
.title-row {
  display: flex;
  align-items: baseline;
  gap: 14px;
  flex-wrap: wrap;
}
.editor__two-up {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}
.editor__span {
  grid-column: span 2;
}
@media (max-width: 959.98px) {
  .editor__main {
    gap: 14px;
  }
  .editor__two-up {
    grid-template-columns: 1fr;
    gap: 14px;
  }
  .editor__span {
    grid-column: span 1;
  }
  /* Phone: the lines come straight after the total, then receipts; the header details fold below them. */
  .editor__lines {
    order: 1;
  }
  .editor__details {
    order: 2;
  }
  .editor__after {
    order: 3;
  }
  .editor__receipts {
    order: -1;
  }
}
</style>
