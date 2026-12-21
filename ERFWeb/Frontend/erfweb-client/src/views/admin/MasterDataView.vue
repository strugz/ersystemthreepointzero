<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import type { Ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useLayoutMode } from '@/shared/composables/useLayoutMode';
import AuthenticatedLayout from '@/layouts/AuthenticatedLayout.vue';
import AppEmptyState from '@/shared/ui/AppEmptyState.vue';
import { useSnackbar } from '@/shared/composables/useSnackbar';
import { ApiError } from '@/shared/api/client';
import { formatMoney } from '@/shared/format';
import { adminApi } from '@/features/admin/api';
import MasterDataTable from '@/features/admin/components/MasterDataTable.vue';
import type { Draft, MasterDataColumn, MasterDataField } from '@/features/admin/components/MasterDataTable.vue';
import type { CostCenter, Currency, Department, DocumentType, ExpenseCategoryInfo, FareMode, JobGrade, Site, TollGate, TollRate } from '@/features/admin/types';

const route = useRoute();
const router = useRouter();
const snack = useSnackbar();
const { compact } = useLayoutMode();

type Tab = 'departments' | 'cost-centers' | 'currencies' | 'sites' | 'job-grades' | 'fare-modes' | 'toll-gates' | 'toll-rates' | 'document-types' | 'categories';
const tabs: { value: Tab; title: string; icon: string }[] = [
  { value: 'departments', title: 'Departments', icon: 'mdi-office-building-outline' },
  { value: 'cost-centers', title: 'Cost centers', icon: 'mdi-sitemap-outline' },
  { value: 'currencies', title: 'Currencies', icon: 'mdi-currency-usd' },
  { value: 'sites', title: 'Sites', icon: 'mdi-map-marker-outline' },
  { value: 'job-grades', title: 'Job grades', icon: 'mdi-badge-account-horizontal-outline' },
  { value: 'fare-modes', title: 'Fare modes', icon: 'mdi-taxi' },
  { value: 'toll-gates', title: 'Toll gates', icon: 'mdi-highway' },
  { value: 'toll-rates', title: 'Toll rates', icon: 'mdi-cash-multiple' },
  { value: 'document-types', title: 'Document types', icon: 'mdi-file-document-multiple-outline' },
  { value: 'categories', title: 'Expense categories', icon: 'mdi-shape-outline' },
];
const isTab = (v: unknown): v is Tab => tabs.some((t) => t.value === v);
const tab = ref<Tab>(isTab(route.query.tab) ? route.query.tab : 'departments');
watch(tab, (t) => router.replace({ query: { ...route.query, tab: t } }));

/** One loader per entity, each with its own loading / error / saving state. */
function useEntity<T>(fetch: () => Promise<T[]>) {
  const items = ref<T[]>([]) as Ref<T[]>;
  const loading = ref(false);
  const loaded = ref(false);
  const error = ref<string | null>(null);
  const saving = ref(false);
  const errors = ref<Record<string, string[]> | null>(null);
  async function load() {
    loading.value = true;
    error.value = null;
    try {
      items.value = await fetch();
      loaded.value = true;
    } catch (err) {
      error.value = 'Unable to load this list.';
      snack.fromError(err, error.value);
    } finally {
      loading.value = false;
    }
  }
  return { items, loading, loaded, error, saving, errors, load };
}

const departments = useEntity<Department>(() => adminApi.departments());
const costCenters = useEntity<CostCenter>(() => adminApi.costCenters());
const currencies = useEntity<Currency>(() => adminApi.currencies());
const sites = useEntity<Site>(() => adminApi.sites());
const jobGrades = useEntity<JobGrade>(() => adminApi.jobGrades());
const fareModes = useEntity<FareMode>(() => adminApi.fareModes());
const tollGates = useEntity<TollGate>(() => adminApi.tollGates());
const tollRates = useEntity<TollRate>(() => adminApi.tollRates());
const documentTypes = useEntity<DocumentType>(() => adminApi.documentTypes());
const categories = useEntity<ExpenseCategoryInfo>(() => adminApi.expenseCategories());

const entityFor = {
  departments,
  'cost-centers': costCenters,
  currencies,
  sites,
  'job-grades': jobGrades,
  'fare-modes': fareModes,
  'toll-gates': tollGates,
  'toll-rates': tollRates,
  'document-types': documentTypes,
  categories,
} as const;

