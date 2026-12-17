import type { ConcernCategory } from '@/shared/concernCategories';

export type ConcernStatus = 'Open' | 'Closed';

/** Mine: my own concerns. Open and Closed: the concerns I answer (Rules page recipient) or view (System Administrator). */
export type ConcernListView = 'Mine' | 'Open' | 'Closed';

/** The IMS office line for the sign-in page; both null while Contact IMS is off. */
export interface SupportContact {
  officePhone: string | null;
  officeHours: string | null;
}

export interface SupportOptions {
  enabled: boolean;
  officePhone: string | null;
  officeHours: string | null;
  /** A recipient on the Rules page: replies to and closes concerns. */
  canAnswer: boolean;
  dailyLimit: number;
  sentLast24Hours: number;
  /** Sees the Open and Closed lists: a recipient, or the System Administrator (view only unless also a recipient). */
  canView: boolean;
}

export interface SubmitConcernInput {
  category: ConcernCategory;
  subject: string;
  message: string;
  reportId: string | null;
  page: string | null;
  appVersion: string | null;
}

export interface ConcernListItem {
  id: number;
  referenceNo: string;
  category: ConcernCategory;
  subject: string;
  status: ConcernStatus;
  senderName: string;
  reportReferenceNo: string | null;
  replyCount: number;
  createdAt: string;
  lastReplyAt: string | null;
}

export interface ConcernReply {
  id: number;
  authorName: string;
  fromSender: boolean;
  message: string;
  createdAt: string;
}

/** One message sent about the concern: counts and status only. */
export interface ConcernDelivery {
  eventKey: string;
  channel: 'SMS' | 'Email' | 'FWMS';
  audience: 'Recipients' | 'Sender';
  status: 'Sending' | 'Sent' | 'Failed' | 'Unconfirmed' | 'Skipped';
  recipientCount: number;
  sentAt: string | null;
}

export interface Concern {
  id: number;
  referenceNo: string;
  category: ConcernCategory;
  subject: string;
  message: string;
  status: ConcernStatus;
  senderName: string;
  senderPosition: string | null;
  isMine: boolean;
  reportId: string | null;
  reportReferenceNo: string | null;
  page: string | null;
  appVersion: string | null;
  createdAt: string;
  closedAt: string | null;
  closedByName: string | null;
  canAnswer: boolean;
  replies: ConcernReply[];
  deliveries: ConcernDelivery[];
  /** FWMS TTP no. once the closed concern is recorded there; IMS only. */
  fwmsTtpNo: string | null;
  /** Closed, no TTP no. yet, FWMS set up and the viewer answers it: Record in FWMS is offered. */
  canRecordInFwms: boolean;
  /** IMS view: page, ERS version, messages sent and TTP no. (recipients and the System Administrator). */
  showImsDetails: boolean;
}

/** One of the sender's own reports, offered in the form. */
export interface ConcernReportOption {
  id: string;
  title: string;
  subtitle?: string;
}
