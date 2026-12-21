import type { UserRole } from '@/features/auth/types';
import type { ConcernCategory } from '@/shared/concernCategories';

export type RoleGrantStatus = 'Active' | 'Revoked';

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

// ---- users ------------------------------------------------------------------

export type UserSort = 'fullname' | 'username' | 'department' | 'created';
export type SortDirection = 'Asc' | 'Desc';

export interface UserListQuery {
  page: number;
  pageSize: number;
  sort?: UserSort;
  direction?: SortDirection;
  search?: string;
  departmentId?: number;
  role?: UserRole;
  isActive?: boolean;
}

export interface UserListItem {
  id: number;
  username: string;
  fullName: string;
  position: string | null;
  jobGrade: string | null;
  email: string | null;
  mobileNo: string | null;
  departmentId: number | null;
  departmentName: string | null;
  isActive: boolean;
  hasSignature: boolean;
  workWithEnabled: boolean;
  createdAt: string;
  activeRoles: UserRole[];
}

export interface RoleGrant {
  role: UserRole;
  status: RoleGrantStatus;
  grantedByUserId: number | null;
  grantedByName: string | null;
  grantedAt: string | null;
  countersignedByUserId: number | null;
  countersignedByName: string | null;
  countersignedAt: string | null;
  revokedByUserId: number | null;
  revokedByName: string | null;
  revokedAt: string | null;
  isBootstrap: boolean;
  note: string | null;
  rowVersion: number;
}

export interface UserDetail {
  id: number;
  username: string;
  fullName: string;
  position: string | null;
  jobGrade: string | null;
  email: string | null;
  mobileNo: string | null;
  departmentId: number | null;
  departmentName: string | null;
  costCenterId: number | null;
  isActive: boolean;
  hasSignature: boolean;
  workWithEnabled: boolean;
  createdAt: string;
  coolingPeriodElapsed: boolean;
  roleGrants: RoleGrant[];
  rowVersion: number;
  /** The linked CRM employee ID, e.g. CNT-001; null while unlinked. */
  crmEmployeeId: string | null;
  /** This employee's own R47 REVIEWED BY; null follows the department. Absent from an older API. */
  r47ReviewedBy?: string | null;
  /** Finance's approval of the signature on file; the R47 prints it only once Approved. Absent from an older API. */
  signatureStatus?: SignatureStatus;
  signatureApprovedAt?: string | null;
  signatureApprovedByName?: string | null;
  /** Has a company fleet card: Gas only for the fleet card reasons (Finance rules). Absent from an older API. */
  hasFleetCard?: boolean;
  /** May charge a report to one of otherDepartments, whose signatories then approve it. Absent from an older API. */
  multiDepartmentEnabled?: boolean;
  otherDepartments?: { id: number; name: string }[];
  /** The collector's MDMPI.App (Firebase) username for the Field calendar; null when unlinked. Absent from an older API. */
  mdmpiAppUsername?: string | null;
}

/** Where a signature image stands: none on file, waiting for Finance, or approved to print on the R47. */
export type SignatureStatus = 'None' | 'Pending' | 'Approved';

/** The R47 signature rule: approved images with an ELECTRONIC SIGNATURE watermark, or status lines only. */
export type R47SignatureMode = 'ESignature' | 'StatusOnly';

/** The PDF library that draws the R47. */
export type R47PdfEngine = 'QuestPdf' | 'PdfSharp';

/** The R47 format set on the Rules page (Domain R47Format). */
export interface R47Format {
  engine: R47PdfEngine;
  companyName: string;
  companyShortName: string;
  title: string;
  documentCode: string;
  effectivityDate: string;
  revisionNo: string;
}

/**
 * The R47 layout set in the R47 designer (Domain R47Design): sizes in points on a US Letter landscape
 * page, colours as #RRGGBB, and the fixed texts. The 13 grid columns fill the width between the margins.
 */
