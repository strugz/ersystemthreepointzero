// In-memory cache for lookups that every editor or list opens but that rarely change (fare modes, toll gates, departments,
// Work With people, the user's vehicle and rates, Finance's credit schedule). Concurrent calls for one key share a single request, a failed
// request is not kept, and entries expire so another user's change shows within minutes. Nothing goes to
// storage: rates and the vehicle are personal. The server still validates every save, so a stale entry only
// affects pre-filled values and pick lists. Callers must treat cached values as read-only.

/** Groups a mutation clears. A key is `<tag>` or `<tag>:<variant>` (e.g. rates per date and department). */
export type LookupTag = 'departments' | 'fare-modes' | 'document-types' | 'toll-gates' | 'toll-rates' | 'work-with' | 'my-vehicle' | 'my-rates' | 'credit-schedule';

const TTL_MS = 10 * 60 * 1000;

interface Entry {
  expires: number;
  value: Promise<unknown>;
}

const entries = new Map<string, Entry>();

const tagOf = (key: string) => key.split(':', 1)[0];

/** The cached value for `key`, loading it once with `load` when missing or expired. */
export function cachedLookup<T>(tag: LookupTag, variant: string | undefined, load: () => Promise<T>): Promise<T> {
  const key = variant ? `${tag}:${variant}` : tag;
  const now = Date.now();
  const hit = entries.get(key);
  if (hit && hit.expires > now) return hit.value as Promise<T>;

  const value = load();
  const entry: Entry = { expires: now + TTL_MS, value };
  entries.set(key, entry);
  value.catch(() => {
    // Only drop the entry this call created; a newer one may already have replaced it.
    if (entries.get(key) === entry) entries.delete(key);
  });
  return value;
}

/** Stores a value the server just returned (e.g. after saving it), so the next read needs no request. */
export function primeLookup<T>(tag: LookupTag, value: T): void {
  entries.set(tag, { expires: Date.now() + TTL_MS, value: Promise.resolve(value) });
}

/** Drops every entry of the given tags, for a mutation that changes them. */
export function invalidateLookups(...tags: LookupTag[]): void {
  for (const key of [...entries.keys()]) {
    if (tags.includes(tagOf(key) as LookupTag)) entries.delete(key);
  }
}

/** Drops everything, on sign-in and sign-out, so one account never sees another's lookups. */
export function clearLookupCache(): void {
  entries.clear();
}
