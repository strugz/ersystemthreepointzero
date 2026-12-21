import { api } from '@/shared/api/client';
import { clearLookupCache } from '@/shared/api/lookupCache';

/** The entry kinds DELETE /api/admin/entries/{kind}/{id} accepts (AdminEntriesController). */
export type AdminEntryKind =
  | 'scope-assignments'
  | 'rate-profiles'
  | 'rate-profile-lines'
  | 'rate-assignments'
  | 'departments'
  | 'cost-centers'
  | 'currencies'
  | 'sites'
  | 'fare-modes'
  | 'job-grades'
  | 'document-types'
  | 'toll-gates'
  | 'toll-rates';

export const adminEntriesApi = {
  /** Hard-deletes a Scope, Rates or Master data entry (System Administrator); 409 while a report uses it. A currency's id is its code. */
  delete: async (kind: AdminEntryKind, id: string | number) => {
    await api.del<void>(`/admin/entries/${kind}/${encodeURIComponent(String(id))}`);
    clearLookupCache();
  },
};