export interface R47Design {
  marginLeft: number;
  marginRight: number;
  marginTop: number;
  headerHeight: number;
  logoWidth: number;
  documentCodeWidth: number;
  pageNoWidth: number;
  companyNameSize: number;
  titleSize: number;
  infoLabelSize: number;
  infoValueSize: number;
  dateStampHeight: number;
  employeeLineHeight: number;
  employeeLabelWidth: number;
  gridColumns: number[];
  gridHeadingHeight: number;
  gridSubHeadingHeight: number;
  singleRowHeight: number;
  detailHeight: number;
  totalsRowHeight: number;
  grandTotalRowHeight: number;
  cashAdvanceWidth: number;
  cashAdvanceRowHeight: number;
  reconLineHeight: number;
  footerHeight: number;
  footerLeftWidth: number;
  bodySize: number;
  smallSize: number;
  gridTextSize: number;
  amountSize: number;
  labelColor: string;
  noteColor: string;
  promiseText: string;
  /** How the promise lines sit in their box; Left is the Crystal form. */
  promiseAlign: 'Left' | 'Center';
  revolvingFundText: string;
  balanceNoteText: string;
}

/** The layout printing now, the standard form, and whether a layout was saved (else the standard form prints). */
export interface R47DesignState {
  design: R47Design;
  standard: R47Design;
  isSaved: boolean;
  updatedAt: string | null;
  updatedByName: string | null;
}

/**
 * Preview of an unsaved layout on the built-in sample report or a picked report (drafts included);
 * a null engine uses the one set on the Rules page.
 */
export interface R47DesignPreviewInput {
  sample: boolean;
  reportId: string | null;
  design: R47Design;
  engine: R47PdfEngine | null;
}

/** A report the designer can preview on; referenceNo is null until the report is filed. */
export interface R47PreviewReport {
  id: string;
  referenceNo: string | null;
  employeeName: string;
  purpose: string | null;
  /** The report's workflow status (ReportStatus on the server). */
  status: string;
  updatedAt: string;
}

/** Profile fields shared by create and edit. */
export interface UserProfileInput {
  fullName: string;
  position: string | null;
  jobGrade: string | null;
  email: string | null;
  mobileNo: string | null;
  departmentId: number | null;
  costCenterId: number | null;
  workWithEnabled: boolean;
  crmEmployeeId: string | null;
  /** Empty string clears it back to the department's reviewer. */
  r47ReviewedBy: string;
  hasFleetCard: boolean;
  multiDepartmentEnabled: boolean;
  /** Kept while the switch is off, so switching it back on restores them. */
  otherDepartmentIds: number[];
  /** Empty string removes the MDMPI.App link. */
  mdmpiAppUsername: string;
}

/** A collector MDMPI.App has Collection activity for; linkedToUsername names the ERFWeb account already linked. */
/** A collector's name, mobile and email from MDMPI.App's Firebase, to prefill the user form; any may be null. */
export interface MdmpiAppUserProfile {
  fullName: string | null;
  mobileNo: string | null;
  email: string | null;
}

export interface MdmpiAppCollector {
  username: string;
  name: string | null;
  lastActivityOn: string | null;
  linkedToUsername: string | null;
}

/** A CRM user from the CRM employee lookup; only employeeId is stored, the rest is for display. */
export interface CrmEmployee {
  employeeId: string;
  firstName: string | null;
  middleName: string | null;
  lastName: string | null;
  nickname: string | null;
  fullName: string | null;
  department: string | null;
  section: string | null;
  /** Which CRM activities the person files: Sales, PS, TSG. */
  workflows: string[];
  isActive: boolean;
  /** Mobile number on file in the CRM; null when the CRM does not send one. */
  mobileNo: string | null;
}

export interface CreateUserInput extends UserProfileInput {
  username: string;
  password: string;
}

export interface UpdateUserInput extends UserProfileInput {
  rowVersion: number;
}

export interface SetActiveInput {
  isActive: boolean;
  rowVersion: number;
}

export interface GrantRoleInput {
  role: UserRole;
  note?: string | null;
}

