// Mirrors the Finance contracts in ERFWeb.Application.Features.Approvals. Enums travel as strings.
import type { FinanceStatus, ReportType } from '@/features/expenses/types';
import type { CreditWeek, Weekday } from '@/shared/creditSchedule';

export interface FinanceQueueItem {
  reportId: string;
  referenceNo: string | null;
  employeeUserId: number;
  employeeName: string;
  departmentName: string | null;
  reportType: ReportType;
  purpose: string | null;
  totalAmount: number;
  approvedAt: string | null;
  status: FinanceStatus;
  remarks: string | null;
  receivedByName: string | null;
  receivedAt: string | null;
  clearedByName: string | null;
  clearedAt: string | null;
  followUpCount: number;
  lastFollowUpAt: string | null;
  attachmentCount: number;
  daysSinceApproval: number;
  /** Finance never processes its own report; the API refuses it too. */
  isOwnReport: boolean;
  rowVersion: number;
  /** Unresolved verification requests; clearance waits until there are none. */
  openVerifications: number;
  /** A Not verified finding waits for Finance to query Level 2. */
  needsQuery: boolean;
  /** Filed after the old weekly cutoff while that rule flagged late reports; no longer set. */
  filedLate?: boolean;
  /** Credit day (yyyy-MM-dd) set at full approval from the credit schedule; null before it or while it is off. */
  creditDate?: string | null;
}

/** A holiday week: that week's last approval date and time; the credit day stays. */
export interface CutoffOverride {
  creditDate: string;
  cutoffDate: string;
  /** "HH:mm" */
  cutoffTime: string;
  note: string | null;
}

/** Finance's weekly credit schedule (Domain CreditSchedule). */
export interface CreditSchedule {
  enabled: boolean;
  creditWeekday: Weekday;
  /** On or before the credit day, in the same week. */
  cutoffWeekday: Weekday;
  /** "HH:mm", Philippine time. */
  cutoffTime: string;
  overrides: CutoffOverride[];
}

export interface CreditScheduleResponse {
  schedule: CreditSchedule;
  upcoming: CreditWeek[];
  /** False while the schedule still comes from the old Rules page cutoff. */
  isSaved: boolean;
  updatedAt: string | null;
  updatedByName: string | null;
}

/** What every signed-in user sees. */
export interface CreditScheduleView {
  enabled: boolean;
  creditWeekday: Weekday;
  /** "Wednesday 12:00 PM" */
  regularCutoffText: string;
  weeks: CreditWeek[];
}

export interface FinanceQueueQuery {
  page: number;
  pageSize: number;
  status?: FinanceStatus;
  search?: string;
  /** Leave out reports already cleared for payment (the default). */
  openOnly: boolean;
}

/** The receipt statuses Finance records; clearing for payment is its own action. */
export type ReceiptStatus = Exclude<FinanceStatus, 'ClearedForPayment'>;

export type AgingBucket = 'Days0To7' | 'Days8To15' | 'Days16To30' | 'Days31To60' | 'Over60Days';

export interface FinanceAgingBucket {
  bucket: AgingBucket;
  label: string;
  count: number;
  amount: number;
}

/** Open queue items (not cleared for payment) by days since final approval. */
export interface FinanceAging {
  asOf: string;
  buckets: FinanceAgingBucket[];
  count: number;
  amount: number;
  items: FinanceQueueItem[];
}

// Mirrors ERFWeb.Application.Features.Administration.SignatureApprovalContracts (signature review).

/** Where a signature image stands: none on file, waiting for Finance, or approved to print on the R47. */
export type SignatureReviewStatus = 'None' | 'Pending' | 'Approved';

/** One person's signature image in Finance's review list. */
export interface SignatureReviewItem {
  userId: number;
  fullName: string;
  departmentName: string | null;
  status: SignatureReviewStatus;
  /** The upload Finance reviews; sent back so a replaced image is never approved unseen (409). */
  uploadedAt: string | null;
  approvedAt: string | null;
  approvedByName: string | null;
}