// Load lazily on first visit of each tab; departments are also needed for the cost-center form.
watch(
  tab,
  (t) => {
    const e = entityFor[t];
    if (!e.loaded.value && !e.loading.value) void e.load();
    if (t === 'cost-centers' && !departments.loaded.value && !departments.loading.value) void departments.load();
  },
  { immediate: true },
);

/**
 * Save helper shared by the four editable entities: runs create or update, replaces the row in place,
 * closes the dialog and maps server field errors. A 409 reloads the whole list.
 */
async function runSave<T>(
  entity: ReturnType<typeof useEntity<T>>,
  table: { close: () => void } | null,
  existing: T | null,
  action: () => Promise<T>,
  sameRow: (a: T, b: T) => boolean,
  what: string,
) {
  entity.saving.value = true;
  entity.errors.value = null;
  try {
    const saved = await action();
    if (existing) {
      entity.items.value = entity.items.value.map((i) => (sameRow(i, existing) ? saved : i));
    } else {
      entity.items.value = [...entity.items.value, saved];
    }
    table?.close();
    snack.success(`${what} ${existing ? 'updated' : 'added'}.`);
  } catch (err) {
    snack.fromError(err, `Unable to save the ${what.toLowerCase()}.`);
    if (err instanceof ApiError) {
      if (err.status === 409) await entity.load();
      if (err.problem?.errors) entity.errors.value = err.problem.errors;
    }
  } finally {
    entity.saving.value = false;
  }
}

const str = (d: Draft, k: string) => String(d[k] ?? '');
const strOrNull = (d: Draft, k: string) => str(d, k) || null;
const bool = (d: Draft, k: string) => d[k] === true;
const num = (d: Draft, k: string): number | null => (d[k] === null || d[k] === '' ? null : Number(d[k]));

// ---- departments ------------------------------------------------------------
const departmentsTable = ref<{ close: () => void } | null>(null);
const departmentColumns: MasterDataColumn<Department>[] = [
  { key: 'code', label: 'Code', mono: true },
  { key: 'name', label: 'Name' },
  { key: 'reviewedBy', label: 'Reviewed by (R47)', hideOnPhone: true, render: (d) => d.reviewedBy || 'Rules default' },
];
const departmentFields: MasterDataField[] = [
  { key: 'code', label: 'Code', type: 'text', maxlength: 20, upper: true },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 100 },
  {
    key: 'reviewedBy',
    label: 'Reviewed by (R47)',
    type: 'text',
    maxlength: 60,
    hint: "Printed in REVIEWED BY for this department's employees unless an employee has their own; leave blank to use the default on the Rules page",
  },
  { key: 'isActive', label: 'Active', type: 'switch' },
];
const departmentDraft = (d: Department): Draft => ({ code: d.code ?? '', name: d.name, reviewedBy: d.reviewedBy ?? '', isActive: d.isActive });
function saveDepartment(draft: Draft, existing: Department | null) {
  const input = { code: strOrNull(draft, 'code'), name: str(draft, 'name'), reviewedBy: str(draft, 'reviewedBy').trim(), isActive: bool(draft, 'isActive') };
  void runSave(
    departments,
    departmentsTable.value,
    existing,
    () => (existing ? adminApi.updateDepartment(existing.id, { ...input, rowVersion: existing.rowVersion }) : adminApi.createDepartment(input)),
    (a, b) => a.id === b.id,
    'Department',
  );
}

