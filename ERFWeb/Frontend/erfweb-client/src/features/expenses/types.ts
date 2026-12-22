// Mirrors ERFWeb.Application.Features.Expenses contracts. Enums travel as strings.
import type { VerificationPanel } from '@/features/verification/types';
import type { CreditWeek } from '@/shared/creditSchedule';

export type ReportType = 'RevolvingFund' | 'CashAdvanceLiquidation' | 'Reimbursement';
export type ReportStatus = 'New' | 'ForApproval' | 'Returned' | 'Approved' | 'Rejected';
export type ApprovalStatus = 'Pending' | 'Approved' | 'Returned' | 'Superseded' | 'Rejected' | 'Overridden';
export type FinanceStatus = 'Pending' | 'ReceiptsIncomplete' | 'ReceiptsReceived' | 'ClearedForPayment';
export type ExpenseType = 'Local' | 'Foreign';
export type ExpenseCategory = 'Meals' | 'Transportation' | 'Toll' | 'Parking' | 'Others' | 'Representation' | 'Sponsorship' | 'Demo' | 'Lodging' | 'Gas' | 'VehicleEmergency';

/**
 * The code of what an uploaded file is (Master data -> Document types). The Finance rules check the built-in codes:
 * Sponsorship, Demo, Representation, Lodging (and Gas, Vehicle emergency purchase by Finance rule) lines need their
 * document attached first. Types the System Administrator adds are labels only.
 */
export type AttachmentDocumentType = string;

/** An active "This file is a" choice, in display order. */
export interface DocumentTypeOption {
  code: AttachmentDocumentType;
  name: string;
  hint: string | null;
}
/** How an ISO attendance sheet matched the Demo form code (R94): found in the PDF text, or confirmed by the employee. */
export type FormCodeCheck = 'Found' | 'Confirmed';

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface ExpenseReportListItem {
  id: string;
  referenceNo: string | null;
  reportType: ReportType;
  purpose: string | null;
  dateFrom: string | null;
  dateTo: string | null;
  status: ReportStatus;
  totalAmount: number;
  lineCount: number;
  filedAt: string | null;
  updatedAt: string;
}

/** One row of the CASH ADVANCE RECEIVED block. Only a Liquidation of Cash Advance carries them. */
export interface CashAdvanceLine {
  id: number;
  advanceDate: string | null;
  referenceDocument: string | null;
  referenceNo: string | null;
  amount: number;
  rowVersion: number;
}

export interface SaveCashAdvanceLineInput {
  advanceDate: string | null;
  referenceDocument: string | null;
  referenceNo: string | null;
  amount: number;
  rowVersion: number | null;
}

export interface ExpenseMealItem {
  mealType: string;
  paidFor: string | null;
  paidEmployeeId: number | null;
}

export interface ExpenseTransportItem {
  fareFrom: string | null;
  fareTo: string | null;
  fareAmount: number;
  /** How the leg was travelled; null on legs saved before fare modes existed. */
  fareModeId: number | null;
  /** The typed mode when the fare mode asks for it ("Others"). */
  fareModeDetail: string | null;
  /** Filled in by the server on the way out; ignored on save. */
  fareModeCode?: string | null;
  fareModeName?: string | null;
  /** A Toll leg's own Invoice/OR no.; not used on Transportation legs. */
  invoiceOrNo?: string | null;
}

/** An active toll gate, suggested as Entry or Exit on Toll legs, in display order. */
export interface TollGateOption {
  expressway: string;
  name: string;
}

/** An active Class 1 toll matrix fare (`effectiveFrom` is YYYY-MM-DD). */
export interface TollRateOption {
  expressway: string;
  entryGate: string;
  exitGate: string;
  amount: number;
  effectiveFrom: string;
}

/** An active fare mode for the fare-leg picker, in display order. */
export interface FareModeOption {
  id: number;
  code: string;
  name: string;
  requiresDetail: boolean;
  receiptExpected: boolean;
}

export interface ExpenseLine {
  id: number;
  transactionDate: string;
  particulars: string | null;
  workWith: string | null;
  invoiceOrNo: string | null;
  expenseType: ExpenseType;
  category: ExpenseCategory;
  amount: number;
  vatAmount: number;
  totalAmount: number;
  location: string | null;
  serviceNumber: string | null;
  instrument: string | null;
  serialNumber: string | null;
  isPerdiem: boolean;
  multiplier: number;
  minusDays: number | null;
  totalDays: number | null;
  computation: string | null;
  remarks: string | null;
  sortOrder: number;
  rowVersion: number;
  meals: ExpenseMealItem[];
  transports: ExpenseTransportItem[];
  /** Set when an approver lowered the line before the first approval. */
  adjustment?: LineAdjustment | null;
  /** The CRM activities (ITI-/SR-) the line was pre-filled from; empty for a line typed by hand. */
  crmActivityIds?: string[] | null;
  /** Finance rules: someone else paid for this meal as Work With, or the person tagged here claimed it too. */
  workWithWarnings?: string[] | null;
}

