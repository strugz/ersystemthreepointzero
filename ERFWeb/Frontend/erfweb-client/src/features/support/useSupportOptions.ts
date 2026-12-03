import { readonly, ref } from 'vue';
import { supportApi } from './api';
import type { SupportOptions } from './types';

// Contact IMS options for the signed-in user, loaded once per account and shared by the navigation, the Help page
// and the Concerns page. A failed load leaves null: the entry points then stay hidden, which is harmless.
const options = ref<SupportOptions | null>(null);
let loadedFor: number | null = null;
let pending: Promise<void> | null = null;

async function fetchFor(userId: number) {
  try {
    const value = await supportApi.options();
    if (loadedFor === userId) options.value = value;
  } catch {
    if (loadedFor === userId) options.value = null;
  }
}

export function useSupportOptions() {
  /** Loads the options for this account unless already loaded; null (signed out) clears them. */
  function ensure(userId: number | null | undefined): Promise<void> {
    if (!userId) {
      loadedFor = null;
      options.value = null;
      return Promise.resolve();
    }
    if (loadedFor === userId && pending) return pending;
    loadedFor = userId;
    options.value = null;
    pending = fetchFor(userId);
    return pending;
  }

  /** Reloads after a change (a concern sent, the Rules page saved). */
  function refresh(): Promise<void> {
    if (!loadedFor) return Promise.resolve();
    pending = fetchFor(loadedFor);
    return pending;
  }

  return { options: readonly(options), ensure, refresh };
}
