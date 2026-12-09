/**
 * ERS moved from the Render address to erf.mdmpi.com.ph (2026-12-09): only there do Safari and iPhone keep the
 * sign-in cookies, since the page and the API (sr.mdmpi.com.ph) are then one site. The old address shows a notice.
 */
export const SITE_ADDRESS = 'erf.mdmpi.com.ph';
const OLD_HOSTS = ['ersystemthreepointzero.onrender.com'];

export const isOldSiteAddress = OLD_HOSTS.includes(window.location.hostname);

/** The same page on the new address, so a link from an old email still lands on its report. */
export function newSiteUrl(): string {
  const { pathname, search, hash } = window.location;
  return `https://${SITE_ADDRESS}${pathname}${search}${hash}`;
}