// ---- cost centers -----------------------------------------------------------
// A cost center is one department's, with one overall budget per calendar year. The dialog sets
// the current year's only; earlier years stay saved and are read on the Budgets page.
const thisYear = new Date().getFullYear();
const budgetKey = `budget${thisYear}`; // matches the API's error key for this year's budget
// `?.`: an API deployed before budgets sends none; the list still shows.
const currentBudget = (c: CostCenter) => c.budgets?.find((b) => b.year === thisYear)?.amount ?? null;
const costCentersTable = ref<{ close: () => void } | null>(null);
const costCenterColumns: MasterDataColumn<CostCenter>[] = [
  { key: 'code', label: 'Code', mono: true },
  { key: 'name', label: 'Name' },
  { key: 'departmentName', label: 'Department', hideOnPhone: true },
  {
    key: 'budget',
    label: `Budget ${thisYear}`,
    mono: true,
    render: (c) => {
      const amount = currentBudget(c);
      return amount === null ? 'Not set' : formatMoney(amount);
    },
  },
  {
    // Read-only: the dialog sets only the current year, so earlier budgets are shown here (newest first).
    key: 'earlierBudgets',
    label: 'Earlier budgets',
    hideOnPhone: true,
    render: (c) =>
      (c.budgets ?? [])
        .filter((b) => b.year < thisYear)
        .map((b) => `${b.year}: ${formatMoney(b.amount)}`)
        .join(' · ') || '—',
  },
];
const costCenterFields = computed<MasterDataField[]>(() => [
  { key: 'code', label: 'Code', type: 'text', required: true, maxlength: 20, upper: true },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 100 },
  {
    key: 'departmentId',
    label: 'Department',
    type: 'select',
    required: true,
    items: departments.items.value.filter((d) => d.isActive).map((d) => ({ value: d.id, title: d.name })),
    hint: 'The department whose spending this cost center counts; a department has one active cost center',
  },
  {
    key: budgetKey,
    label: `Budget ${thisYear}`,
    type: 'text',
    maxlength: 20,
    hint: `Overall budget for ${thisYear}, e.g. 1200000; leave blank for none. Earlier years are kept.`,
  },
  { key: 'isActive', label: 'Active', type: 'switch' },
]);
const costCenterDraft = (c: CostCenter): Draft => {
  const amount = currentBudget(c);
  return { code: c.code, name: c.name, departmentId: c.departmentId, isActive: c.isActive, [budgetKey]: amount === null ? '' : String(amount) };
};
function saveCostCenter(draft: Draft, existing: CostCenter | null) {
  // Typed amounts may carry thousands separators. NaN marks text that is not an amount (JSON would send it as null, clearing the budget).
  const text = str(draft, budgetKey).replace(/,/g, '').trim();
  const amount = text === '' ? null : Number(text);
  if (amount !== null && !Number.isFinite(amount)) {
    costCenters.errors.value = { [budgetKey]: ['Enter an amount, e.g. 1200000.'] };
    return;
  }
  const input = {
    code: str(draft, 'code'),
    name: str(draft, 'name'),
    departmentId: num(draft, 'departmentId'),
    isActive: bool(draft, 'isActive'),
    budgets: [{ year: thisYear, amount }],
  };
  void runSave(
    costCenters,
    costCentersTable.value,
    existing,
    () => (existing ? adminApi.updateCostCenter(existing.id, { ...input, rowVersion: existing.rowVersion }) : adminApi.createCostCenter(input)),
    (a, b) => a.id === b.id,
    'Cost center',
  );
}

// ---- currencies -------------------------------------------------------------
const currenciesTable = ref<{ close: () => void } | null>(null);
const currencyColumns: MasterDataColumn<Currency>[] = [
  { key: 'code', label: 'Code', mono: true },
  { key: 'name', label: 'Name' },
  { key: 'isDefault', label: 'Default', render: (c) => (c.isDefault ? 'Default' : '') },
];
const currencyFields: MasterDataField[] = [
  { key: 'code', label: 'ISO code', type: 'text', required: true, maxlength: 3, upper: true, readonlyOnEdit: true, hint: 'e.g. PHP, USD' },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 100 },
  { key: 'isDefault', label: 'Default currency for new reports', type: 'switch' },
  { key: 'isActive', label: 'Active', type: 'switch' },
];
const currencyDraft = (c: Currency): Draft => ({ code: c.code, name: c.name, isDefault: c.isDefault, isActive: c.isActive });
function saveCurrency(draft: Draft, existing: Currency | null) {
  const input = { code: str(draft, 'code'), name: str(draft, 'name'), isDefault: bool(draft, 'isDefault'), isActive: bool(draft, 'isActive') };
  void runSave(
    currencies,
    currenciesTable.value,
    existing,
    async () => {
      const saved = existing ? await adminApi.updateCurrency(existing.code, { ...input, rowVersion: existing.rowVersion }) : await adminApi.createCurrency(input);
      // Only one currency can be the default; the server moves the flag, so refresh the others.
      if (saved.isDefault) await currencies.load();
      return saved;
    },
    (a, b) => a.code === b.code,
    'Currency',
  );
}

