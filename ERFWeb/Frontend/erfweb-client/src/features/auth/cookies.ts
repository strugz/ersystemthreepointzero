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
 * The antiforgery check refused sign-in even after the client's retry with a fresh token. A blocked cookie causes
 * this, but so does a server-side problem (e.g. changed keys), and the SPA cannot read the API's cookie to tell
 * them apart, so this is not proof that cookies are blocked.
 */
export function isAntiforgeryRefused(err: unknown): boolean {
  return err instanceof ApiError && err.code === 'antiforgery_validation_failed';
}
