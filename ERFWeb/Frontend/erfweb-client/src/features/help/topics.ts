export type HelpVideoKey = 'intro' | 'filing' | 'approving' | 'finance' | 'verifier' | 'admin';

/**
 * The narrated videos (rebuilt from ERFWeb/Document/help-video, see its README.txt). Each url is a path inside the
 * SPA, built from the base path so a sub-path host still works, or a full https:// URL to a file server or CDN.
 * `hd` is the 1080p copy the player switches to when the viewer picks HD, so it is fetched only then.
 * Raise ?v= whenever a file is replaced under the same name, so browsers fetch the new copy.
 */
export const HELP_VIDEOS: Record<HelpVideoKey, { title: string; url: string; hd: { url: string; size: string } }> = {
  intro: {
    title: 'Introduction',
    url: `${import.meta.env.BASE_URL}help/erfweb-intro-guide.mp4?v=3`,
    hd: { url: `${import.meta.env.BASE_URL}help/erfweb-intro-guide-hd.mp4?v=3`, size: '6.6 MB' },
  },
  filing: {
    title: 'Filing a report',
    url: `${import.meta.env.BASE_URL}help/erfweb-filing-guide.mp4?v=7`,
    hd: { url: `${import.meta.env.BASE_URL}help/erfweb-filing-guide-hd.mp4?v=6`, size: '17.3 MB' },
  },
  approving: {
    title: 'Approving reports',
    url: `${import.meta.env.BASE_URL}help/erfweb-approving-guide.mp4?v=3`,
    hd: { url: `${import.meta.env.BASE_URL}help/erfweb-approving-guide-hd.mp4?v=2`, size: '10.2 MB' },
  },
  finance: {
    title: 'Finance',
    url: `${import.meta.env.BASE_URL}help/erfweb-finance-guide.mp4?v=3`,
    hd: { url: `${import.meta.env.BASE_URL}help/erfweb-finance-guide-hd.mp4?v=3`, size: '6.7 MB' },
  },
  verifier: {
    title: 'Expense Verifier',
    url: `${import.meta.env.BASE_URL}help/erfweb-verifier-guide.mp4?v=2`,
    hd: { url: `${import.meta.env.BASE_URL}help/erfweb-verifier-guide-hd.mp4?v=2`, size: '4.1 MB' },
  },
  admin: {
    title: 'System Administrator',
    url: `${import.meta.env.BASE_URL}help/erfweb-admin-guide.mp4?v=6`,
    hd: { url: `${import.meta.env.BASE_URL}help/erfweb-admin-guide-hd.mp4?v=6`, size: '21.4 MB' },
  },
};

/** A same-site path or an https:// URL plays; anything else (empty, http:, //host, javascript:) counts as no video. */
export function safeVideoUrl(url: string | null | undefined): string | null {
  const u = (url ?? '').trim();
  if (u.startsWith('https://')) return u;
  if (u.startsWith('/') && !u.startsWith('//')) return u;
  const base = import.meta.env.BASE_URL;
  if (base && base !== '/' && u.startsWith(base) && !u.startsWith('//')) return u;
  return null;
}

export interface HelpTopic {
  /** Used in the address (`/help?topic=…`); category topics are `category-<ExpenseCategory>`. */
  id: string;
  video: HelpVideoKey;
  /** Shown as a badge on questions about one signatory level only. */
  level?: 'Level 1' | 'Level 2';
  group: string;
  question: string;
  /** Start time in the video, in seconds (help-video/chapters.json or chapters_approving.json). */
  start: number;
  answer: string[];
  keywords?: string;
}

type TopicEntry = Omit<HelpTopic, 'video'>;

const introTopics: TopicEntry[] = [
  {
    id: 'intro-what',
    group: 'About ERS',
    question: 'What is ERS, and why do we use it?',
    start: 18.3,
    answer: [
      "The Expense Report System (ERS), the company's online expense report system. Its goal is to get your expenses reimbursed and credited to you without delay.",
      'You file online, your approvers are alerted right away, and Finance sees your report the moment it is approved.',
    ],
    keywords: 'what is ers erfweb goal purpose why reimbursement delay',
  },
  {
    id: 'intro-open',
    group: 'About ERS',
    question: 'Where do I open ERS?',
    start: 42.1,
    answer: ['In Chrome or Edge, on your computer or your phone; there is no app to install. Sign in with the account from your administrator.'],
    keywords: 'open browser chrome edge phone app sign in',
  },
  {
    id: 'intro-get',
    group: 'About ERS',
    question: 'What do I get from ERS?',
    start: 57.5,
    answer: [
      'Filing anytime from anywhere, receipt photos with your phone, lines filled from CRM and your rates, a checklist before you file, and a text and email at every step.',
      'Approvers check your receipts on screen, the R47 is generated for you, and every role has a Help video.',
    ],
    keywords: 'benefits features what you get',
  },
  {
    id: 'intro-journey',
    group: 'About ERS',
    question: 'What happens to my report after I file it?',
    start: 85.5,
    answer: [
      'Your Level 1 signatory reviews and approves it, then the Level 2 when the report needs it.',
      'Once the report is fully approved, Finance credits your reimbursement without waiting for the paper. Each next person is told by text and email.',
      'Your signed R47 and original receipts follow; Finance monitors them and clears the report when they are complete.',
    ],
    keywords: 'journey flow steps level 1 level 2 finance credit',
  },
  {
    id: 'intro-employee',
    group: 'Each role',
    question: 'What does the employee do?',
    start: 132.0,
    answer: [
      'Create the report, add a line per expense (or pick it From CRM), upload a photo of every receipt, check the list and file it.',
      'The Filing a report tab explains each step.',
    ],
    keywords: 'employee file report lines receipts',
  },
  {
    id: 'intro-signatories',
    group: 'Each role',
    question: 'What do the signatories do?',
    start: 182.8,
    answer: [
      'Open the report on the Approvals page, check the receipts side by side, and approve it or return it with what must be fixed.',
      'Approve promptly: every day a report waits is a day the employee waits for their money.',
    ],
    keywords: 'signatory approver level 1 level 2 approve return',
  },
  {
    id: 'intro-verifier',
    group: 'Each role',
    question: 'What does the Expense Verifier do?',
    start: 222.0,
    answer: ['Checks the facts of a line when Finance asks, and every Gas or Vehicle emergency purchase line, then records the finding.'],
    keywords: 'expense verifier verification gas vehicle',
  },
  {
    id: 'intro-finance',
    group: 'Each role',
    question: 'What does Finance do?',
    start: 248.4,
    answer: [
      'Credits your reimbursement once the report is fully approved.',
      'Then receives the signed R47 and the original receipts, records them as received, and clears the report when the paper is complete.',
    ],
    keywords: 'finance credit reimbursement receipts received clear',
  },
  {
    id: 'intro-admin',
    group: 'Each role',
    question: 'What does the System Administrator do?',
    start: 283.8,
    answer: ['Sets up accounts and roles, decides who signs for whom, and keeps the rates and rules up to date.'],
    keywords: 'administrator users scope rates rules',
  },
  {
    id: 'intro-paper',
    group: 'Paper',
    question: 'Is paper still needed?',
    start: 304.2,
    answer: [
      'Yes. After filing, print the R47, sign it, have your manager sign it, and submit it to Finance with all your original receipts.',
      'Uploaded photos do not replace the originals. Your reimbursement is credited once the report is approved, but Finance clears the report only after receiving them, and strictly monitors this step.',
    ],
    keywords: 'paper original receipts printed r47 sign submit online',
  },
  {
    id: 'intro-next',
    group: 'Getting help',
    question: 'What should I watch next, and whom do I contact?',
    start: 347.6,
    answer: [
      'Watch the video for your role on the Help page.',
      'For help with ERS or signing in, contact IMS. For receipts and reimbursements, contact Finance.',
      'To reach IMS from ERS, select Contact IMS at the top of the Help page; their replies come by SMS and email and under Concerns.',
      'To show IMS a problem, open that page and select Report a problem at the top: it captures the page and opens the same form. You can also add or paste your own screenshots.',
    ],
    keywords: 'next help contact ims finance support concern',
  },
];

