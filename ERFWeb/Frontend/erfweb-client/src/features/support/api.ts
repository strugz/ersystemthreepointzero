import { api } from '@/shared/api/client';
import type { PagedResult } from '@/features/expenses/types';
import type { Concern, ConcernListItem, ConcernListView, SubmitConcernInput, SupportContact, SupportOptions } from './types';

const c = (id: number) => `/support/concerns/${id}`;

export const supportApi = {
  contact: () => api.get<SupportContact>('/support/contact'),
  options: () => api.get<SupportOptions>('/support/options'),
  list: (view: ConcernListView, page: number, pageSize: number) =>
    api.get<PagedResult<ConcernListItem>>(`/support/concerns?${new URLSearchParams({ view, page: String(page), pageSize: String(pageSize) })}`),
  get: (id: number) => api.get<Concern>(c(id)),
  submit: (input: SubmitConcernInput) => api.post<Concern>('/support/concerns', input),
  reply: (id: number, message: string) => api.post<Concern>(`${c(id)}/replies`, { message }),
  close: (id: number, note: string | null) => api.post<Concern>(`${c(id)}/close`, { note }),
};
