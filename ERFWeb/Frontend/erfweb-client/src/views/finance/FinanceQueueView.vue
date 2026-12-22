<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import { useSnackbar } from '@/shared/composables/useSnackbar';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import AppEmptyState from '@/shared/ui/AppEmptyState.vue';
import AppExportButton from '@/shared/ui/AppExportButton.vue';
import { formatDateTime, formatMoney } from '@/shared/format';
import { saveFile, type ExportFormat } from '@/shared/download';
import { financeStatusLabel, financeStatusTone } from '@/features/expenses/labels';
import type { FinanceStatus, PagedResult } from '@/features/expenses/types';
import { financeApi } from '@/features/finance/api';
import FinanceQueueActions from '@/features/finance/components/FinanceQueueActions.vue';
import type { FinanceAging, FinanceQueueItem } from '@/features/finance/types';
import { creditDayText } from '@/shared/creditSchedule';

// The physical-receipt queue: approved reports wait here until Finance confirms the receipts and
// clears them for payment (FinanceQueueActions).
const router = useRouter();
const snack = useSnackbar();
const { compact } = useLayoutMode();

const page = ref(1);
const pageSize = 20;
const status = ref<FinanceStatus | null>(null);
const showCleared = ref(false);
const search = ref<string | null>(''); // A clearable field sets null.
const loading = ref(true);
const error = ref<string | null>(null);
const result = ref<PagedResult<FinanceQueueItem> | null>(null);

const statusOptions = (Object.keys(financeStatusLabel) as FinanceStatus[]).map((value) => ({ value, title: financeStatusLabel[value] }));

let searchTimer: ReturnType<typeof setTimeout> | undefined;

async function load() {
  loading.value = true;
  error.value = null;
  try {
    void loadAging();
    result.value = await financeApi.queue({
      page: page.value,
      pageSize,
      status: status.value ?? undefined,
      search: (search.value ?? '').trim() || undefined,
      openOnly: !showCleared.value && status.value !== 'ClearedForPayment',
    });
  } catch (err) {
    error.value = 'Unable to load the Finance queue.';
    snack.fromError(err, error.value);
  } finally {
    loading.value = false;
  }
}

// ---- aging and exports ------------------------------------------------------------
// The aging covers every open report regardless of the filters below; it refreshes with the queue.
const aging = ref<FinanceAging | null>(null);
const agingError = ref(false);
const exportingQueue = ref(false);
const exportingAging = ref(false);

async function loadAging() {
  try {
    aging.value = await financeApi.aging();
    agingError.value = false;
  } catch {
    // The queue stays usable without the aging; the card says it could not load.
    agingError.value = true;
  }
}

async function exportQueue() {
  exportingQueue.value = true;
  try {
    const file = await financeApi.exportQueue({
      status: status.value ?? undefined,
      search: (search.value ?? '').trim() || undefined,
      openOnly: !showCleared.value && status.value !== 'ClearedForPayment',
    });
    saveFile(file.blob, file.fileName);
  } catch (err) {
    snack.fromError(err, 'Unable to export the queue.');
  } finally {
    exportingQueue.value = false;
  }
}

async function exportAging(format: ExportFormat) {
  exportingAging.value = true;
  try {
    const file = await financeApi.exportAging(format);
    saveFile(file.blob, file.fileName);
  } catch (err) {
    snack.fromError(err, 'Unable to export the aging.');
  } finally {
    exportingAging.value = false;
  }
}

onMounted(() => {
  void load();
  void loadAging();
});
watch(page, load);
watch([status, showCleared], () => {
  page.value = 1;
  void load();
});
watch(search, () => {
  clearTimeout(searchTimer);
  searchTimer = setTimeout(() => {
    page.value = 1;
    void load();
  }, 250);
});

function open(item: FinanceQueueItem) {
  router.push({ name: 'report-review', params: { id: item.reportId }, query: { from: 'finance' } });
}

// Only one row acts at a time; the busy row is dimmed.
const busyId = ref<string | null>(null);
</script>