// ---- sites ------------------------------------------------------------------
const sitesTable = ref<{ close: () => void } | null>(null);
const siteColumns: MasterDataColumn<Site>[] = [
  { key: 'code', label: 'Code', mono: true },
  { key: 'name', label: 'Name' },
];
const siteFields: MasterDataField[] = [
  { key: 'code', label: 'Code', type: 'text', required: true, maxlength: 20, upper: true },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 100 },
  { key: 'isActive', label: 'Active', type: 'switch' },
];
const siteDraft = (s: Site): Draft => ({ code: s.code, name: s.name, isActive: s.isActive });
function saveSite(draft: Draft, existing: Site | null) {
  const input = { code: str(draft, 'code'), name: str(draft, 'name'), isActive: bool(draft, 'isActive') };
  void runSave(
    sites,
    sitesTable.value,
    existing,
    () => (existing ? adminApi.updateSite(existing.id, { ...input, rowVersion: existing.rowVersion }) : adminApi.createSite(input)),
    (a, b) => a.id === b.id,
    'Site',
  );
}

// ---- job grades -------------------------------------------------------------
// Users and Grade rate assignments store the code, so it cannot change once created.
const jobGradesTable = ref<{ close: () => void } | null>(null);
const jobGradeColumns: MasterDataColumn<JobGrade>[] = [
  { key: 'code', label: 'Code', mono: true },
  { key: 'name', label: 'Name' },
];
const jobGradeFields: MasterDataField[] = [
  { key: 'code', label: 'Code', type: 'text', required: true, maxlength: 32, readonlyOnEdit: true, hint: 'Stored on users and rates; cannot change later' },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 200 },
  { key: 'isActive', label: 'Active', type: 'switch' },
];
const jobGradeDraft = (g: JobGrade): Draft => ({ code: g.code, name: g.name, isActive: g.isActive });
function saveJobGrade(draft: Draft, existing: JobGrade | null) {
  const input = { code: str(draft, 'code').trim(), name: str(draft, 'name'), isActive: bool(draft, 'isActive') };
  void runSave(
    jobGrades,
    jobGradesTable.value,
    existing,
    () => (existing ? adminApi.updateJobGrade(existing.id, { ...input, rowVersion: existing.rowVersion }) : adminApi.createJobGrade(input)),
    (a, b) => a.id === b.id,
    'Job grade',
  );
}

// ---- fare modes -------------------------------------------------------------
// Sort order and the legacy tbFare id are typed as text; anything that is not a whole number is
// sent as-is for the server to reject with a field error.
const fareModesTable = ref<{ close: () => void } | null>(null);
const fareModeColumns: MasterDataColumn<FareMode>[] = [
  { key: 'code', label: 'Code', mono: true },
  { key: 'name', label: 'Name' },
  { key: 'sortOrder', label: 'Order', mono: true, hideOnPhone: true },
  {
    key: 'requiresDetail',
    label: 'Notes',
    hideOnPhone: true,
    render: (m) => [m.requiresDetail ? 'Employee types the mode' : '', m.receiptExpected ? 'Receipt expected' : ''].filter(Boolean).join(' · '),
  },
];
const fareModeFields: MasterDataField[] = [
  { key: 'code', label: 'Code', type: 'text', required: true, maxlength: 20, upper: true, hint: 'e.g. TAXI, GRAB, JEEP' },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 60 },
  { key: 'sortOrder', label: 'Sort order', type: 'text', required: true, maxlength: 4, hint: 'Lower numbers are listed first; Others is 999' },
  { key: 'legacyFareId', label: 'Legacy tbFare id', type: 'text', maxlength: 9, hint: 'Optional; the matching desktop fare' },
  { key: 'requiresDetail', label: 'Employee types the mode (like Others)', type: 'switch' },
  { key: 'receiptExpected', label: 'Usually has an official receipt', type: 'switch' },
  { key: 'isActive', label: 'Active', type: 'switch' },
];
const fareModeDraft = (m: FareMode): Draft => ({
  code: m.code,
  name: m.name,
  sortOrder: String(m.sortOrder),
  legacyFareId: m.legacyFareId === null ? '' : String(m.legacyFareId),
  requiresDetail: m.requiresDetail,
  receiptExpected: m.receiptExpected,
  isActive: m.isActive,
});
function saveFareMode(draft: Draft, existing: FareMode | null) {
  const input = {
    code: str(draft, 'code'),
    name: str(draft, 'name'),
    sortOrder: Number(str(draft, 'sortOrder')),
    legacyFareId: num(draft, 'legacyFareId'),
    requiresDetail: bool(draft, 'requiresDetail'),
    receiptExpected: bool(draft, 'receiptExpected'),
    isActive: bool(draft, 'isActive'),
  };
  void runSave(
    fareModes,
    fareModesTable.value,
    existing,
    async () => {
      const saved = existing ? await adminApi.updateFareMode(existing.id, { ...input, rowVersion: existing.rowVersion }) : await adminApi.createFareMode(input);
      // The list is ordered by sort order; reload so a changed order lands in place.
      await fareModes.load();
      return saved;
    },
    (a, b) => a.id === b.id,
    'Fare mode',
  );
}

