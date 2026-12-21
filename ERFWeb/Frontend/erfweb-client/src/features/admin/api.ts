import { api, apiUrl } from '@/shared/api/client';
import { invalidateLookups, type LookupTag } from '@/shared/api/lookupCache';
import type { UserRole } from '@/features/auth/types';
import type {
  AuditEntry,
  AuditQuery,
  CostCenter,
  CostCenterInput,
  CreateUserInput,
  CrmEmployee,
  Currency,
  CurrencyInput,
  Department,
  DepartmentInput,
  DocumentType,
  DocumentTypeInput,
  ExpenseCategoryInfo,
  FareMode,
  FareModeInput,
  GrantRoleInput,
  MdmpiAppCollector,
  MdmpiAppUserProfile,
  PagedResult,
  R47Design,
  R47DesignPreviewInput,
  R47DesignState,
  R47PreviewReport,
  ReminderStatus,
  FinancePendingNoticePreview,
  FinancePendingNoticeResult,
  RoleActionInput,
  SetActiveInput,
  Site,
  SiteInput,
  JobGrade,
  JobGradeInput,
  TollGate,
  TollGateInput,
  TollRate,
  TollRateInput,
  SystemSettings,
  SystemSettingsInput,
  UpdateUserInput,
  UserDetail,
  UserListItem,
  UserListQuery,
} from './types';

function qs(params: Record<string, string | number | boolean | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      search.set(key, String(value));
    }
  }
  const s = search.toString();
  return s ? `?${s}` : '';
}

const u = (id: number) => `/admin/users/${id}`;
const md = '/admin/master-data';

/** Runs a change, then drops the cached lookups it affects so this browser reads the new values. */
async function changing<T>(request: Promise<T>, ...tags: LookupTag[]): Promise<T> {
  const result = await request;
  invalidateLookups(...tags);
  return result;
}

