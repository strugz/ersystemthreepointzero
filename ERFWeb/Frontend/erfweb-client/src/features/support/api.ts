import { api } from '@/shared/api/client';
import type { PagedResult } from '@/features/expenses/types';
import type { Concern, ConcernListItem, ConcernListView, SubmitConcernInput, SupportContact, SupportOptions } from './types';

const c = (id: number) => `/support/concerns/${id}`;

/** A concern with screenshots goes as a form (the files ride along to the IMS email); without, as JSON. */
function submit(input: SubmitConcernInput, screenshots: Blob[] = []) {
  if (screenshots.length === 0) return api.post<Concern>('/support/concerns', input);
  const form = new FormData();
  for (const [key, value] of Object.entries(input)) {
    if (value !== null && value !== undefined && value !== '') form.append(key, String(value));
  }
  screenshots.forEach((s, i) => form.append('screenshots', s, `screenshot-${i + 1}.jpg`));
  return api.postForm<Concern>('/support/concerns', form);
}

export const supportApi = {
  contact: () => api.get<SupportContact>('/support/contact'),
  options: () => api.get<SupportOptions>('/support/options'),
  list: (view: ConcernListView, page: number, pageSize: number) =>
    api.get<PagedResult<ConcernListItem>>(`/support/concerns?${new URLSearchParams({ view, page: String(page), pageSize: String(pageSize) })}`),
  get: (id: number) => api.get<Concern>(c(id)),
  submit,
  reply: (id: number, message: string) => api.post<Concern>(`${c(id)}/replies`, { message }),
  close: (id: number, note: string | null) => api.post<Concern>(`${c(id)}/close`, { note }),
  recordInFwms: (id: number) => api.post<Concern>(`${c(id)}/fwms-ttp`, {}),
};
