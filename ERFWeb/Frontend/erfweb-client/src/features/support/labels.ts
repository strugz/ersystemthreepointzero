import type { ConcernDelivery, ConcernStatus } from './types';

export const concernStatusLabel: Record<ConcernStatus, string> = {
  Open: 'Open',
  Closed: 'Closed',
};

/** Pill tone per status (classes from main.css). */
export const concernStatusTone: Record<ConcernStatus, string> = {
  Open: 'pill--warning',
  Closed: 'pill--neutral',
};

export const deliveryStatusTone: Record<ConcernDelivery['status'], string> = {
  Sending: 'pill--neutral',
  Sent: 'pill--success',
  Failed: 'pill--error',
  Unconfirmed: 'pill--warning',
  Skipped: 'pill--neutral',
};

/** "SMS to IMS", "Email to the sender", "Recorded in FWMS", … */
export function deliveryLabel(d: ConcernDelivery): string {
  if (d.channel === 'FWMS') return 'Recorded in FWMS';
  const who = d.audience === 'Recipients' ? 'IMS' : 'the sender';
  return `${d.channel} to ${who}`;
}

/** Which step a message was about: the new concern, a reply, or the closing. */
export function deliveryEventLabel(eventKey: string): string {
  if (eventKey === 'new') return 'New concern';
  if (eventKey === 'closed') return 'Closed';
  return 'Reply';
}

/** Longest concern or reply text; same as the server (SupportConcernRules). */
export const CONCERN_MESSAGE_MAX = 2000;
export const CONCERN_SUBJECT_MAX = 120;