const filingTopics: TopicEntry[] = [
  {
    id: 'sign-in',
    group: 'Getting started',
    question: 'How do I sign in, and what does the Dashboard show?',
    start: 8.4,
    answer: [
      'Open ERFWeb in Chrome or Edge and sign in with the username and password provided by your administrator.',
      'The Dashboard shows your drafts, the reports awaiting approval and any report returned to you.',
    ],
    keywords: 'login password dashboard home',
  },
  {
    id: 'create-report',
    group: 'Getting started',
    question: 'How do I create an expense report?',
    start: 26.0,
    answer: [
      'Select New report.',
      'Select the report type: Reimbursement (the company owes you the full amount), Liquidation of Cash Advance (you received money before your trip) or Replenishment of Revolving Fund.',
      'Enter the Report period, From and To (both required), or pick This week, Last week, This month or Last month. ERFWeb fills in the Purpose, which you may edit.',
      'Select Create report.',
    ],
    keywords: 'new report type reimbursement liquidation revolving fund purpose period',
  },
  {
    id: 'report-department',
    group: 'Getting started',
    question: 'I work for more than one department. How do I file a report for the other one?',
    start: 46.2,
    answer: [
      "On New report (or Edit on Report details before you file), choose the Department this report is for. That department's approvers sign it.",
      'You see the Department field only when your administrator has allowed it for your account; otherwise every report goes to your own department.',
      'If filing says "Filing for other departments is off for your account", change the Department back to your main department.',
    ],
    keywords: 'department other department collection approver multi',
  },
  {
    id: 'report-vismin-copy',
    group: 'Getting started',
    question: 'How do I send a copy of my R47 for a VISMIN report?',
    start: 60.9,
    answer: [
      'On New report (or Edit on Report details before you file), turn on VISMIN report, then pick 1 to 10 people under Send the R47 copy to.',
      'When your report is fully approved, they get a text message and an email with the R47 attached. It is a copy only; your approvers do not change.',
      'You see the VISMIN report switch only when your administrator has set you up to send copies.',
    ],
    keywords: 'vismin visayas mindanao copy r47 send recipients email sms',
  },
  {
    id: 'draft',
    group: 'Getting started',
    question: 'What is a draft report?',
    start: 90.7,
    answer: [
      'A new report is saved as a draft. You may edit it at any time until you file it.',
      'The ERF reference number is assigned only when the report is filed.',
    ],
    keywords: 'draft erf reference number edit',
  },
  {
    id: 'add-line',
    group: 'Expense lines',
    question: 'How do I add an expense line?',
    start: 102.0,
    answer: [
      'Select Add expense line (Add line once the report has lines).',
      'Enter the Date; it must fall within the report period. Leave Local selected, or select Foreign for expenses abroad.',
      'Select the category, then fill in Particulars, Location and, if colleagues were with you, Work with.',
      'Check the Amount and select Add line.',
    ],
    keywords: 'line expense date category particulars location work with amount',
  },
  {
    id: 'after-add-line',
    group: 'Expense lines',
    question: 'What do Go to and Stay on mean after Add line?',
    start: 129.9,
    answer: [
      'The window stays open for your next expense.',
      'Go to moves the next line to the following day; Stay on keeps the same date.',
      'Same visit, other expense starts a new line for the same visit.',
    ],
    keywords: 'next date stay go to line added',
  },
  {
    id: 'same-visit',
    group: 'Expense lines',
    question: 'How do I add another expense from the same visit?',
    start: 306.1,
    answer: [
      'After Add line, select Same visit, other expense.',
      'The date, Local or Foreign, Location, Work with, service details and CRM activities are kept.',
      'Select the new category, enter the Particulars and the Amount (and the Invoice / OR no. and VAT, if any).',
    ],
    keywords: 'same visit copy parking toll another',
  },
  {
    id: 'from-crm',
    group: 'Expense lines',
    question: 'How do I fill a line from my CRM activities?',
    start: 322.3,
    answer: [
      'Before entering any details, select From CRM.',
      'Choose the day, tick each activity the expense covers and select Use activity.',
      'ERFWeb fills in the date, the client as the Location and the service details. You still enter the amount.',
      'An activity marked Already claimed is already on another report.',
      'No From CRM button? Your account is not linked to the CRM yet; ask your administrator.',
    ],
    keywords: 'crm activity service call client visit already claimed',
  },
  {
    id: 'or-vat-service',
    group: 'Expense lines',
    question: 'Where do I enter the OR number, VAT and service details?',
    start: 356.1,
    answer: [
      'Enter the official receipt number in Invoice / OR no.; the VAT amount can be entered only after it.',
      'Under Service details, enter the Instrument, Serial no., Service no. and Remarks. From CRM fills these in for you.',
    ],
    keywords: 'invoice or official receipt vat instrument serial service number remarks',
  },
  {
    id: 'review-lines',
    group: 'Expense lines',
    question: 'How do I edit or remove a line?',
    start: 375.4,
    answer: [
      'Lines appear in the Expense lines card, grouped by date and location, in the order they print on the R47.',
      'Select the pencil icon to edit a line, or the X icon to remove it.',
    ],
    keywords: 'edit remove delete change line sort order',
  },
  {
    id: 'category-Meals',
    group: 'Expense categories',
    question: 'What do I need for a Meals line?',
    start: 114.2,
    answer: [
      'Select each meal you took that day (Breakfast, Lunch, Dinner, OT Meal). The amount comes from your approved rates.',
      'Enter the Location and the colleagues under Work with.',
      'Each meal may be claimed only once per day, on any report.',
      'If a colleague paid for your meal and listed you under Work with, you cannot claim that meal.',
    ],
    keywords: 'meal breakfast lunch dinner ot rate work with',
  },
  {
    id: 'category-Transportation',
    group: 'Expense categories',
    question: 'What do I need for a Transportation line?',
    start: 143.9,
    answer: [
      'Under Fare legs, select the Mode (for example Grab), then enter From, To and the Fare for each ride.',
      'Select Use as amount to copy the legs total into Amount.',
    ],
    keywords: 'transportation fare leg grab taxi jeep bus mode',
  },
  {
    id: 'category-Toll',
    group: 'Expense categories',
    question: 'What do I need for a Toll line?',
    start: 158.9,
    answer: [
      'Enter the Location; a Toll line needs it.',
      'Under Toll legs, add one leg per toll trip: pick the Expressway, then the Entry and the Exit, and check the Toll.',
      'Exit also lists the gates of connecting expressways; for NLEX into SCTEX the Expressway becomes NLEX → SCTEX.',
      'Amount follows the Tolls total; select Use as amount if it does not match.',
    ],
    keywords: 'toll expressway slex nlex sctex entry exit gate leg location',
  },
  {
    id: 'toll-matrix',
    group: 'Expense categories',
    question: 'Why is the Toll filled in, with a red notice?',
    start: 158.9,
    answer: [
      'When the route is in the toll matrix, ERFWeb fills in its toll and shows it in red under the leg.',
      'The matrix can be out of date: if your SOA (statement of account) shows a different toll, type the SOA amount.',
    ],
    keywords: 'toll matrix rate soa statement of account red notice amount wrong',
  },
  {
    id: 'toll-receipts',
    group: 'Expense categories',
    question: 'Where do I put the toll receipt numbers?',
    start: 183.9,
    answer: [
      "Type each trip's receipt number in that trip's Invoice / OR no.",
      "Leave the line's Invoice / OR no. under Amount empty; it turns grey once a trip has its own receipt.",
      'Two trips cannot share one receipt number. On the R47 each trip prints with its own number.',
    ],
    keywords: 'toll invoice or official receipt number trip duplicate grey',
  },
  {
    id: 'toll-return-trip',
    group: 'Expense categories',
    question: 'How do I add the way back or another toll trip?',
    start: 183.9,
    answer: [
      'Return trip adds the way back right after the trip: Entry and Exit swapped, same toll, its own receipt number to type.',
      'Add leg starts a different trip on the same expressway. Swap turns a trip around.',
    ],
    keywords: 'toll return trip way back swap add leg another trip same day',
  },
  {
    id: 'category-Parking',
    group: 'Expense categories',
    question: 'What do I need for a Parking line?',
    start: 306.1,
    answer: [
      'Enter where you parked in Particulars and Location, and the Amount.',
      'If you have an official receipt, enter its Invoice / OR no. and the VAT amount.',
      'Parking during a client visit? Use From CRM, or Same visit, other expense after the visit\'s first line.',
    ],
    keywords: 'parking or vat',
  },
  {
    id: 'category-Lodging',
    group: 'Expense categories',
    question: 'What do I need for a Lodging line?',
    start: 214.2,
    answer: [
      'Enter the amount Per night and the number of Nights.',
      'The amount per night cannot exceed your allowed lodging rate.',
      'Attach the official receipt from the hotel first: select Upload in the yellow notice.',
    ],
    keywords: 'lodging hotel night receipt rate',
  },
  {
    id: 'category-Gas',
    group: 'Expense categories',
    question: 'What do I need for a Gas line?',
    start: 231.4,
    answer: [
      'For fuel for your company-issued vehicle.',
      'Select the Reason from the list, then enter the Vehicle model and Plate no. ERFWeb builds the Particulars from them.',
      'If you hold a fleet card, only the reasons on the list are accepted.',
    ],
    keywords: 'gas fuel gasoline diesel vehicle plate fleet card reason',
  },
  {
    id: 'category-VehicleEmergency',
    group: 'Expense categories',
    question: 'What do I need for a Vehicle emergency purchase line?',
    start: 250.0,
    answer: [
      'For an urgent repair or purchase for your company-issued vehicle.',
      'Select the Reason (for example Flat tire or Battery replacement), then enter the Vehicle model and Plate no.',
    ],
    keywords: 'vehicle emergency repair tire battery towing plate',
  },
  {
    id: 'category-Representation',
    group: 'Expense categories',
    question: 'What do I need for a Representation line?',
    start: 262.3,
    answer: [
      'For meals with clients.',
      'Attach the food or meal receipt first: select Upload in the yellow notice. Add line stays unavailable until it is attached.',
    ],
    keywords: 'representation client meal food receipt',
  },
  {
    id: 'category-Sponsorship',
    group: 'Expense categories',
    question: 'What do I need for a Sponsorship line?',
    start: 272.6,
    answer: ['Attach the approved Activity Request Form first: select Upload in the yellow notice.'],
    keywords: 'sponsorship activity request form arf',
  },
  {
    id: 'category-Demo',
    group: 'Expense categories',
    question: 'What do I need for a Demo line?',
    start: 280.0,
    answer: [
      'Attach the ISO-registered attendance sheet (form R94) first: select Upload in the yellow notice.',
      'ERFWeb checks the file for the form code; for a photo or scan it asks you to confirm.',
    ],
    keywords: 'demo demonstration attendance sheet r94',
  },
  {
    id: 'category-Others',
    group: 'Expense categories',
    question: 'When do I use Others?',
    start: 294.3,
    answer: [
      'For a work expense that fits no other category, such as a courier fee.',
      'Describe it clearly in Particulars. No document is required.',
    ],
    keywords: 'others courier miscellaneous',
  },
  {
    id: 'cash-advance',
    group: 'Cash advance and receipts',
    question: 'How do I record a cash advance?',
    start: 388.6,
    answer: [
      'For a Liquidation of Cash Advance only.',
      'Under Cash advance received, select Add advance. Enter the Date, Amount, Reference document (for example Check Voucher) and Ref. no.',
      'Select Add advance, then Done.',
    ],
    keywords: 'cash advance liquidation check voucher',
  },
  {
    id: 'totals',
    group: 'Cash advance and receipts',
    question: 'Who is the balance due to?',
    start: 404.9,
    answer: ['The top of the report shows the total expenses, the cash advance and to whom the balance is due (you or MDMPI).'],
    keywords: 'balance due total',
  },
  {
    id: 'receipts',
    group: 'Cash advance and receipts',
    question: 'How do I attach receipts?',
    start: 411.9,
    answer: [
      'In the Receipts card, select what the file is, then drop the file or tap to choose (JPEG, PNG or PDF).',
      'Keep the original receipts; Finance still needs them.',
    ],
    keywords: 'receipt upload attach photo scan',
  },
  {
    id: 'checklist',
    group: 'Filing',
    question: 'What must be complete before I file?',
    start: 425.9,
    answer: [
      'Review the Before you file checklist and resolve any item that is not checked. The signature item is optional.',
      'The checklist also shows the day Finance credits your report if it is fully approved by the cutoff (see Next Finance credit on your Dashboard).',
    ],
    keywords: 'before you file checklist cutoff friday credit schedule signature',
  },
  {
    id: 'file-report',
    group: 'Filing',
    question: 'How do I file the report?',
    start: 442.1,
    answer: [
      'Select File report. ERFWeb shows the total and the approver.',
      'Select File report again to submit it. Once filed, the expenses can no longer be changed.',
    ],
    keywords: 'file submit send approval',
  },
  {
    id: 'after-filing',
    group: 'Filing',
    question: 'What happens after I file?',
    start: 454.9,
    answer: [
      'The report appears under My reports with its ERF reference number and the status For Approval.',
      'ERFWeb notifies you by text message and email when it is approved or returned.',
    ],
    keywords: 'status for approval approved returned my reports notification',
  },
  {
    id: 'credit-schedule',
    group: 'Filing',
    question: 'When does Finance credit my report?',
    start: 468.9,
    answer: [
      'Finance credits approved reports once a week. A report fully approved by the cutoff is credited on that week\'s credit day; approved later, the week after.',
      'The Next Finance credit card on your Dashboard shows the cutoff and the credit day; See schedule lists the next weeks. In a week with a holiday, Finance may set an earlier cutoff, and the card shows its note.',
      'Once your report is fully approved, its Finance card shows the Credit day.',
    ],
    keywords: 'credit schedule cutoff friday payday paid reimbursement holiday dashboard',
  },
  {
    id: 'help-report-problem',
    group: 'Getting help',
    question: 'How do I report a problem to IMS?',
    start: 493.8,
    answer: [
      'On the page with the problem, select Report a problem (the speech bubble at the top). ERFWeb takes a picture of the page and opens the Contact IMS window with it attached.',
      'Choose what it is about, enter a subject and describe what happened, then select Send to IMS. You can add up to 3 pictures with Add image or Ctrl+V; they go only to IMS by email and are not kept in ERFWeb.',
    ],
    keywords: 'help problem error contact ims concern screenshot support',
  },
  {
    id: 'help-concerns',
    group: 'Getting help',
    question: 'Where do I see the answer from IMS?',
    start: 539.7,
    answer: ['Open Concerns in the menu (on a phone, under More). Open a concern to read the replies and add details. You also get a text and an email when IMS replies.'],
    keywords: 'concerns reply ims answer follow up',
  },
];

