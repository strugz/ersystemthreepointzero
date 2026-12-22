import { api, apiUrl } from '@/shared/api/client';
import { cachedLookup, primeLookup } from '@/shared/api/lookupCache';
import type {
  Attachment,
  AttachmentDocumentType,
  CashAdvanceLine,
  CopyRecipientOption,
  CrmActivityPickList,
  DocumentTypeOption,
  EmployeeRates,
  ExpenseLine,
  ExpenseReportDetail,
  ExpenseReportListItem,
  FareModeOption,
  TollGateOption,
  TollRateOption,
  FileReportResult,
  FilingReadiness,
  MyVehicle,
  PagedResult,
  ReportHeaderInput,
  ReportListQuery,
  SaveCashAdvanceLineInput,
  SaveExpenseLineInput,
  WorkWithOption,
} from './types';

function qs(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      search.set(key, String(value));
    }
  }
  const s = search.toString();
  return s ? `?${s}` : '';
}

const r = (id: string) => `/reports/${encodeURIComponent(id)}`;

export const expensesApi = {
  list: (query: ReportListQuery) => api.get<PagedResult<ExpenseReportListItem>>(`/reports${qs({ ...query })}`),
  get: (id: string) => api.get<ExpenseReportDetail>(r(id)),
  create: (input: ReportHeaderInput) => api.post<ExpenseReportDetail>('/reports', input),
  update: (id: string, input: ReportHeaderInput & { rowVersion: number }) => api.put<ExpenseReportDetail>(r(id), input),
  remove: (id: string) => api.del<void>(r(id)),
  file: (id: string) => api.post<FileReportResult>(`${r(id)}/file`),
  reopen: (id: string) => api.post<ExpenseReportDetail>(`${r(id)}/reopen`),

  addLine: (id: string, input: SaveExpenseLineInput) => api.post<ExpenseLine>(`${r(id)}/lines`, input),
  updateLine: (id: string, lineId: number, input: SaveExpenseLineInput) =>
    api.put<ExpenseLine>(`${r(id)}/lines/${lineId}`, input),
  removeLine: (id: string, lineId: number) => api.del<void>(`${r(id)}/lines/${lineId}`),
  /** Saves the order the R47 prints the lines in; must list every line of the report once. */
  reorderLines: (id: string, lineIds: number[]) => api.put<void>(`${r(id)}/lines/order`, { lineIds }),

  addCashAdvance: (id: string, input: SaveCashAdvanceLineInput) => api.post<CashAdvanceLine>(`${r(id)}/cash-advances`, input),
  updateCashAdvance: (id: string, lineId: number, input: SaveCashAdvanceLineInput) =>
    api.put<CashAdvanceLine>(`${r(id)}/cash-advances/${lineId}`, input),
  removeCashAdvance: (id: string, lineId: number) => api.del<void>(`${r(id)}/cash-advances/${lineId}`),

  attachments: (id: string) => api.get<Attachment[]>(`${r(id)}/attachments`),
  upload: (id: string, file: File, documentType: AttachmentDocumentType = 'Receipt', formCodeConfirmed = false) => {
    const form = new FormData();
    form.append('file', file, file.name);
    form.append('documentType', documentType);
    if (formCodeConfirmed) form.append('formCodeConfirmed', 'true');
    return api.postForm<Attachment>(`${r(id)}/attachments`, form);
  },
  attachmentUrl: (id: string, attachmentId: number, download = false) =>
    apiUrl(`${r(id)}/attachments/${attachmentId}/content${download ? '?download=true' : ''}`),
  fetchAttachment: (id: string, attachmentId: number) => api.getFile(`${r(id)}/attachments/${attachmentId}/content`, 'receipt'),
  removeAttachment: (id: string, attachmentId: number) => api.del<void>(`${r(id)}/attachments/${attachmentId}`),

  /** Searches are not cached; the unfiltered list is, since every editor opens it. */
  workWith: (search?: string) => {
    const path = `/lookups/work-with${qs({ search })}`;
    return search ? api.get<WorkWithOption[]>(path) : cachedLookup('work-with', undefined, () => api.get<WorkWithOption[]>(path));
  },
  /** Active accounts the employee may pick for the VISMIN copy (the first 50 by name). */
  copyRecipients: (search?: string) => api.get<CopyRecipientOption[]>(`/lookups/copy-recipients${qs({ search })}`),
  /** The rates in force on the date (today when omitted), for the report's department; cached per date and department. */
  myRates: (date?: string, departmentId?: number | null) =>
    cachedLookup('my-rates', `${date ?? ''}|${departmentId ?? ''}`, () =>
      api.get<EmployeeRates>(`/lookups/my-rates${qs({ date, departmentId: departmentId ?? undefined })}`),
    ),
  /** The filing checklist; the route is previewed for the report's department. */
  filingReadiness: (departmentId?: number | null) => api.get<FilingReadiness>(`/lookups/my-filing-readiness${qs({ departmentId: departmentId ?? undefined })}`),
  myVehicle: () => cachedLookup('my-vehicle', undefined, () => api.get<MyVehicle>('/lookups/my-vehicle')),
  /** Saves the employee's own vehicle (both empty clears it). */
  updateMyVehicle: async (input: { model: string; plateNo: string }) => {
    const saved = await api.put<MyVehicle>('/lookups/my-vehicle', input);
    primeLookup('my-vehicle', saved);
    return saved;
  },
  fareModes: () => cachedLookup('fare-modes', undefined, () => api.get<FareModeOption[]>('/lookups/fare-modes')),
  tollGates: () => cachedLookup('toll-gates', undefined, () => api.get<TollGateOption[]>('/lookups/toll-gates')),
  tollRates: () => cachedLookup('toll-rates', undefined, () => api.get<TollRateOption[]>('/lookups/toll-rates')),
  documentTypes: () => cachedLookup('document-types', undefined, () => api.get<DocumentTypeOption[]>('/lookups/document-types')),
  /** The employee's CRM activities on one day, Completed first (the server calls the CRM). */
  crmActivities: (id: string, date: string) => api.get<CrmActivityPickList>(`${r(id)}/crm-activities${qs({ date })}`),
};