<template>
  <AuthenticatedLayout :crumbs="[{ title: 'Finance queue' }]">
    <div v-if="!compact" class="d-flex align-baseline ga-3 flex-wrap mb-5">
      <h1 class="page-title">Finance queue</h1>
      <span class="text-body-2 text-medium-emphasis">Approved reports waiting for their original receipts. Confirm the receipts, then clear the report for payment.</span>
    </div>

    <v-card class="mb-4">
      <div class="aging__head">
        <div>
          <div class="text-subtitle-1 font-weight-medium">Aging</div>
          <div class="text-caption text-medium-emphasis">Open reports by days since final approval</div>
        </div>
        <v-spacer />
        <AppExportButton label="Export aging" :formats="['Csv', 'Pdf']" :loading="exportingAging" :disabled="!aging" @export="exportAging" />
      </div>
      <div v-if="aging" class="aging">
        <div v-for="b in aging.buckets" :key="b.bucket" class="aging__tile" :class="{ 'aging__tile--late': b.count > 0 && (b.bucket === 'Days31To60' || b.bucket === 'Over60Days') }">
          <div class="aging__label">{{ b.label }}</div>
          <div class="aging__count">{{ b.count }}</div>
          <div class="aging__amt mono">{{ formatMoney(b.amount) }}</div>
        </div>
        <div class="aging__tile aging__tile--total">
          <div class="aging__label">Open</div>
          <div class="aging__count">{{ aging.count }}</div>
          <div class="aging__amt mono">{{ formatMoney(aging.amount) }}</div>
        </div>
      </div>
      <div v-else-if="agingError" class="text-body-2 text-medium-emphasis px-4 pb-4">The aging could not be loaded.</div>
      <v-progress-linear v-else indeterminate color="primary" height="2" />
    </v-card>

    <v-card>
      <div class="filters">
        <v-text-field
          v-model="search"
          density="compact"
          hide-details
          clearable
          prepend-inner-icon="mdi-magnify"
          placeholder="Search employee, purpose or reference no."
          class="filters__search"
        />
        <v-select v-model="status" :items="statusOptions" density="compact" hide-details clearable label="Receipts" class="filters__status" />
        <v-switch v-model="showCleared" density="compact" hide-details color="primary" label="Include cleared" class="flex-grow-0" />
        <v-spacer class="d-none d-sm-block" />
        <span v-if="result" class="card-meta d-none d-sm-inline">{{ result.total }} report{{ result.total === 1 ? '' : 's' }}</span>
        <AppExportButton label="Export CSV" :loading="exportingQueue" :disabled="!result || result.total === 0" @export="exportQueue" />
      </div>
      <v-divider />

      <v-progress-linear v-if="loading" indeterminate color="primary" height="2" />

      <v-alert v-if="error && !loading" type="error" class="ma-4">
        {{ error }}
        <template #append><v-btn class="press" size="small" variant="text" @click="load">Retry</v-btn></template>
      </v-alert>

      <AppEmptyState
        v-else-if="result && result.items.length === 0 && !loading"
        icon="mdi-receipt-text-check-outline"
        :title="search || status ? 'No reports match your filters' : 'The queue is clear'"
        :hint="search || status ? 'Try clearing the search or status filter.' : 'Reports appear here once they are fully approved.'"
      />

      <div v-else-if="result" class="items">
        <div v-for="(item, i) in result.items" :key="item.reportId" class="item stagger-in" :class="{ 'item--busy': busyId === item.reportId }" :style="{ '--i': Math.min(i, 10) }">
          <button type="button" class="item__main press" @click="open(item)">
            <div class="item__top">
              <span class="mono item__ref">{{ item.referenceNo }}</span>
              <span class="pill" :class="financeStatusTone[item.status]">{{ financeStatusLabel[item.status] }}</span>
              <span v-if="item.needsQuery" class="pill pill--error">Not verified: query Level 2</span>
              <span v-else-if="item.openVerifications" class="pill pill--warning">Under verification</span>
              <span v-if="item.creditDate" class="pill pill--neutral" title="Credit day from the credit schedule, set at full approval">
                Credit {{ creditDayText(item.creditDate) }}
              </span>
              <span v-else-if="item.filedLate" class="pill pill--warning" title="Filed after the old weekly processing cutoff">Late</span>
              <span v-if="item.isOwnReport" class="pill pill--neutral">Your report</span>
            </div>
            <div class="item__who">
              {{ item.employeeName }}<span v-if="item.departmentName" class="text-medium-emphasis"> · {{ item.departmentName }}</span>
            </div>
            <div class="item__meta">
              Approved {{ formatDateTime(item.approvedAt) }} · {{ item.daysSinceApproval }} day{{ item.daysSinceApproval === 1 ? '' : 's' }} ago ·
              {{ item.attachmentCount }} attachment{{ item.attachmentCount === 1 ? '' : 's' }}
              <span v-if="item.followUpCount"> · {{ item.followUpCount }} follow-up{{ item.followUpCount === 1 ? '' : 's' }}, last {{ formatDateTime(item.lastFollowUpAt) }}</span>
            </div>
            <div v-if="item.remarks" class="item__remarks">{{ item.remarks }}</div>
            <div v-if="item.receivedAt || item.clearedAt" class="item__meta">
              <span v-if="item.receivedAt">Received by {{ item.receivedByName }} {{ formatDateTime(item.receivedAt) }}</span>
              <span v-if="item.clearedAt"> · Cleared by {{ item.clearedByName }} {{ formatDateTime(item.clearedAt) }}</span>
            </div>
          </button>
          <div class="item__side">
            <span class="mono item__amt">{{ formatMoney(item.totalAmount) }}</span>
            <FinanceQueueActions
              v-if="!item.isOwnReport"
              :item="item"
              :disabled="busyId !== null && busyId !== item.reportId"
              @busy="(b: boolean) => (busyId = b ? item.reportId : null)"
              @changed="load"
            />
          </div>
        </div>
      </div>

      <div v-if="result && result.totalPages > 1" class="d-flex justify-center py-2">
        <v-pagination v-model="page" :length="result.totalPages" density="comfortable" :total-visible="compact ? 5 : 7" />
      </div>
    </v-card>

  </AuthenticatedLayout>