// ---- toll gates (Entry and Exit suggestions on Toll legs) -------------------
// Legs keep the name as text, so renaming or deleting a gate never changes a saved line.
const tollGatesTable = ref<{ close: () => void } | null>(null);
const tollGateColumns: MasterDataColumn<TollGate>[] = [
  { key: 'expressway', label: 'Expressway' },
  { key: 'name', label: 'Toll gate' },
  { key: 'sortOrder', label: 'Order', mono: true, hideOnPhone: true },
];
const tollGateFields: MasterDataField[] = [
  { key: 'expressway', label: 'Expressway', type: 'text', required: true, maxlength: 60, hint: 'e.g. NLEX, SLEX, CAVITEX' },
  { key: 'name', label: 'Toll gate', type: 'text', required: true, maxlength: 80, hint: 'As employees should see it, e.g. Balintawak' },
  { key: 'sortOrder', label: 'Order', type: 'text', required: true, maxlength: 4, hint: 'Lower numbers are listed first' },
  { key: 'isActive', label: 'Active', type: 'switch', hint: 'Inactive gates are no longer suggested' },
];
const tollGateDraft = (g: TollGate): Draft => ({ expressway: g.expressway, name: g.name, sortOrder: String(g.sortOrder), isActive: g.isActive });
function saveTollGate(draft: Draft, existing: TollGate | null) {
  const input = {
    expressway: str(draft, 'expressway').trim(),
    name: str(draft, 'name').trim(),
    sortOrder: Number(str(draft, 'sortOrder')),
    isActive: bool(draft, 'isActive'),
  };
  void runSave(
    tollGates,
    tollGatesTable.value,
    existing,
    async () => {
      const saved = existing ? await adminApi.updateTollGate(existing.id, { ...input, rowVersion: existing.rowVersion }) : await adminApi.createTollGate(input);
      // The list is ordered by order; reload so a changed order lands in place.
      await tollGates.load();
      return saved;
    },
    (a, b) => a.id === b.id,
    'Toll gate',
  );
}