export interface LineAdjustment {
  originalAmount: number;
  originalTotal: number;
  adjustedByName: string | null;
  adjustedAt: string;
  reason: string | null;
}

export interface ApprovalStep {
  stepOrder: number;
  approverUserId: number;
  approverName: string;
  status: ApprovalStatus;
  actedAt: string | null;
  note: string | null;
  /** Signatory level (1 or 2) snapshotted when the report was filed. */
  level?: number | null;
  /** Set only when a delegate acted on the signatory's behalf. */
  actedByName?: string | null;
}

/** What the viewer may do as an approver; computed by the same rules the API enforces. */
export interface ReviewActions {
  canApprove: boolean;
  canReturn: boolean;
  canReject: boolean;
  canOverride: boolean;
  canAdjustLines: boolean;
}

export interface FinanceSummary {
  status: FinanceStatus;
  remarks: string | null;
  receivedAt: string | null;
  clearedAt: string | null;
  /** A verification request is unresolved, so the report cannot be cleared yet. */
  underVerification?: boolean;
}

export interface Attachment {
  id: number;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedBy: string;
  uploadedAt: string;
  /** Absent from an API older than document types: a receipt. */
  documentType?: AttachmentDocumentType;
  /** Attendance sheets only; absent for sheets uploaded before the R94 check, which no longer count. */
  formCodeCheck?: FormCodeCheck | null;
  /** The type's name on Master data; absent from an older API. */
  documentTypeName?: string | null;
}

export interface ExpenseReportDetail {
  id: string;
  referenceNo: string | null;
  employeeUserId: number;
  employeeName: string;
  reportType: ReportType;
  purpose: string | null;
  dateFrom: string | null;
  dateTo: string | null;
  status: ReportStatus;
  revolvingFundAmount: number;
  currentCycle: number;
  filedAt: string | null;
  approvedAt: string | null;
  cancelNote: string | null;
  createdAt: string;
  updatedAt: string;
  rowVersion: number;
  canEdit: boolean;
  canFile: boolean;
  canReopen: boolean;
  canDelete: boolean;
  totalAmount: number;
  cashAdvanceTotal: number;
  cashAdvances: CashAdvanceLine[];
  lines: ExpenseLine[];
  approvalSteps: ApprovalStep[];
  attachments: Attachment[];
  review?: ReviewActions | null;
  finance?: FinanceSummary | null;
  /** Present when there are requests or the viewer (Finance) may raise one. */
  verification?: VerificationPanel | null;
  /** The report's department: the filed one, else the one it would file under. Absent from an older API. */
  departmentId?: number | null;
  departmentName?: string | null;
  /** The employee charged it to one of their other departments, whose signatories approve it. */
  chargedToOtherDepartment?: boolean;
  /** Marked VISMIN: its full approval is copied to `visminRecipients`. Absent from an older API. */
  isVismin?: boolean;
  /** The active accounts picked for the VISMIN copy. */
  visminRecipients?: CopyRecipient[] | null;
  /** The Rules page lets this employee send the VISMIN copy. */
  sendsVisminCopy?: boolean;
  /** Finance credit day (yyyy-MM-dd) set at full approval from the credit schedule; null before it or while it is off. */
  creditDate?: string | null;
}

export interface FileReportResult {
  reportId: string;
  status: ReportStatus;
  cycle: number;
  nextApproverName: string | null;
}

export interface ReportHeaderInput {
  reportType: ReportType;
  purpose: string | null;
  dateFrom: string | null;
  dateTo: string | null;
  revolvingFundAmount: number;
  /** One of the employee's departments; null on create is the main one, on update keeps the current one. */
  departmentId?: number | null;
  isVismin: boolean;
  /** Who gets the VISMIN copy on full approval. */
  visminRecipientUserIds: number[];
}

export interface CopyRecipient {
  userId: number;
  fullName: string;
}

/** An active account the employee may pick to get the VISMIN copy. */
export interface CopyRecipientOption extends CopyRecipient {
  position: string | null;
  department: string | null;
}