const approvingTopics: TopicEntry[] = [
  {
    id: 'approve-dashboard',
    group: 'Finding reports',
    question: 'Where do I see the reports waiting for me?',
    start: 8.8,
    answer: [
      'The Dashboard shows a For your approval card when reports wait for you, with the employee, reference no. and whether it is your turn.',
      'Select All approvals, or Approvals in the menu, to see them all.',
    ],
    keywords: 'dashboard for your approval inbox pending',
  },
  {
    id: 'approve-inbox',
    group: 'Finding reports',
    question: 'What do Your turn and Waiting for mean?',
    start: 24.0,
    answer: [
      'To review lists the reports routed to you. Your turn means you can act now; Waiting for means an earlier step must act first.',
      'Search by employee, purpose or reference no., and use Export CSV to download the list. Select a report to open it.',
    ],
    keywords: 'approvals to review your turn waiting search export csv',
  },
  {
    id: 'approve-review',
    group: 'Reviewing a report',
    question: 'What is on the review page?',
    start: 45.2,
    answer: [
      'The totals, the report details, the expense lines, the CRM calendar, the approval steps and the receipts.',
      'Your actions are at the top right: R47 PDF, Reject, Return and Approve.',
    ],
    keywords: 'review page totals details lines',
  },
  {
    id: 'approve-other-department',
    group: 'Reviewing a report',
    question: 'Why did I get a report from someone outside my department?',
    start: 45.2,
    answer: [
      "Some employees work for more than one department and charge a report to the department it is for. That department's approvers sign it.",
      'The review page shows the department next to the report type, and Report details shows it as "other department".',
    ],
    keywords: 'department other department charged employee outside',
  },
  {
    id: 'approve-receipts',
    group: 'Reviewing a report',
    question: 'How do I check the receipts against the lines?',
    start: 84.4,
    answer: [
      'Select Check receipts side by side. The lines are on the left and the receipt on the right.',
      'Use the up and down arrow keys to move between lines and the left and right arrow keys to move between receipts. You can zoom, rotate, open or download a receipt, and Return or Approve from this window.',
    ],
    keywords: 'receipt check side by side zoom rotate',
  },
  {
    id: 'approve-crm',
    group: 'Reviewing a report',
    question: 'How do I use the Field calendar (CRM calendar)?',
    start: 105.5,
    answer: [
      "Before you approve, compare the employee's CRM activities and leave, day by day, with the expense lines.",
      'For a collector it also lists the visits, deposits and CWT pick-ups they logged in MDMPI.App, marked Collection.',
      'A warning appears when an expense line falls on a leave or holiday day.',
    ],
    keywords: 'crm field calendar activities leave holiday visit warning collection collector mdmpi deposit',
  },
  {
    id: 'approve-steps',
    group: 'Reviewing a report',
    question: 'Where do I see the approval steps?',
    start: 126.2,
    answer: ['The Approval card shows each step in order with its status. The Receipts card lists the files the employee attached.'],
    keywords: 'approval steps timeline status receipts',
  },
  {
    id: 'approve-approve',
    group: 'Deciding',
    question: 'How do I approve a report?',
    start: 135.3,
    answer: [
      'Select Approve, add a note if you wish, and select Approve again.',
      'Line amounts lock once the report has its first approval. After the Level 1 approves, the report moves to the Level 2.',
    ],
    keywords: 'approve note',
  },
  {
    id: 'approve-return',
    group: 'Deciding',
    question: 'How do I return a report for correction?',
    start: 148.2,
    answer: [
      'Select Return and state what the employee should fix (required).',
      'The employee corrects the report and files it again; approval restarts from the first approver.',
    ],
    keywords: 'return correction fix refile',
  },
  {
    id: 'approve-reject',
    group: 'Deciding',
    question: 'When should I reject instead of return?',
    start: 160.6,
    answer: [
      'Reject only when the report must not be paid at all. The reason is required and rejection is final: the report cannot be filed again.',
      'Use Return whenever the employee can correct the report.',
    ],
    keywords: 'reject final reason',
  },
  {
    id: 'approve-r47',
    group: 'Deciding',
    question: 'Can I approve from the R47 PDF?',
    start: 174.5,
    answer: ['Yes. Select R47 PDF on the review page; the form shows exactly as it prints, with Approve at the top right.'],
    keywords: 'r47 pdf print approve',
  },
  {
    id: 'approve-acted',
    group: 'Deciding',
    question: 'Where do I see the reports I already acted on?',
    start: 185.3,
    answer: ['The Acted on tab on the Approvals page lists the reports you approved, returned or rejected, with your action and its date.'],
    keywords: 'acted on history',
  },
  {
    id: 'approve-lower',
    level: 'Level 1',
    group: 'Level 1 and Level 2',
    question: 'How do I lower a line amount?',
    start: 193.4,
    answer: [
      'Only the current Level 1, before the first approval, can lower a line.',
      'Select the lower amount icon on the line, or Lower this amount in the receipt check. Enter the new amount, pick or type a reason, and select Lower amount.',
      'The employee sees the reason, and the filed amount stays on record.',
    ],
    keywords: 'lower amount reduce reason above the allowed rate',
  },
  {
    id: 'approve-l2-inbox',
    level: 'Level 2',
    group: 'Level 1 and Level 2',
    question: 'What does You can override mean?',
    start: 214.4,
    answer: [
      'A Level 2 sees a report after its Level 1 approves it, marked Your turn.',
      'A report still waiting for its Level 1 is marked You can override.',
    ],
    keywords: 'level 2 you can override waiting',
  },
  {
    id: 'approve-override',
    level: 'Level 2',
    group: 'Level 1 and Level 2',
    question: 'How do I approve without the Level 1?',
    start: 225.1,
    answer: [
      'Open the report, select Override, state why, and select Override and approve.',
      'The Level 1 step is marked Overridden, and the reason is kept in the audit trail.',
    ],
    keywords: 'override level 1 on leave',
  },
  {
    id: 'approve-final',
    group: 'Level 1 and Level 2',
    question: 'What happens after the final approval?',
    start: 242.5,
    answer: [
      'The report is approved and goes to Finance, which waits for the original receipts.',
      'Gas and vehicle emergency lines may also be checked by an Expense Verifier.',
    ],
    keywords: 'final approval finance receipts verifier',
  },
  {
    id: 'approve-queries',
    level: 'Level 2',
    group: 'Level 1 and Level 2',
    question: 'How do I decide on a Finance query?',
    start: 257.1,
    answer: [
      'When an Expense Verifier cannot verify a line, Finance may ask the Level 2 to decide. The query appears under Queries.',
      'Open the report, select Decide, and choose Let it through, Return for correction or Reject the report.',
    ],
    keywords: 'queries decide verification finance',
  },
  {
    id: 'approve-delegate',
    group: 'Leave and reports',
    question: 'How do I name a delegate while I am on leave?',
    start: 274.4,
    answer: [
      'On Delegations, select New delegation, choose a delegate of your level or higher, set the dates and a reason, and select Save.',
      'The delegate approves, returns or rejects in your place, stamped "on behalf of" you. A delegation lasts at most 90 days; rates and scope are never delegated.',
    ],
    keywords: 'delegation delegate leave on behalf',
  },
  {
    id: 'approve-delegate-l1',
    level: 'Level 2',
    group: 'Leave and reports',
    question: 'How do I name a delegate for a Level 1?',
    start: 301.5,
    answer: ['In New delegation, choose A Level 1 I am over, then select the Level 1 and the delegate.'],
    keywords: 'delegation level 1 i am over',
  },
  {
    id: 'approve-budgets',
    group: 'Leave and reports',
    question: 'What does the Budgets page show?',
    start: 311.6,
    answer: [
      "Each department's yearly budget against what its employees spent, for the departments in your scope. It is for monitoring only.",
      'If no cost center is shown, ask the System Administrator to set one up.',
    ],
    keywords: 'budgets cost center monitoring',
  },
  {
    id: 'approve-summary',
    group: 'Leave and reports',
    question: 'How do I see and export a summary of expenses?',
    start: 326.7,
    answer: [
      'On Summary, choose Reports I sign for, set the dates and the department, or use This month or Last month.',
      'Select Export for a CSV file (Excel) or a PDF.',
    ],
    keywords: 'summary export csv pdf reports i sign for',
  },
  {
    id: 'approve-notifications',
    group: 'Leave and reports',
    question: 'Which notifications do I receive?',
    start: 348.4,
    answer: [
      'A text message and an email when a report is filed for you.',
      'Where reminders are enabled, a reminder when a report waits too long.',
    ],
    keywords: 'notification sms email reminder',
  },
];