// ---- toll rates (Class 1 toll matrix, filled in on Toll legs) ---------------
// A route matches in either direction. A rate increase is a new row with a later Effective from, so older lines keep
// the fare of their date; legs keep the amount they were saved with.
const tollRatesTable = ref<{ close: () => void } | null>(null);
const tollRateColumns: MasterDataColumn<TollRate>[] = [
  { key: 'expressway', label: 'Expressway' },
  { key: 'route', label: 'Entry → Exit', render: (r) => `${r.entryGate} → ${r.exitGate}` },
  { key: 'amount', label: 'Class 1', mono: true, render: (r) => formatMoney(r.amount) },
  { key: 'effectiveFrom', label: 'Effective from', mono: true, hideOnPhone: true },
];
const tollRateFields: MasterDataField[] = [
  { key: 'expressway', label: 'Expressway', type: 'text', required: true, maxlength: 60, hint: 'As on Toll gates, e.g. NLEX; a trip into a connecting expressway, e.g. NLEX → SCTEX' },
  { key: 'entryGate', label: 'Entry', type: 'text', required: true, maxlength: 80, hint: 'As on Toll gates, e.g. Balintawak' },
  { key: 'exitGate', label: 'Exit', type: 'text', required: true, maxlength: 80, hint: 'The fare also applies in the other direction' },
  { key: 'amount', label: 'Class 1 amount', type: 'text', required: true, maxlength: 9, hint: 'e.g. 164 or 164.50' },
  { key: 'effectiveFrom', label: 'Effective from', type: 'text', required: true, maxlength: 10, hint: 'YYYY-MM-DD; for a rate increase add a new row' },
  { key: 'isActive', label: 'Active', type: 'switch', hint: 'Inactive rates are no longer filled in' },
];
const tollRateDraft = (r: TollRate): Draft => ({
  expressway: r.expressway,
  entryGate: r.entryGate,
  exitGate: r.exitGate,
  amount: String(r.amount),
  effectiveFrom: r.effectiveFrom,
  isActive: r.isActive,
});
function saveTollRate(draft: Draft, existing: TollRate | null) {
  const amount = Number(str(draft, 'amount').replace(/,/g, '').trim());
  const effectiveFrom = str(draft, 'effectiveFrom').trim();
  if (!Number.isFinite(amount)) {
    tollRates.errors.value = { amount: ['Enter an amount, e.g. 164.'] };
    return;
  }
  if (!/^\d{4}-\d{2}-\d{2}$/.test(effectiveFrom)) {
    tollRates.errors.value = { effectiveFrom: ['Enter the date as YYYY-MM-DD, e.g. 2026-01-01.'] };
    return;
  }
  const input = {
    expressway: str(draft, 'expressway').trim(),
    entryGate: str(draft, 'entryGate').trim(),
    exitGate: str(draft, 'exitGate').trim(),
    amount,
    effectiveFrom,
    isActive: bool(draft, 'isActive'),
  };
  void runSave(
    tollRates,
    tollRatesTable.value,
    existing,
    async () => {
      const saved = existing ? await adminApi.updateTollRate(existing.id, { ...input, rowVersion: existing.rowVersion }) : await adminApi.createTollRate(input);
      // The list is ordered by route; reload so a new or changed rate lands in place.
      await tollRates.load();
      return saved;
    },
    (a, b) => a.id === b.id,
    'Toll rate',
  );
}

// ---- document types ("This file is a" on Receipts) --------------------------
// Uploads store the code, so it cannot change. Built-in types are the ones the Finance rules check; they stay
// active (the server refuses otherwise). Added types are labels only.
const documentTypesTable = ref<{ close: () => void } | null>(null);
const documentTypeColumns: MasterDataColumn<DocumentType>[] = [
  { key: 'name', label: 'Name' },
  { key: 'code', label: 'Code', mono: true, hideOnPhone: true },
  { key: 'hint', label: 'Hint', hideOnPhone: true, render: (t) => t.hint ?? '' },
  { key: 'sortOrder', label: 'Order', mono: true, hideOnPhone: true },
  { key: 'isBuiltIn', label: 'Used by', render: (t) => (t.isBuiltIn ? 'Finance rules' : 'Label only') },
];
const documentTypeFields: MasterDataField[] = [
  { key: 'code', label: 'Code', type: 'text', required: true, maxlength: 32, readonlyOnEdit: true, hint: 'Letters and digits, e.g. TollReceipt; cannot change later' },
  { key: 'name', label: 'Name', type: 'text', required: true, maxlength: 60, hint: 'Shown in "This file is a" and on the file' },
  { key: 'hint', label: 'Hint', type: 'text', maxlength: 100, hint: 'Optional; shown under the name, e.g. For Toll lines' },
  { key: 'sortOrder', label: 'Order', type: 'text', required: true, maxlength: 4, hint: 'Lower numbers are listed first' },
  { key: 'isActive', label: 'Active', type: 'switch', hint: 'Types used by the Finance rules stay active' },
];
const documentTypeDraft = (t: DocumentType): Draft => ({
  code: t.code,
  name: t.name,
  hint: t.hint ?? '',
  sortOrder: String(t.sortOrder),
  isActive: t.isActive,
});
function saveDocumentType(draft: Draft, existing: DocumentType | null) {
  const hint = str(draft, 'hint').trim();
  const input = {
    code: str(draft, 'code').trim(),
    name: str(draft, 'name'),
    hint: hint === '' ? null : hint,
    sortOrder: Number(str(draft, 'sortOrder')),
    isActive: bool(draft, 'isActive'),
  };
  void runSave(
    documentTypes,
    documentTypesTable.value,
    existing,
    async () => {
      const saved = existing
        ? await adminApi.updateDocumentType(existing.id, { ...input, rowVersion: existing.rowVersion })
        : await adminApi.createDocumentType(input);
      // The list is ordered by order; reload so a changed order lands in place.
      await documentTypes.load();
      return saved;
    },
    (a, b) => a.id === b.id,
    'Document type',
  );
}
</script>

