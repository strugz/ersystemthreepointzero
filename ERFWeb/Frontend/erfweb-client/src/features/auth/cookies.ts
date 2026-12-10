import { ApiError } from '@/shared/api/client';

/** The browser refuses all cookies (e.g. "Block all cookies"); ERS cannot sign anyone in then. */
export const cookiesDisabled = (): boolean => typeof navigator !== 'undefined' && navigator.cookieEnabled === false;

/** Sign-in worked, but the browser did not keep the session cookie, so the next call was signed out. */
export class CookiesBlockedError extends Error {
  constructor() {
    super('The browser did not keep the sign-in cookie.');
    this.name = 'CookiesBlockedError';
  }
}

/**
 * A sign-in failure caused by the browser dropping ERS's cookies: the session cookie did not stick, or the
 * antiforgery cookie never came back (the client already retried once with a fresh token, so a second
 * refusal means the cookie is not being stored).
 */
export function isCookiesBlocked(err: unknown): boolean {
  return err instanceof CookiesBlockedError || (err instanceof ApiError && err.code === 'antiforgery_validation_failed');
}