const financeTopics: TopicEntry[] = [
  {
    id: 'finance-queue',
    group: 'Receipts and clearing',
    question: 'What is on the Finance queue?',
    start: 16.0,
    answer: [
      'Every fully approved report waiting for its original receipts. The Aging card counts open reports by days since final approval.',
      'Search by employee, purpose or reference no., filter by receipt status, and turn on Include cleared for finished reports. Export CSV and Export aging download the lists.',
    ],
    keywords: 'finance queue aging export csv include cleared',
  },
  {
    id: 'finance-receipts',
    group: 'Receipts and clearing',
    question: 'How do I record the original receipts?',
    start: 37.2,
    answer: [
      "Select Receipts on the report's row.",
      'Choose Receipts received, or Receipts incomplete and say which receipts are missing, then select Save.',
      'Receipts received is one-time and cannot be changed afterwards.',
    ],
    keywords: 'receipts received incomplete original paper',
  },
  {
    id: 'finance-follow-up',
    group: 'Receipts and clearing',
    question: 'How do I remind an employee to submit receipts?',
    start: 54.5,
    answer: [
      "Select Follow up on the report's row. ERFWeb prepares a text message to the employee, also sent to the report's Level 1 and Level 2.",
      'Edit the message if needed, then select Send. The row counts the follow-ups.',
    ],
    keywords: 'follow up sms text reminder receipts',
  },
  {
    id: 'finance-clear',
    group: 'Receipts and clearing',
    question: 'How do I clear a report for payment?',
    start: 69.1,
    answer: [
      'After Receipts received, select Clear for payment, add a remark if needed, and confirm.',
      'Clearing is final. The report then shows only with Include cleared on.',
      'A report under verification can be cleared only after the verification is resolved.',
    ],
    keywords: 'clear payment final cleared',
  },
  {
    id: 'finance-credit-schedule',
    group: 'Credit schedule',
    question: 'How do I set the weekly credit schedule?',
    start: 87.9,
    answer: [
      'Open Credit schedule. Choose the credit day, and the approval cutoff day and time; a report fully approved before the cutoff is credited that week, later the week after.',
      'For a week with a holiday, select Add holiday week and set an earlier last approval date and time, with a note for employees. Select Save schedule.',
      'Employees see the schedule on their Dashboard and when filing; each fully approved report shows its credit day in the queue.',
    ],
    keywords: 'credit schedule cutoff holiday week payday friday',
  },
  {
    id: 'finance-open-report',
    group: 'Verification',
    question: 'How do I look at a report in full?',
    start: 118.9,
    answer: ['Select the report. You see the totals, the details, the expense lines and the receipts the employee uploaded.'],
    keywords: 'open report lines receipts details',
  },
  {
    id: 'finance-verify',
    group: 'Verification',
    question: 'How do I ask for a line to be verified?',
    start: 128.0,
    answer: [
      "On the report's Verification card, select Verify a line.",
      'Choose the line, write what Finance doubts, and select Send to verifiers. The Expense Verifiers get a text and an email.',
    ],
    keywords: 'verify line verification expense verifier doubt',
  },
  {
    id: 'finance-verification-progress',
    group: 'Verification',
    question: 'How do I follow a verification?',
    start: 147.7,
    answer: [
      'The Verification card shows the request as a conversation: asked, picked up and the finding, with whose turn it is.',
      'You get a text and an email when the finding is recorded.',
    ],
    keywords: 'verification progress finding picked up',
  },
  {
    id: 'finance-under-verification',
    group: 'Verification',
    question: 'Why does a report say Under verification?',
    start: 147.7,
    answer: [
      'A verification request on one of its lines is not resolved yet, so the report cannot be cleared.',
      'Gas and Vehicle emergency purchase lines get a request automatically when the report is fully approved.',
    ],
    keywords: 'under verification gas vehicle automatic',
  },
  {
    id: 'finance-signatures',
    group: 'Signatures and reports',
    question: 'How do I approve a signature?',
    start: 177.5,
    answer: [
      'Open Signatures. New signatures wait under Waiting for approval; approve each one or reject it (a reason is optional).',
      'A signature prints on the R47 only after approval, always with the electronic signature watermark. Another Finance user approves your own.',
    ],
    keywords: 'signatures approve reject watermark r47',
  },
  {
    id: 'finance-meal-claims',
    group: 'Signatures and reports',
    question: 'How do I check daily meal claims?',
    start: 196.5,
    answer: ['Open Meal claims, choose the dates and the department or Approved only, and select Export for the list.'],
    keywords: 'meal claims daily breakfast lunch dinner export',
  },
  {
    id: 'finance-summary',
    group: 'Signatures and reports',
    question: 'How do I export an expense summary?',
    start: 207.3,
    answer: ['Open Summary, set the dates and the department, then select Export for a CSV or PDF file.'],
    keywords: 'summary export csv pdf totals',
  },
  {
    id: 'finance-budgets',
    group: 'Signatures and reports',
    question: 'Where do I see the budgets?',
    start: 220.2,
    answer: ["The Budgets page compares each department's yearly budget with what its employees spent. It is for monitoring only."],
    keywords: 'budgets cost center monitoring',
  },
];