export interface RoleActionInput {
  note?: string | null;
  rowVersion: number;
}

// ---- master data --------------------------------------------------------------

export interface Department {
  id: number;
  code: string | null;
  name: string;
  isActive: boolean;
  rowVersion: number;
  /** The department's own R47 REVIEWED BY; null prints the Rules default. Absent from an older API. */
  reviewedBy?: string | null;
}

export interface DepartmentInput {
  code: string | null;
  name: string;
  isActive: boolean;
  rowVersion?: number;
  /** Empty string clears it back to the Rules default. */
  reviewedBy: string;
}

/** A cost center's overall budget for one calendar year. */
export interface CostCenterBudget {
  year: number;
  amount: number;
}

export interface CostCenter {
  id: number;
  code: string;
  name: string;
  departmentId: number | null;
  departmentName: string | null;
  isActive: boolean;
  rowVersion: number;
  /** Newest year first. */
  budgets: CostCenterBudget[];
}

export interface CostCenterInput {
  code: string;
  name: string;
  /** Required by the API: a cost center is one department's. */
  departmentId: number | null;
  isActive: boolean;
  rowVersion?: number;
  /** Years to set or clear (amount null clears); years left out keep their budget. */
  budgets?: { year: number; amount: number | null }[];
}

export interface Currency {
  code: string;
  name: string;
  isDefault: boolean;
  isActive: boolean;
  rowVersion: number;
}

export interface CurrencyInput {
  code: string;
  name: string;
  isDefault: boolean;
  isActive: boolean;
  rowVersion?: number;
}

export interface Site {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  rowVersion: number;
}

export interface SiteInput {
  code: string;
  name: string;
  isActive: boolean;
  rowVersion?: number;
}

/** A job grade; users and Grade rate assignments store the code, which never changes. */
export interface JobGrade {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
  rowVersion: number;
}

export interface JobGradeInput {
  code: string;
  name: string;
  isActive: boolean;
  rowVersion?: number;
}

/** A "This file is a" upload type. Built-in types are the ones the Finance rules check: the code is fixed and they stay active. */
export interface DocumentType {
  id: number;
  code: string;
  name: string;
  hint: string | null;
  sortOrder: number;
  isBuiltIn: boolean;
  isActive: boolean;
  rowVersion: number;
}

export interface DocumentTypeInput {
  code: string;
  name: string;
  hint: string | null;
  sortOrder: number;
  isActive: boolean;
  rowVersion?: number;
}

/** A toll gate suggested as Entry or Exit on Toll legs; one row per gate per expressway. */
export interface TollGate {
  id: number;
  expressway: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
  rowVersion: number;
}

/** A Class 1 toll matrix fare, filled in on Toll legs with that route (either direction) from its effective date. */
export interface TollRate {
  id: number;
  expressway: string;
  entryGate: string;
  exitGate: string;
  amount: number;
  effectiveFrom: string;
  isActive: boolean;
  rowVersion: number;
}

export interface TollRateInput {
  expressway: string;
  entryGate: string;
  exitGate: string;
  amount: number;
  effectiveFrom: string | null;
  isActive: boolean;
  rowVersion?: number;
}

export interface TollGateInput {
  expressway: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
  rowVersion?: number;
}

/** How a fare leg was travelled (Taxi, Grab, Jeepney, ...); "Others" asks the employee to type the mode. */
export interface FareMode {
  id: number;
  code: string;
  name: string;
  sortOrder: number;
  receiptExpected: boolean;
  requiresDetail: boolean;
  legacyFareId: number | null;
  isActive: boolean;
  rowVersion: number;
}

export interface FareModeInput {
  code: string;
  name: string;
  sortOrder: number;
  receiptExpected: boolean;
  requiresDetail: boolean;
  legacyFareId: number | null;
  isActive: boolean;
  rowVersion?: number;
}

export interface ExpenseCategoryInfo {
  category: string;
  label: string;
  r47Column: string;
}

// ---- settings -----------------------------------------------------------------

