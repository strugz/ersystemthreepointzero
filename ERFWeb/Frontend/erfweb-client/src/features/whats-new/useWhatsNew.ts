import { ref } from 'vue';
import { APP_VERSION } from '@/shared/appVersion';
import { slidesFor } from '@/features/whats-new/releases';
import type { WhatsNewItem } from '@/features/whats-new/releases';

// Module scope: each page mounts its own layout, so the tour is worked out once per user per page load. When browser
// storage is blocked (private window) it therefore shows once per page load.
const open = ref(false);
const slides = ref<WhatsNewItem[]>([]);
let resolvedFor: number | null = null;
let storageKey = '';

function remember() {
  try {
    localStorage.setItem(storageKey, APP_VERSION);
  } catch {
    // Storage blocked: the tour shows again on the next page load.
  }
}

/** The last version seen is kept per user in this browser (`erfweb.whatsNew.<userId>`), like the daily quote. */
export function useWhatsNew(userId: number, roles: readonly string[]) {
  if (resolvedFor !== userId) {
    resolvedFor = userId;
    storageKey = `erfweb.whatsNew.${userId}`;
    let lastSeen: string | null = null;
    try {
      lastSeen = localStorage.getItem(storageKey);
    } catch {
      // Storage blocked: treated as a browser that has seen nothing.
    }
    slides.value = slidesFor(lastSeen, APP_VERSION, roles);
    open.value = slides.value.length > 0;
    // Nothing for this user's roles: this version counts as seen.
    if (!open.value) remember();
  }

  function finish() {
    remember();
    open.value = false;
  }

  return { open, slides, finish };
}