/** A department the employee may charge a report to (main first). */
export interface ReportDepartmentOption {
  id: number;
  code: string | null;
  name: string;
}

export interface SaveExpenseLineInput {
  transactionDate: string;
  particulars: string | null;
  workWith: string | null;
  invoiceOrNo: string | null;
  expenseType: ExpenseType;
  category: ExpenseCategory;
  amount: number;
  vatAmount: number;
  location: string | null;
  serviceNumber: string | null;
  instrument: string | null;
  serialNumber: string | null;
  isPerdiem: boolean;
  multiplier: number;
  minusDays: number | null;
  totalDays: number | null;
  remarks: string | null;
  meals: ExpenseMealItem[];
  transports: ExpenseTransportItem[];
  rowVersion: number | null;
  crmActivityIds: string[];
}

export interface ReportListQuery {
  page: number;
  pageSize: number;
  sort?: string;
  direction?: 'Asc' | 'Desc';
  status?: ReportStatus;
  search?: string;
}

export interface WorkWithOption {
  userId: number;
  fullName: string;
  position: string | null;
  department: string | null;
}

/** The employee's saved issued vehicle; new Gas and Vehicle emergency purchase lines fill it in. Nulls when none is saved. */
export interface MyVehicle {
  model: string | null;
  plateNo: string | null;
}

export interface EmployeeRates {
  transportRate: number;
  breakfastRate: number;
  lunchRate: number;
  dinnerRate: number;
  otMealRate: number;
  /** Per night, from the rate profile or the Finance rules' flat amount; 0 when none is set. */
  lodgingRate: number;
}

export interface FilingReadiness {
  hasSignature: boolean;
  approverCount: number;
  approverNames: string[];
  /** False while a newly created account is still inside the configured cooling period. */
  coolingPeriodElapsed: boolean;
  /** ISO timestamp when the cooling period ends; null once elapsed or when none applies. */
  coolingPeriodEndsAt: string | null;
  /** Why no approval route resolves (missing or ambiguous scope); null when routing is fine. */
  routingProblem: string | null;
  /** The account is linked to the CRM and the server can reach it: the line editor offers CRM activities. */
  crmActivitiesAvailable: boolean;
  /** The nearest Finance credit week whose approval cutoff is ahead; null when the credit schedule is off. A notice only. */
  nextCredit?: CreditWeek | null;
  /** Categories switched off on the Rules page; hidden in the line dialog. */
  unavailableCategories?: ExpenseCategory[] | null;
  /** Categories whose lines need a document attached before filing. */
  requiredDocuments?: RequiredDocument[] | null;
  /** Shown under Work with while someone is tagged; null when the Work With meals rule is off. */
  workWithNotice?: string | null;
  /** The employee has a fleet card: a Gas line's Reason is one of these; null when the rule does not apply. */
  fleetCardGasReasons?: string[] | null;
  /** Fleet card holders may type another reason. */
  fleetCardOtherReasonAllowed?: boolean;
  /** The departments a report may be charged to, main first; more than one only when the account allows it. */
  departments?: ReportDepartmentOption[] | null;
  /** The VISMIN copy is on and lists this employee: Report details offers the VISMIN report switch. */
  canSendVisminCopy?: boolean;
}

export interface RequiredDocument {
  category: ExpenseCategory;
  documentType: AttachmentDocumentType;
  /** e.g. "approved Activity Request Form". */
  label: string;
}

/** One CRM activity (Sales visit ITI- or service report SR-) the employee can pick to pre-fill a line. */
export interface CrmActivityOption {
  activityId: string;
  activityType: string | null;
  /** Completed, Open or Cancelled, as the CRM reports it. */
  status: string | null;
  /** Only Completed activities can be picked; the others are listed so the day is complete. */
  claimable: boolean;
  activityDate: string;
  subject: string | null;
  serviceNumber: string | null;
  customerName: string | null;
  instrumentName: string | null;
  serialNumber: string | null;
  /** Lead (the employee's own) or Companion (listed as work-with). */
  role: string | null;
  /** The other people on the activity, ERFWeb names where linked. */
  workWith: string | null;
  travelOrigin: string | null;
  travelDestination: string | null;
  isOvernight: boolean;
  /** Already on another of the employee's reports (not Rejected); it cannot be claimed here. */
  claimedElsewhere: boolean;
  claimedInReferenceNo: string | null;
  linesInThisReport: number;
}

export interface CrmActivityPickList {
  /** False when the account has no CRM link. */
  linked: boolean;
  /** The day listed (the line's date). */
  date: string;
  items: CrmActivityOption[];
}