const verifierTopics: TopicEntry[] = [
  {
    id: 'verifier-queue',
    group: 'Verification requests',
    question: 'Where do verification requests come from?',
    start: 12.1,
    answer: [
      'Finance asks for a line to be verified, or a Gas or Vehicle emergency purchase line gets a request automatically when the report is fully approved.',
      'Every Expense Verifier gets a text and an email, and the request waits under Open on the Verifications page.',
      'Requests on your own reports, or on reports you approved, are left out.',
    ],
    keywords: 'verifications open in progress my findings queue request',
  },
  {
    id: 'verifier-report',
    group: 'Verification requests',
    question: 'Can I change the amount or approve the report?',
    start: 40.2,
    answer: ['No. The report opens read-only. You only report what you find; Finance and the signatories decide.'],
    keywords: 'read only amount approve return change',
  },
  {
    id: 'verifier-pick-up',
    group: 'Verification requests',
    question: 'How do I start checking a request?',
    start: 53.2,
    answer: [
      'Open the request, then select Pick up on the Verification card.',
      'The request moves to In progress, so the other verifiers know you are checking it. Picking up sends no message.',
    ],
    keywords: 'pick up start in progress claim',
  },
  {
    id: 'verifier-check',
    group: 'Checking and findings',
    question: 'How do I check the receipts?',
    start: 73.3,
    answer: [
      'Select Check receipts side by side on the Expense lines card.',
      'Compare the date, the invoice or OR number and the amount with the line, and check anything else Finance asked about.',
    ],
    keywords: 'receipts side by side check facts or invoice',
  },
  {
    id: 'verifier-finding',
    group: 'Checking and findings',
    question: 'How do I record my finding?',
    start: 94.0,
    answer: [
      'Select Record finding on the Verification card.',
      'Choose Verified, Verified with note or Not verified, write what you found, then select Record finding.',
      'A finding is recorded once and cannot be changed.',
    ],
    keywords: 'record finding verified with note not verified',
  },
  {
    id: 'verifier-after',
    group: 'Checking and findings',
    question: 'What happens after my finding?',
    start: 114.4,
    answer: [
      'Finance gets a text and an email.',
      'A Verified finding closes the request and Finance can clear the report.',
      'After Not verified, Finance refers the line to the Level 2 signatory, who lets it through, returns the report or rejects it.',
    ],
    keywords: 'after finding level 2 query closed clear',
  },
  {
    id: 'verifier-my-findings',
    group: 'Checking and findings',
    question: 'Where do I see the requests I finished?',
    start: 136.4,
    answer: ['Open Verifications and select My findings. Each request shows your finding, your note and how it ended.'],
    keywords: 'my findings history done',
  },
];