</template>

<style scoped>
.aging__head {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 16px;
}
.aging {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(120px, 1fr));
  gap: 8px;
  padding: 0 16px 16px;
}
.aging__tile {
  border: 1px solid var(--line);
  border-radius: 8px;
  padding: 8px 12px;
}
.aging__tile--late .aging__count {
  color: rgb(var(--v-theme-error));
}
.aging__tile--total {
  background: rgba(var(--v-theme-on-surface), 0.04);
}
.aging__label {
  font-size: 12px;
  color: var(--ink-3);
}
.aging__count {
  font-size: 20px;
  font-weight: 600;
  line-height: 1.3;
}
.aging__amt {
  font-size: 12px;
}
.filters {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px;
  padding: 12px;
}
.filters__search {
  flex: 1 1 240px;
  max-width: 360px;
}
.filters__status {
  flex: 0 1 220px;
  min-width: 180px;
}
@media (max-width: 959.98px) {
  .filters__search,
  .filters__status {
    flex: 1 1 100%;
    max-width: none;
  }
}
.items {
  display: flex;
  flex-direction: column;
}
.item {
  display: flex;
  gap: 16px;
  padding: 14px 16px;
  border-bottom: 1px solid var(--line);
  transition: opacity var(--dur-fast) var(--ease-out);
}
.item:last-child {
  border-bottom: 0;
}
.item--busy {
  opacity: 0.6;
}
.item__main {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 3px;
  border: 0;
  background: none;
  font: inherit;
  color: inherit;
  text-align: left;
  cursor: pointer;
  padding: 0;
}
.item__main:focus-visible {
  outline: 2px solid var(--navy);
  outline-offset: 2px;
}
.item__top {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.item__ref {
  font-size: 13px;
  font-weight: 500;
}
.item__who {
  font-size: 14px;
}
.item__meta {
  font-size: 12px;
  color: var(--ink-3);
}
.item__remarks {
  font-size: 13px;
  white-space: pre-line;
}
.item__side {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 8px;
}
.item__amt {
  font-size: 14px;
  font-weight: 500;
  white-space: nowrap;
}
@media (max-width: 959.98px) {
  .item {
    flex-direction: column;
    gap: 10px;
  }
  .item__side {
    flex-direction: row;
    justify-content: space-between;
    align-items: center;
  }
}
</style>