/** The Rules page tabs. */
export type RulesSection = 'approvals' | 'filing' | 'r47' | 'access';

/** Which Rules tab holds a settings field (server field names, camelCase), so a save error opens its tab. */
export function rulesSectionOf(field: string): RulesSection {
  const f = field.charAt(0).toLowerCase() + field.slice(1);
  if (/^(level2|slaDays|escalation)/.test(f)) return 'approvals';
  if (/^(filingCutoff|receiptRequired|coolingPeriod|financeRules)/.test(f)) return 'filing';
  if (f.startsWith('r47')) return 'r47';
  return 'access';
}

export type CutoffWeekday = 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday';
export type LateFilingHandling = 'NoticeOnly' | 'FlagForFinance';
export type LodgingRateBasis = 'RateProfile' | 'Flat';
/** How Gas and Vehicle emergency purchase lines are verified: a verifier after approval, a document before filing, both, or neither. */
export type CategoryVerification = 'None' | 'Person' | 'Document' | 'Both';
/** What a Work With tag stops the tagged employee claiming that date: the same meals, or every expense. */
export type WorkWithScope = 'MealsOnly' | 'AllExpenses';

/** Finance rules (Rules page, one JSON row on the server). Each rule answers an open Finance question. */
export interface FinanceRules {
  /** Show the weekly processing cutoff notice when filing. */
  cutoffEnabled: boolean;
  /** Last weekday on which a report still makes this Friday's processing. */
  cutoffWeekday: CutoffWeekday;
  /** Local time on that weekday, "HH:mm". */
  cutoffTime: string;
  lateHandling: LateFilingHandling;
  /** Employees may claim Sponsorship; filing needs an Activity Request Form when required. */
  sponsorshipEnabled: boolean;
  sponsorshipRequiresDocument: boolean;
  /** Employees may claim Demo; filing needs an ISO attendance sheet when required. */
  demoEnabled: boolean;
  demoRequiresDocument: boolean;
  /** Document code of the attendance sheet (R94); an upload must show it or the employee confirms it. */
  demoFormCode: string;
  /** A Representation line needs the food or meal receipt attached first. */
  representationRequiresDocument: boolean;
  /** Employees may claim Lodging (per night × nights). */
  lodgingEnabled: boolean;
  /** Where the per-night rate comes from: the claimant's rate profile or one flat amount. */
  lodgingRateBasis: LodgingRateBasis;
  lodgingFlatRate: number;
  /** A per-night amount above the rate is refused; no rate set means no cap. */
  lodgingCapAtRate: boolean;
  /** A Lodging line needs the official receipt from the hotel or lodging attached first. */
  lodgingRequiresDocument: boolean;
  gasEnabled: boolean;
  gasVerification: CategoryVerification;
  vehicleEmergencyEnabled: boolean;
  vehicleEmergencyVerification: CategoryVerification;
  /** Code an uploaded Job Order (JO) must show, e.g. R42; a photo or scan needs the employee's confirmation. */
  jobOrderFormCode: string;
  /** A filed Work With tag stops the tagged employee claiming what the filer is liable for. */
  workWithMealsEnabled: boolean;
  workWithScope: WorkWithScope;
  /** An employee with a fleet card claims Gas only for one of the fleet card reasons. */
  fleetCardRuleEnabled: boolean;
  fleetCardGasReasons: string[];
  /** Fleet card holders may also type another reason (the list is then only suggested). */
  fleetCardOtherReasonAllowed: boolean;
}

