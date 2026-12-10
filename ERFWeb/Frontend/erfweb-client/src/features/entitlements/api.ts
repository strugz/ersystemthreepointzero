import { api } from '@/shared/api/client';
import { cachedLookup, invalidateLookups } from '@/shared/api/lookupCache';
import type {
  AddRateLineInput,
  CoverageRow,
  CreateRateAssignmentInput,
  CreateScopeAssignmentInput,
  DepartmentOption,
  EndRateAssignmentInput,
  RateAssignment,
  RateAssignmentQuery,
  RateProfileDetail,
  RateProfileListItem,
  ResolvedRates,
  ScopeAssignment,
  ScopeAssignmentQuery,
  UpdateRateAssignmentInput,
  UpdateRateLineInput,
  UpdateRateProfileInput,
  UpdateScopeAssignmentInput,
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

export const scopeApi = {
  list: (query: ScopeAssignmentQuery = {}) => api.get<ScopeAssignment[]>(`/scope/assignments${qs({ ...query })}`),
  get: (id: number) => api.get<ScopeAssignment>(`/scope/assignments/${id}`),
  create: (input: CreateScopeAssignmentInput) => api.post<ScopeAssignment>('/scope/assignments', input),
  update: (id: number, input: UpdateScopeAssignmentInput) => api.put<ScopeAssignment>(`/scope/assignments/${id}`, input),
  /** Every active employee and who signs for them on the date (today by default). */
  coverage: (date?: string) => api.get<CoverageRow[]>(`/scope/coverage${qs({ date })}`),
};

const p = (id: number) => `/rates/profiles/${id}`;

/** Runs a rate change, then drops the cached rates so this browser's line editor reads the new ones. */
async function changingRates<T>(request: Promise<T>): Promise<T> {
  const result = await request;
  invalidateLookups('my-rates');
  return result;
}

export const ratesApi = {
  profiles: (includeInactive = true) => api.get<RateProfileListItem[]>(`/rates/profiles${qs({ includeInactive })}`),
  profile: (id: number) => api.get<RateProfileDetail>(p(id)),
  createProfile: (name: string) => api.post<RateProfileDetail>('/rates/profiles', { name }),
  updateProfile: (id: number, input: UpdateRateProfileInput) => changingRates(api.put<RateProfileDetail>(p(id), input)),
  addLine: (id: number, input: AddRateLineInput) => changingRates(api.post<RateProfileDetail>(`${p(id)}/lines`, input)),
  updateLine: (id: number, lineId: number, input: UpdateRateLineInput) =>
    changingRates(api.put<RateProfileDetail>(`${p(id)}/lines/${lineId}`, input)),

  assignments: (query: RateAssignmentQuery = {}) => api.get<RateAssignment[]>(`/rates/assignments${qs({ ...query })}`),
  createAssignment: (input: CreateRateAssignmentInput) => changingRates(api.post<RateAssignment>('/rates/assignments', input)),
  updateAssignment: (id: number, input: UpdateRateAssignmentInput) =>
    changingRates(api.put<RateAssignment>(`/rates/assignments/${id}`, input)),
  endAssignment: (id: number, input: EndRateAssignmentInput) =>
    changingRates(api.post<RateAssignment>(`/rates/assignments/${id}/end`, input)),

  resolve: (userId: number, date?: string) => api.get<ResolvedRates>(`/rates/resolve${qs({ userId, date })}`),
};

export const entitlementLookupsApi = {
  /** Active departments, readable by any signed-in user. */
  departments: () => cachedLookup('departments', undefined, () => api.get<DepartmentOption[]>('/lookups/departments')),
};