<template>
  <AuthenticatedLayout :crumbs="[{ title: 'Master data' }]">
    <div v-if="!compact" class="d-flex align-baseline ga-3 flex-wrap mb-4">
      <h1 class="page-title">Master data</h1>
      <span class="text-body-2 text-medium-emphasis">Reference lists shared by expense reports and the R47. Deactivate rather than delete.</span>
    </div>

    <v-tabs v-model="tab" color="primary" density="comfortable" :show-arrows="compact" class="mb-4 tabs">
      <v-tab v-for="t in tabs" :key="t.value" :value="t.value" class="press text-none">
        <v-icon :icon="t.icon" size="18" class="mr-2 d-none d-sm-inline-flex" />{{ t.title }}
      </v-tab>
    </v-tabs>

    <v-window v-model="tab">
      <v-window-item value="departments">
        <MasterDataTable
          ref="departmentsTable"
          title="Departments"
          singular="department"
          :items="departments.items.value"
          :columns="departmentColumns"
          :fields="departmentFields"
          :key-of="(d: Department) => d.id"
          :to-draft="departmentDraft"
          :loading="departments.loading.value"
          :error="departments.error.value"
          :saving="departments.saving.value"
          :errors="departments.errors.value"
          empty-icon="mdi-office-building-outline"
          @save="saveDepartment"
          delete-kind="departments"
          @deleted="departments.load"
          @retry="departments.load"
          @clear-errors="departments.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="cost-centers">
        <MasterDataTable
          ref="costCentersTable"
          title="Cost centers"
          singular="cost center"
          :items="costCenters.items.value"
          :columns="costCenterColumns"
          :fields="costCenterFields"
          :key-of="(c: CostCenter) => c.id"
          :to-draft="costCenterDraft"
          :loading="costCenters.loading.value"
          :error="costCenters.error.value"
          :saving="costCenters.saving.value"
          :errors="costCenters.errors.value"
          empty-icon="mdi-sitemap-outline"
          @save="saveCostCenter"
          delete-kind="cost-centers"
          @deleted="costCenters.load"
          @retry="costCenters.load"
          @clear-errors="costCenters.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="currencies">
        <MasterDataTable
          ref="currenciesTable"
          title="Currencies"
          singular="currency"
          :items="currencies.items.value"
          :columns="currencyColumns"
          :fields="currencyFields"
          :key-of="(c: Currency) => c.code"
          :to-draft="currencyDraft"
          :loading="currencies.loading.value"
          :error="currencies.error.value"
          :saving="currencies.saving.value"
          :errors="currencies.errors.value"
          empty-icon="mdi-currency-usd"
          @save="saveCurrency"
          delete-kind="currencies"
          @deleted="currencies.load"
          @retry="currencies.load"
          @clear-errors="currencies.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="sites">
        <MasterDataTable
          ref="sitesTable"
          title="Sites"
          singular="site"
          :items="sites.items.value"
          :columns="siteColumns"
          :fields="siteFields"
          :key-of="(s: Site) => s.id"
          :to-draft="siteDraft"
          :loading="sites.loading.value"
          :error="sites.error.value"
          :saving="sites.saving.value"
          :errors="sites.errors.value"
          empty-icon="mdi-map-marker-outline"
          @save="saveSite"
          delete-kind="sites"
          @deleted="sites.load"
          @retry="sites.load"
          @clear-errors="sites.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="job-grades">
        <MasterDataTable
          ref="jobGradesTable"
          title="Job grades"
          singular="job grade"
          :items="jobGrades.items.value"
          :columns="jobGradeColumns"
          :fields="jobGradeFields"
          :key-of="(g: JobGrade) => g.id"
          :to-draft="jobGradeDraft"
          :loading="jobGrades.loading.value"
          :error="jobGrades.error.value"
          :saving="jobGrades.saving.value"
          :errors="jobGrades.errors.value"
          empty-icon="mdi-badge-account-horizontal-outline"
          delete-kind="job-grades"
          @deleted="jobGrades.load"
          @save="saveJobGrade"
          @retry="jobGrades.load"
          @clear-errors="jobGrades.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="fare-modes">
        <MasterDataTable
          ref="fareModesTable"
          title="Fare modes"
          singular="fare mode"
          :items="fareModes.items.value"
          :columns="fareModeColumns"
          :fields="fareModeFields"
          :key-of="(m: FareMode) => m.id"
          :to-draft="fareModeDraft"
          :loading="fareModes.loading.value"
          :error="fareModes.error.value"
          :saving="fareModes.saving.value"
          :errors="fareModes.errors.value"
          empty-icon="mdi-taxi"
          @save="saveFareMode"
          delete-kind="fare-modes"
          @deleted="fareModes.load"
          @retry="fareModes.load"
          @clear-errors="fareModes.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="toll-gates">
        <MasterDataTable
          ref="tollGatesTable"
          title="Toll gates"
          singular="toll gate"
          :items="tollGates.items.value"
          :columns="tollGateColumns"
          :fields="tollGateFields"
          :key-of="(g: TollGate) => g.id"
          :to-draft="tollGateDraft"
          :loading="tollGates.loading.value"
          :error="tollGates.error.value"
          :saving="tollGates.saving.value"
          :errors="tollGates.errors.value"
          empty-icon="mdi-highway"
          delete-kind="toll-gates"
          @deleted="tollGates.load"
          @save="saveTollGate"
          @retry="tollGates.load"
          @clear-errors="tollGates.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="toll-rates">
        <MasterDataTable
          ref="tollRatesTable"
          title="Toll rates"
          singular="toll rate"
          :items="tollRates.items.value"
          :columns="tollRateColumns"
          :fields="tollRateFields"
          :key-of="(r: TollRate) => r.id"
          :to-draft="tollRateDraft"
          :loading="tollRates.loading.value"
          :error="tollRates.error.value"
          :saving="tollRates.saving.value"
          :errors="tollRates.errors.value"
          empty-icon="mdi-cash-multiple"
          delete-kind="toll-rates"
          @deleted="tollRates.load"
          @save="saveTollRate"
          @retry="tollRates.load"
          @clear-errors="tollRates.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="document-types">
        <MasterDataTable
          ref="documentTypesTable"
          title="Document types"
          singular="document type"
          :items="documentTypes.items.value"
          :columns="documentTypeColumns"
          :fields="documentTypeFields"
          :key-of="(t: DocumentType) => t.id"
          :to-draft="documentTypeDraft"
          :loading="documentTypes.loading.value"
          :error="documentTypes.error.value"
          :saving="documentTypes.saving.value"
          :errors="documentTypes.errors.value"
          empty-icon="mdi-file-document-multiple-outline"
          delete-kind="document-types"
          @deleted="documentTypes.load"
          @save="saveDocumentType"
          @retry="documentTypes.load"
          @clear-errors="documentTypes.errors.value = null"
        />
      </v-window-item>

      <v-window-item value="categories">
        <v-card>
          <div class="card-h">
            <div class="d-flex align-baseline ga-3 flex-wrap">
              <span class="card-t">Expense categories</span>
              <span class="card-meta">Fixed by the R47 form layout; read-only</span>
            </div>
          </div>
          <v-progress-linear v-if="categories.loading.value" indeterminate color="primary" height="2" />
          <v-alert v-if="categories.error.value && !categories.loading.value" type="error" class="ma-4">
            {{ categories.error.value }}
            <template #append><v-btn class="press" size="small" variant="text" @click="categories.load">Retry</v-btn></template>
          </v-alert>
          <AppEmptyState v-else-if="!categories.loading.value && categories.items.value.length === 0" icon="mdi-shape-outline" title="No categories returned" />
          <div v-else-if="!categories.loading.value" class="table-wrap">
            <table class="ledger">
              <thead>
                <tr>
                  <th>Category</th>
                  <th>Label</th>
                  <th>R47 column</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="c in categories.items.value" :key="c.category">
                  <td class="mono">{{ c.category }}</td>
                  <td>{{ c.label }}</td>
                  <td class="mono">{{ c.r47Column }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </v-card>
      </v-window-item>
    </v-window>
  </AuthenticatedLayout>
</template>

<style scoped>
.tabs {
  border-bottom: 1px solid var(--line);
}
.table-wrap {
  overflow-x: auto;
}
</style>