export const adminApi = {
  // ---- users ---------------------------------------------------------------
  listUsers: (query: UserListQuery) => api.get<PagedResult<UserListItem>>(`/admin/users${qs({ ...query })}`),
  getUser: (id: number) => api.get<UserDetail>(u(id)),
  createUser: (input: CreateUserInput) => changing(api.post<UserDetail>('/admin/users', input), 'work-with'),
  updateUser: (id: number, input: UpdateUserInput) => changing(api.put<UserDetail>(u(id), input), 'work-with', 'my-rates'),
  setActive: (id: number, input: SetActiveInput) => changing(api.post<UserDetail>(`${u(id)}/active`, input), 'work-with'),
  resetPassword: (id: number, newPassword: string) => api.post<void>(`${u(id)}/password`, { newPassword }),
  uploadSignature: (id: number, file: File) => {
    const form = new FormData();
    form.append('file', file, file.name);
    return api.postForm<UserDetail>(`${u(id)}/signature`, form);
  },
  deleteSignature: (id: number) => api.del<UserDetail>(`${u(id)}/signature`),
  /** Direct URL of the signature on file, for an <img>; the browser sends the session cookie. */
  signatureUrl: (id: number, version = 0) => apiUrl(`${u(id)}/signature?v=${version}`),
  grantRole: (id: number, input: GrantRoleInput) => api.post<UserDetail>(`${u(id)}/roles`, input),
  revokeRole: (id: number, role: UserRole, input: RoleActionInput) =>
    api.post<UserDetail>(`${u(id)}/roles/${encodeURIComponent(role)}/revoke`, input),

  // ---- CRM employee lookup (the server calls the CRM) ----------------------
  searchCrmEmployees: (search: string, includeInactive = false) =>
    api.get<PagedResult<CrmEmployee>>(`/admin/crm/employees${qs({ search, includeInactive, pageSize: 20 })}`),
  getCrmEmployee: (employeeId: string) => api.get<CrmEmployee>(`/admin/crm/employees/${encodeURIComponent(employeeId)}`),

  // ---- MDMPI.App collectors (the server reads mdmpi_app_db) -----------------
  mdmpiAppCollectors: () => api.get<MdmpiAppCollector[]>('/admin/mdmpi-app/collectors'),
  mdmpiAppCollectorProfile: (username: string) =>
    api.get<MdmpiAppUserProfile>(`/admin/mdmpi-app/collectors/${encodeURIComponent(username)}/profile`),

  // ---- master data ---------------------------------------------------------
  departments: (includeInactive = true) => api.get<Department[]>(`${md}/departments${qs({ includeInactive })}`),
  createDepartment: (input: DepartmentInput) => changing(api.post<Department>(`${md}/departments`, input), 'departments'),
  updateDepartment: (id: number, input: DepartmentInput) =>
    changing(api.put<Department>(`${md}/departments/${id}`, input), 'departments'),

  costCenters: (includeInactive = true) => api.get<CostCenter[]>(`${md}/cost-centers${qs({ includeInactive })}`),
  createCostCenter: (input: CostCenterInput) => api.post<CostCenter>(`${md}/cost-centers`, input),
  updateCostCenter: (id: number, input: CostCenterInput) => api.put<CostCenter>(`${md}/cost-centers/${id}`, input),

  currencies: (includeInactive = true) => api.get<Currency[]>(`${md}/currencies${qs({ includeInactive })}`),
  createCurrency: (input: CurrencyInput) => api.post<Currency>(`${md}/currencies`, input),
  updateCurrency: (code: string, input: CurrencyInput) =>
    api.put<Currency>(`${md}/currencies/${encodeURIComponent(code)}`, input),

  sites: (includeInactive = true) => api.get<Site[]>(`${md}/sites${qs({ includeInactive })}`),
  createSite: (input: SiteInput) => api.post<Site>(`${md}/sites`, input),
  updateSite: (id: number, input: SiteInput) => api.put<Site>(`${md}/sites/${id}`, input),

  jobGrades: (includeInactive = true) => api.get<JobGrade[]>(`${md}/job-grades${qs({ includeInactive })}`),
  createJobGrade: (input: JobGradeInput) => api.post<JobGrade>(`${md}/job-grades`, input),
  updateJobGrade: (id: number, input: JobGradeInput) => api.put<JobGrade>(`${md}/job-grades/${id}`, input),

  documentTypes: (includeInactive = true) => api.get<DocumentType[]>(`${md}/document-types${qs({ includeInactive })}`),
  createDocumentType: (input: DocumentTypeInput) => changing(api.post<DocumentType>(`${md}/document-types`, input), 'document-types'),
  updateDocumentType: (id: number, input: DocumentTypeInput) =>
    changing(api.put<DocumentType>(`${md}/document-types/${id}`, input), 'document-types'),

  tollGates: (includeInactive = true) => api.get<TollGate[]>(`${md}/toll-gates${qs({ includeInactive })}`),
  createTollGate: (input: TollGateInput) => changing(api.post<TollGate>(`${md}/toll-gates`, input), 'toll-gates'),
  updateTollGate: (id: number, input: TollGateInput) => changing(api.put<TollGate>(`${md}/toll-gates/${id}`, input), 'toll-gates'),

  tollRates: (includeInactive = true) => api.get<TollRate[]>(`${md}/toll-rates${qs({ includeInactive })}`),
  createTollRate: (input: TollRateInput) => changing(api.post<TollRate>(`${md}/toll-rates`, input), 'toll-rates'),
  updateTollRate: (id: number, input: TollRateInput) => changing(api.put<TollRate>(`${md}/toll-rates/${id}`, input), 'toll-rates'),

  fareModes: (includeInactive = true) => api.get<FareMode[]>(`${md}/fare-modes${qs({ includeInactive })}`),
  createFareMode: (input: FareModeInput) => changing(api.post<FareMode>(`${md}/fare-modes`, input), 'fare-modes'),
  updateFareMode: (id: number, input: FareModeInput) =>
    changing(api.put<FareMode>(`${md}/fare-modes/${id}`, input), 'fare-modes'),

  expenseCategories: () => api.get<ExpenseCategoryInfo[]>(`${md}/expense-categories`),

  // ---- settings ------------------------------------------------------------
  settings: () => api.get<SystemSettings>('/admin/settings'),
  updateSettings: (input: SystemSettingsInput) => changing(api.put<SystemSettings>('/admin/settings', input), 'my-rates'),
  reminderStatus: () => api.get<ReminderStatus>('/admin/reminders/status'),
  financePendingNotice: () => api.get<FinancePendingNoticePreview>('/admin/finance-pending-notice'),
  /** Sends the summary again on every call; the page confirms first. */
  sendFinancePendingNotice: () => api.post<FinancePendingNoticeResult>('/admin/finance-pending-notice'),

  // ---- R47 designer --------------------------------------------------------
  r47Design: () => api.get<R47DesignState>('/admin/r47-design'),
  saveR47Design: (design: R47Design) => api.put<R47DesignState>('/admin/r47-design', design),
  /** The R47 PDF of the sample or a picked report drawn with the unsaved layout; saves nothing. */
  previewR47Design: (input: R47DesignPreviewInput) => api.postBlob('/admin/r47-design/preview', input),
  /** Reports to preview on (drafts included), by employee name, purpose or ER reference. */
  r47PreviewReports: (search: string) => api.get<R47PreviewReport[]>(`/admin/r47-design/reports${qs({ search })}`),

  // ---- audit ---------------------------------------------------------------
  audit: (query: AuditQuery) => api.get<PagedResult<AuditEntry>>(`/admin/audit${qs({ ...query })}`),
};