export interface SystemSettingsInput {
  level2ThresholdAmount: number;
  level2AlwaysRequired: boolean;
  slaDaysLevel1: number;
  slaDaysLevel2: number;
  escalationAfterDays: number;
  filingCutoffDays: number;
  receiptRequiredAboveAmount: number;
  coolingPeriodDays: number;
  emailNotificationsEnabled: boolean;
  smsNotificationsEnabled: boolean;
  notificationFromAddress: string | null;
  /** Company email domains for the account form; the first is the default. */
  emailDomains: string[];
  /** Printed in REVIEWED BY on the R47 when the department has no reviewer of its own. */
  r47ReviewedBy: string;
  r47SignatureMode: R47SignatureMode;
  /** The R47 format: PDF library and header details. Values never saved show the server's R47Report settings. */
  r47Format: R47Format;
  /** Failed sign-ins in a row that lock a username (3 to 20). */
  loginMaxFailedAttempts: number;
  /** Minutes a locked username stays locked (1 to 1440). */
  loginLockoutMinutes: number;
  financeRules: FinanceRules;
  multiDepartment: MultiDepartmentSettings;
  supportConcerns: SupportConcernRouting;
  visminCopy: VisminCopy;
}

/** Who gets a copy (SMS and email, R47 attached, no link) when a report marked VISMIN is fully approved. */
export interface VisminCopy {
  enabled: boolean;
  recipientUserIds: number[];
}

/** One account that receives Contact IMS concerns, by SMS, email or both, for some or all categories. */
export interface SupportRecipient {
  userId: number;
  sms: boolean;
  email: boolean;
  /** Empty: every category. */
  categories: ConcernCategory[];
}

/** Contact IMS (Rules page, one JSON row on the server). */
export interface SupportConcernRouting {
  enabled: boolean;
  recipients: SupportRecipient[];
  /** Send the sender an "IMS received your concern" SMS and email. */
  confirmToSender: boolean;
  /** Concerns one user may send in 24 hours (1 to 20). */
  dailyLimitPerUser: number;
  /** Shown on the form and the sign-in page. */
  officePhone: string;
  officeHours: string;
}

/** Reports charged to another department (for accounts allowed to on the user form). */
export interface MultiDepartmentSettings {
  /** DepartmentWins: a by-name signatory signs only main-department reports. ByNameWins: every report. */
  byName: 'DepartmentWins' | 'ByNameWins';
  /** Whose rate profiles apply to such a report. */
  rates: 'MainDepartment' | 'ReportDepartment';
}

export interface SystemSettings extends SystemSettingsInput {
  updatedAt: string | null;
  updatedByName: string | null;
}

// ---- SLA reminders ------------------------------------------------------------

/** The daily SLA reminder job, from the server's Reminders settings and its last recorded run. */
export interface ReminderStatus {
  enabled: boolean;
  /** "HH:mm", business time zone, working days only. */
  runAt: string;
  emailConfigured: boolean;
  smsConfigured: boolean;
  nextRunAt: string | null;
  lastRun: ReminderLastRun | null;
}

/** What the Finance summary would cover now (fully approved reports whose receipts are still Pending). */
export interface FinancePendingNoticePreview {
  reports: number;
  financeUsers: number;
  withMobile: number;
  withEmail: number;
  smsConfigured: boolean;
  emailConfigured: boolean;
}

export type FinanceNoticeChannelOutcome = 'Sent' | 'Failed' | 'Unconfirmed' | 'NotConfigured' | 'NoRecipients' | 'NothingToSend';

export interface FinancePendingNoticeResult {
  reports: number;
  sms: FinanceNoticeChannelOutcome;
  email: FinanceNoticeChannelOutcome;
}

export interface ReminderLastRun {
  at: string;
  /** False when the run stopped on an error; the counts are then null. */
  succeeded: boolean;
  stepsWaiting: number | null;
  sent: number | null;
  failed: number | null;
  skipped: number | null;
}

// ---- audit --------------------------------------------------------------------

export interface AuditQuery {
  page: number;
  pageSize: number;
  direction?: SortDirection;
  event?: string;
  actorUserId?: number;
  /** ISO date (yyyy-MM-dd) bounds, inclusive. */
  from?: string;
  to?: string;
  administrationOnly?: boolean;
}

export interface AuditEntry {
  id: number;
  event: string;
  actorUserId: number | null;
  actorName: string | null;
  reportId: string | null;
  occurredAt: string;
  /** JSON document serialized as a string. */
  detail: string | null;
  correlationId: string | null;
}