const adminTopics: TopicEntry[] = [
  {
    id: 'admin-menu',
    group: 'Getting around',
    question: 'What can the System Administrator do?',
    start: 15.2,
    answer: [
      'The menu has two extra groups: Signatory structure (Scope, Rates) and Administration (Users, Master data, Rules, Audit).',
      'You can also file your own reports like any employee.',
    ],
    keywords: 'menu admin administration overview',
  },
  {
    id: 'admin-users',
    group: 'Users and roles',
    question: 'How do I find a user?',
    start: 31.2,
    answer: ['Open Users. Search by name, username or email, or filter by department, role and status, then select the account.'],
    keywords: 'users search filter list',
  },
  {
    id: 'admin-new-user',
    group: 'Users and roles',
    question: 'How do I create a user?',
    start: 46.7,
    answer: [
      'Select New user and enter the username and a temporary password of at least 8 characters; share it with the employee yourself.',
      'Link the CRM employee, then enter the full name, position, job grade, email and mobile number.',
      'Choose the department and the options (Work With, fleet card, other departments), then select Create account. Every account starts as an Employee.',
    ],
    keywords: 'new user create account password crm job grade',
  },
  {
    id: 'admin-user-options',
    group: 'Users and roles',
    question: 'What do Reviewed by, fleet card and other departments mean?',
    start: 67.0,
    answer: [
      'Reviewed by prints in the R47 Reviewed by box; blank uses the department or Rules default.',
      'Has a fleet card limits Gas to the fleet card reasons on the Rules page.',
      'Can file reports for other departments lets the employee charge a report to the departments you pick; those approvers sign it.',
    ],
    keywords: 'reviewed by fleet card other departments work with',
  },
  {
    id: 'admin-signature',
    group: 'Users and roles',
    question: "How do I add or remove a user's signature?",
    start: 88.7,
    answer: [
      'Open the account and select Upload signature, or remove it from the signature card.',
      'A signature prints on the R47 only after Finance approves it.',
    ],
    keywords: 'signature upload remove',
  },
  {
    id: 'admin-grant-role',
    group: 'Users and roles',
    question: 'How do I make someone a signatory, Finance or Expense Verifier?',
    start: 113.5,
    answer: [
      'Open the account, select Grant role, choose the role and select Grant. It applies at once.',
      'A signatory also needs a scope (Scope page) before reports route to them.',
    ],
    keywords: 'grant role signatory finance verifier revoke',
  },
  {
    id: 'admin-reset-password',
    group: 'Users and roles',
    question: 'How do I reset a password or unlock an account?',
    start: 130.2,
    answer: [
      'Open the account and select Reset password. Share the temporary password directly; it is not emailed.',
      'Resetting the password also unlocks an account locked after failed sign-ins.',
    ],
    keywords: 'reset password unlock locked',
  },
  {
    id: 'admin-deactivate',
    group: 'Users and roles',
    question: 'What happens when I deactivate an account?',
    start: 142.8,
    answer: ['The person can no longer sign in; their reports and approvals stay on record. Activate brings the account back.'],
    keywords: 'deactivate activate leaver',
  },
  {
    id: 'admin-scope',
    group: 'Scope',
    question: 'How do I set who signs for whom?',
    start: 153.4,
    answer: [
      'Open Scope. Every employee needs one Level 1 and one Level 2 signatory.',
      'Select New assignment, choose the signatory and level, then whom they cover: a whole department, named people, or a department except named people.',
      'Edit with the pencil; to end an assignment, set its Effective to date.',
    ],
    keywords: 'scope assignment signatory level 1 level 2',
  },
  {
    id: 'admin-coverage',
    group: 'Scope',
    question: 'How do I find employees without a signatory?',
    start: 189.2,
    answer: ['Open Scope, then the Coverage tab. A Problem badge means nobody covers that person at Level 1 or Level 2, so they cannot file. Turn on Only problems.'],
    keywords: 'coverage problem no signatory',
  },
  {
    id: 'admin-rates',
    group: 'Rates',
    question: 'How do I change a rate?',
    start: 216.5,
    answer: [
      'Open Rates and the profile. Use New version for a rate change (it closes the current rate the day before); use Edit only to correct a mistake.',
      'Filed reports keep their amounts.',
    ],
    keywords: 'rates profile new version edit line',
  },
  {
    id: 'admin-assign-rates',
    group: 'Rates',
    question: 'Who gets which rate?',
    start: 247.5,
    answer: [
      'A profile is assigned to a person, job grade, department or the whole company. For each category the most specific assignment wins.',
      "Use Check who gets what to see a person's rates on a date.",
    ],
    keywords: 'assign profile job grade department company check who gets what',
  },
  {
    id: 'admin-master-data',
    group: 'Master data',
    question: 'What is in Master data?',
    start: 286.8,
    answer: [
      'Departments, cost centers with their yearly budgets, job grades, sites, fare modes, toll gates, toll rates, document types, currencies and the read-only expense categories.',
      'Deactivate an entry rather than delete it.',
    ],
    keywords: 'master data department cost center budget job grade fare mode toll currency',
  },
  {
    id: 'admin-toll-gates',
    group: 'Master data',
    question: 'How do I keep the toll gates up to date?',
    start: 341.9,
    answer: [
      'Toll gates lists each expressway gate (Expressway, Toll gate, Order); employees pick them as Entry and Exit on Toll legs.',
      'A saved trip keeps the name it was given, so renaming, switching off or deleting a gate never changes a saved line.',
    ],
    keywords: 'toll gate expressway entry exit nlex slex',
  },
  {
    id: 'admin-toll-rates',
    group: 'Master data',
    question: 'How do I keep the toll rates up to date?',
    start: 356.0,
    answer: [
      'Toll rates is the Class 1 toll matrix: Expressway, Entry, Exit, amount and Effective from. A route counts in both directions.',
      'For a rate increase, add a row with a later Effective from; older lines keep their amounts.',
      "Check the rates against the operators' published matrices; employees are told to use their SOA when it differs.",
    ],
    keywords: 'toll rate matrix class 1 effective from increase soa',
  },
  {
    id: 'admin-rules',
    group: 'Workflow rules',
    question: 'How do I change the workflow rules?',
    start: 387.2,
    answer: [
      'Open Rules, change the settings on a tab and select Save rules. Changes apply to reports filed from then on.',
      'Approvals: Level 2 threshold, other departments, service levels and reminders.',
    ],
    keywords: 'rules settings level 2 threshold sla reminders',
  },
  {
    id: 'admin-finance-rules',
    group: 'Workflow rules',
    question: 'Where are the Finance rules?',
    start: 429.8,
    answer: ['Rules, Filing and Finance tab: Sponsorship, Demo and Representation documents, Lodging, Gas and Vehicle emergency, Fleet card and Work With meals.'],
    keywords: 'finance rules cutoff lodging gas fleet card work with',
  },
  {
    id: 'admin-r47-settings',
    group: 'Workflow rules',
    question: 'How do I set the R47 signature and header?',
    start: 472.0,
    answer: ['Rules, R47 tab: the Reviewed by default, e-signature or status only, the PDF engine and the header details.'],
    keywords: 'r47 signature header engine',
  },
  {
    id: 'admin-signin',
    group: 'Workflow rules',
    question: 'How do I set notifications and sign-in security?',
    start: 494.9,
    answer: ['Rules, Notifications and sign-in tab: email and text messages, the sender address, failed sign-ins before a lock and the lock time, and account email domains.'],
    keywords: 'notifications email sms lockout domains',
  },
  {
    id: 'admin-contact-ims',
    group: 'Rules',
    question: 'Who receives the concerns users send?',
    start: 507.0,
    answer: ['Rules, Notifications and sign-in tab, Contact IMS (concerns): switch it on, add recipients with SMS, Email and their categories (none = all), and set the daily limit and the IMS office phone. Tick Email for at least one recipient: screenshots go by email only. Only recipients answer concerns; you see them all but only view them.'],
    keywords: 'contact ims concerns recipients sms email support',
  },
  {
    id: 'admin-vismin-copy',
    group: 'Rules',
    question: 'Who can send a VISMIN copy, and how do I turn it off?',
    start: 534.7,
    answer: [
      'Rules, Notifications and sign-in tab, VISMIN copy: turn on Send the VISMIN copy and add the Employees who can send a copy. Pick a Department first to shorten the list, then select Save rules.',
      'Those employees see VISMIN report in Report details and pick who receives the R47 after full approval.',
      'While it is off, no one sees the switch and no copy is sent.',
    ],
    keywords: 'vismin copy recipients employees department on off r47',
  },
  {
    id: 'admin-r47-designer',
    group: 'R47 designer',
    question: 'How do I change the R47 layout?',
    start: 575.7,
    answer: ['Open the R47 designer from the R47 tab. Set sizes in each section or drag a divider, select Preview PDF to check, then Save layout. Reset to standard brings back the original.'],
    keywords: 'r47 designer layout preview',
  },
  {
    id: 'admin-audit',
    group: 'Audit log',
    question: 'Where do I see who changed what?',
    start: 611.2,
    answer: ['Open Audit. Filter by event and dates or show administration only, and expand a row for details. Entries cannot be changed.'],
    keywords: 'audit log history changes',
  },
  {
    id: 'admin-answer-concern',
    group: 'Concerns',
    question: 'Can I answer or close a concern?',
    start: 623.6,
    answer: ['Open Concerns: the Open and Closed tabs list every concern, and as System Administrator you only view them (no reply box, no Close concern). To answer, add your account as a recipient under Contact IMS (concerns) on the Rules page; a recipient types an answer and selects Send reply, then Close concern when it is resolved, and any text in the box goes to the sender as the closing note.'],
    keywords: 'concerns answer reply close ims',
  },
];

export const helpTopics: HelpTopic[] = [
  ...introTopics.map((t) => ({ ...t, video: 'intro' as const })),
  ...filingTopics.map((t) => ({ ...t, video: 'filing' as const })),
  ...approvingTopics.map((t) => ({ ...t, video: 'approving' as const })),
  ...financeTopics.map((t) => ({ ...t, video: 'finance' as const })),
  ...verifierTopics.map((t) => ({ ...t, video: 'verifier' as const })),
  ...adminTopics.map((t) => ({ ...t, video: 'admin' as const })),
];

export function formatStart(seconds: number): string {
  const s = Math.floor(seconds);
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
}
