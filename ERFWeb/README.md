# ERFWeb

Web-based Expense Report (ERF) system, the repository's only application. The legacy desktop app and `Web/`
portal were removed on 2026-12-17 (last state: git tag `legacy-final`).

- **Backend:** ASP.NET Core (net10.0), EF Core on **PostgreSQL** (Npgsql). Data access is
  **EF Core + LINQ only** (no stored procedures). API docs via Swagger.
- **Frontend:** Vue 3 + Vuetify + Vite + TypeScript SPA.

See the root `AGENTS.md` and `CLAUDE.md` and the project documentation for the full plan.

**Putting a change live?** Follow the [Deployment guide](#deployment-guide) at the end of this file.

## Change log

Newest first. Every change to ERFWeb adds a line here and updates the matching section below (and the ERFWeb
section of the root `CLAUDE.md`) in the same change.

### 2026-12-22

- **Employee Filing Guide: Safari works** (not yet committed). The guide still said Safari on iPhone, iPad and Mac
  cannot sign in. It now gives the address https://erf.mdmpi.com.ph for Chrome, Edge or Safari and says Safari cannot
  sign in at the old address. Word and PDF exported. Docs only, no version change.
- **Guides and Help videos: VISMIN copy** (PR #132). Employee Filing Guide: **Send a copy of your R47 (VISMIN
  report)** under Step 1, two Common problems rows, and Step 1 now names the **Report period** (was Date from / Date to)
  with a new picture. Administrator Guide: **VISMIN copy** under Rules (on/off, Department filter, who may send), a
  Rules table row and a Common problems row. Word and PDF exported; Implementation Plan updated (scripts `041`, `042`,
  section 22). Filing video: new **VISMIN report** scene and Step 1 re-shot with the Report period box (9:24, `?v=7`);
  System Administrator video: two **VISMIN copy** scenes (11:19, `?v=6`). New Help topics `report-vismin-copy` and
  `admin-vismin-copy`; later start times moved. Frontend only, part of SPA 0.49.0, no further bump.
- **VISMIN copy: on/off, who may send, and the employee picks who gets it** (PR #132). The **VISMIN report**
  switch in Report details used to show even while the VISMIN copy was off. **Rules → Notifications and sign-in →
  VISMIN copy** now has the on/off switch and **Employees who can send a copy** (up to 200; at least one to switch on),
  with a **Department** filter that only narrows the list, in place of the common recipient list (`Notifications.VisminCopy` `senderUserIds`, Domain `VisminCopyRules.CanSend`).
  Only a listed employee sees **VISMIN report**, and only while it is on; turning it on asks **Send the R47 copy to**:
  1 to 10 active accounts (`GET /api/lookups/copy-recipients?search=`, first 50 by name, empty for anyone not listed),
  saved in `expense_reports.vismin_recipient_user_ids` (script `042`, `SchemaVersion.Required` 42). `my-filing-readiness`
  returns `canSendVisminCopy`; the report returns `visminRecipients` and `sendsVisminCopy`, and shows **VISMIN · copy to
  <names>** only while a copy would be sent. On full approval `ApprovalService` sends to the picked people, checking
  again that the copy is on and the employee is still listed; the claimant, approver and signatories are still left out.
  A setting saved with the old recipient list reads as off until employees are listed, and reports marked before this
  have no picks, so they send no copy. `maintenance/delete_users_keep_admin.sql` strips deleted accounts from the new
  column. What's new slides. API 0.31.0, SPA 0.49.0 (minor); apply `042`, deploy backend, then frontend, then list the
  employees and switch it on.
- **Help videos: credit schedule** (PR #131). Filing video: checklist and File report shots re-taken with the
  credit-day notice, and a new **After filing: when Finance credits it** scene (Dashboard **Next Finance credit**, See
  schedule) (8:56, `?v=6`); System Administrator video: the Finance rules scene no longer shows the cutoff (10:46,
  `?v=5`); Finance video: new **Credit schedule** scene (3:56, `?v=3`); Introduction: the Before you file line names the
  credit day (6:26, `?v=3`; `Document/ERS Introduction.mp4` copied again). New Help topics `credit-schedule` and
  `finance-credit-schedule`; other start times moved. The 0.48.0 What's new slide no longer says "usually Wednesday"
  (the live cutoff is Tuesday, the old Rules page value, until Finance saves a schedule). Frontend only, SPA 0.48.1 (patch).
- **Employee Filing Guide: credit schedule** (PR #130). `Document/ERFWeb Employee Filing Guide.docx` gets a
  **Credit day** term, the checklist row **Credited … if fully approved by …** (was "Processed on Friday") and a
  **When Finance credits your report** part under After filing (cutoff on full approval, Dashboard **Next Finance
  credit** card and **See schedule**, holiday weeks, the report's **Credit day**). No screenshot yet (the card is not
  deployed). Word and PDF exported. Docs only, no version change.
- **Finance credit schedule** (PR #129). Finance, not the System Administrator, owns the weekly cutoff:
  new **Credit schedule** page (`/credit-schedule`, Finance only; `GET`/`PUT /api/finance/credit-schedule`,
  `CreditScheduleController`, `CreditScheduleService`) sets the credit day (default Friday), the approval cutoff
  day and time (default Wednesday 12:00) and **Holiday weeks** (that week's last approval date and time, with a note;
  the credit day stays). The cutoff now counts the **full approval** time, not filing: on final approval
  `ApprovalService` stores the week's credit day in `expense_reports.credit_date` (script `041`,
  `SchemaVersion.Required` 41), shown on the report's Finance card and as **Credit <day>** in the Finance queue
  (CSV column **Credit date**). Employees see a **Next Finance credit** card on the Dashboard with **See schedule**
  (`GET /api/lookups/credit-schedule`), and the filing checklist and File dialog name the credit day
  (`my-filing-readiness` `nextCredit`). Stored as one JSON row `Finance.CreditSchedule` (Domain `CreditSchedule` /
  `CreditScheduleRules`, replaces `FilingCutoffRules`), audited `SettingsChanged`; until Finance saves it, it is
  built from the old Rules page cutoff. The Rules page cutoff card and **Flag for Finance** are gone; `filed_late`
  is no longer set (older reports keep their **Late**). No SMS or email. API 0.30.0, SPA 0.48.0 (minor); apply `041`,
  deploy backend, then frontend.
- **Job Order notice names the Expense Verifier rule** (PR #127). The approved-form notice on
  **Receipts → This file is a** no longer says the Expense Verifier does not check form approvals again (it is only
  true for one case). Every form keeps "Upload the approved form only. It must already be signed by the approver.";
  only **Job Order** adds that the Expense Verifier will not verify a Vehicle emergency purchase line unless the admin
  has been notified about the JO (`AttachmentsPanel.vue`). The 0.47.0 What's new slide drops the sentence too; new
  0.47.1 slide for the Job Order. Frontend only, SPA 0.47.1 (patch).
- **Verification findings reach the employee and Finance, with details** (PR #126). Every finding
  (Verified, Verified with note, Not verified) now goes by SMS and email to the requester, the claimant and every
  active Finance user (before: only the requester, plus the claimant when the request closed; automatic Gas and
  Vehicle emergency purchase requests are raised by the final approver, so Finance never heard). The text names the
  verifier, the line (category, particulars, date, amount) and quotes the verifier's remarks last, so a shortened SMS
  loses only the end of the remarks (Domain `VerificationTexts`). No database script. API 0.29.1 (patch); deploy
  backend only.
- **Approved-form notice on uploads** (PR #125). When **Receipts → This file is a** is a form (Activity
  Request Form, ISO attendance sheet, Job Order (JO), PR Form), the upload card shows an amber notice: upload the
  approved form only, already signed by the approver, since the Expense Verifier does not check form approvals again.
  Notice only, nothing is blocked or stored; the form list is fixed in the SPA (`isApprovedForm` in
  `features/expenses/labels.ts`), so types added on **Master data → Document types** get no notice (user's decision).
  What's new slide. Frontend only, SPA 0.47.0 (minor).

### 2026-12-21

- **Guides and Help videos cover toll legs** (PR #124). Employee Filing Guide: the Toll row of the category
  table and the **Toll** section rewritten (Location required, Expressway → Entry → Exit with connecting
  expressways, the toll matrix with its red SOA notice, one Invoice / OR no. per trip with the line's left empty,
  Return trip / Add leg / Swap, Amount vs Tolls total, the R47 rows) with a new picture of a return trip.
  Administrator Guide: **Toll gates** and **Toll rates** rows in the Master data table. Implementation Plan: the
  fare-legs open item marked done, a script row for 025–040, toll legs in the phase status. Word and PDF exported.
  Filing Help video: the Toll scene replaced by **Toll**, **Toll: the way back** and **Toll on the R47** (8:29, `?v=5`,
  HD `?v=4`); System Administrator video: **Toll gates** and **Toll rates** scenes after Fare modes (10:47, `?v=4`).
  Help topics: `category-Toll` rewritten; new `toll-matrix`, `toll-receipts`, `toll-return-trip`,
  `admin-toll-gates`, `admin-toll-rates`; the Master data answer lists toll gates, toll rates and document types;
  every filing and admin start time moved to the rebuilt videos. Frontend only, SPA 0.46.1 (patch).
- **Toll legs, toll gates, toll matrix and no empty R47 rows** (PR #123). A Toll line needs its
  **Location** (Domain `ExpenseLineRules.RequiresLocation`; 400 on `location` on save, the dialog marks it
  **Location \*** and asks for it before saving). It takes legs like a Transportation line (**Toll legs** in the line dialog: Expressway, Entry → Exit on the first row, Toll and Invoice /
  OR no. under them; one leg opens on a new Toll line). A leg is one toll trip and a day can have several, so **Add leg** starts a new
  trip with an empty Entry on the same expressway (a Transportation leg still starts at the previous To). Each toll leg
  has two chips: **Swap** trades Entry and Exit (and reads a two-expressway trip the other way, `SCTEX → NLEX`), and
  **Return trip** adds the reversed trip right after it with the same toll and an empty Invoice / OR no. Legs are
  `expense_transport_items` rows with no `fare_mode_id`, the expressway in `fare_mode_detail` and the trip's own
  receipt in `invoice_or_no` (script `039`; null on Transportation legs). A receipt is entered once (Domain
  `FareLegRules.TollInvoiceErrors`, checked on save): when any trip has its own Invoice / OR no. the line's stays
  empty (400 on `invoiceOrNo`; the dialog greys it out), and one number is not on two trips of the line (400 on
  `transports[i].invoiceOrNo`, "Already on trip N"); such a line records no VAT (Domain
  `FareLegRules.UsesFareMode`: Transportation only; `Validate(..., modeRequired: false)` checks the amounts and the
  expressway's 60 characters), so the R47 prints it in the mode's place (`NLEX: Balintawak → Sta. Rita`). Entry and
  Exit suggest the toll gates on the new **Master data → Toll gates** tab (`GET/POST/PUT
  /api/admin/master-data/toll-gates`, table `toll_gates`, script `039`, seeded with the 106 gates on 12 expressways of
  the toll gate list of 2026-12-21; one row per gate per expressway, unique by expressway and name; delete kind
  `toll-gates`) through `GET /api/lookups/toll-gates` (cached as `toll-gates`). With an Expressway picked, Entry lists
  only its gates and Exit lists them first, then every other expressway's gates, since one trip can leave on a
  connecting expressway: an Exit on another expressway makes the leg's expressway `NLEX → SCTEX`. Without an
  Expressway, both list every gate once with its expressways (Sucat: CAVITEX · SLEX · Skyway), and a gate on one
  expressway only fills the Expressway. Typed names are kept; legs store the name as text, so renaming,
  deactivating or deleting a gate never changes a saved line. **Toll matrix:** **Master data → Toll rates**
  (`GET/POST/PUT /api/admin/master-data/toll-rates`, table `toll_rates`, script `040`, `SchemaVersion.Required` 40;
  expressway, entry, exit, Class 1 amount, effective from; delete kind `toll-rates`) seeded with 27 Class 1 fares
  effective 2026-01-01 (NLEX from Balintawak, NLEX → SCTEX Balintawak to Tipo, SLEX from Magallanes, from the toll
  matrix list of 2026-12-21; combined exits split per gate; Merville left out; `[VERIFY]` the amounts).
  `GET /api/lookups/toll-rates` (cached as `toll-rates`); the SPA's `features/expenses/tollRates.ts` `findTollRate`
  matches the leg's expressway, entry and exit in either direction (its own direction wins) and takes the latest rate
  in effect on the line's date. A matching leg's Toll is filled in while empty or still the filled fare (with a red notice under the leg: "Toll matrix ₱…. If it differs from your SOA, enter the toll
  shown on the SOA."), and the line's Amount follows the sum of the tolls like the meal and lodging rates (while empty or,
  on a new line, still the filled sum; on a saved line, while it still equals the old sum). Both stay editable; nothing is checked or blocked against the matrix. On the
  R47 the legs follow the fare-leg rule: one row per trip in the TOLL column with its own Invoice/OR no. when the tolls
  add up to the Amount (a trip without one: the line's on the first row), otherwise text rows under the line with
  each trip's Invoice/OR no. in its column. Same change: a line with no location and no
  Work With no longer starts an empty group header row; it joins the group above on the same date
  (`R47Layout.BuildRows`). API 0.29.0, SPA 0.46.0 (minor); apply `039` and `040`, deploy backend, then frontend.
- **VISMIN copy on full approval** (PR #122). Report details has a **VISMIN report** switch
  (`expense_reports.is_vismin`, script `038`, `SchemaVersion.Required` 38; off by default, editable while the report
  can be edited). When such a report is fully approved, `ApprovalService` sends a third addressed notice (kind
  `ReportApprovedVisminCopy`, key `ReportApproved:vismin:{reportId}:{cycle}`) by SMS and email to the accounts on
  **Rules → Notifications and sign-in → VISMIN copy** (`Notifications.VisminCopy` in `app_settings`, Domain
  `VisminCopy` / `VisminCopyRules`: on/off, up to 10 accounts), leaving out the claimant, the approver and the
  signatories. The email (subject `<ref> fully approved - VISMIN copy`) has the R47 attached and no report link, and
  the SMS does not point to ERFWeb, since the recipients may not open the report there. A copy only: routing is
  unchanged, and earlier approvals are not sent (user's decisions). The review page and the editor show **Area:
  VISMIN**. Same PR: `LoggingApprovalNotifier` no longer writes names or the notice summary to the application log
  (filing and every workflow event), only report ID, reference no., kind, approver user ID and counts. API 0.28.0,
  SPA 0.45.0 (minor); apply `038`, deploy backend, then frontend, then set the recipients.

- **System Administrator deletes Scope, Rates and Master data entries** (PR #121). A red **Delete** on
  each scope assignment (Scope → Assignments), rate profile, rate line version and rate assignment (Rates), and on
  every Master data row (departments, cost centers, currencies, sites, job grades, fare modes, document types), in
  Production too; the confirmation names what goes with the entry and needs `DELETE` typed. `DELETE
  /api/admin/entries/{kind}/{id}` (`AdminEntriesController`, `AdminEntryService`, SystemAdministrator only, any
  `App:Mode`), one transaction, audited `Admin.EntryDeleted` (`kind` and `id`). Setup rows go with the entry; an
  entry a report uses is refused (409) so filed R47s never change (user's decision): see **Deleting setup entries**.
  These kinds left `DELETE /api/test-data/...`, which keeps reports, lines, users and the rest. No database
  script. API 0.27.0, SPA 0.44.0 (minor); deploy backend, then frontend.

- **Receipt upload no longer reports a saved file as failed** (PR #120). When no answer reached the
  browser (a lost connection, or an nginx timeout page the browser hides from the cross-site SPA), the editor said
  "Unable to upload the file." although the API saved it seconds later, and employees uploaded it again. The editor
  now checks Receipts up to four times, 3 s apart, for a new file with the same name and size and reports it
  uploaded; if none arrives it says the connection dropped and to check Receipts before uploading again
  (`ReportEditorView.vue` `sendAttachment`). The API clears the change tracker when the upload transaction is
  replayed after a serialization failure, so a replay can no longer insert the receipt twice
  (`ReceiptAttachmentService.UploadAsync`). No database script. API 0.26.1, SPA 0.43.2 (patch); deploy backend, then
  frontend.

### 2026-12-17

- **Legacy code removed from the repository** (PR #117). The VB.NET desktop app, its installer and
  SQL Server scripts, `ER3.0.sql`, the `Web/` portal and `render.yaml`, and their tooling are gone; the tag
  `legacy-final` keeps their last state. Nothing in ERFWeb referenced them. Repository only, no version change.
- **Administrator Guide and Help video: concerns are view only** (PR #116). `Document/ERFWeb Administrator
  Guide.docx` / `.pdf`: **View and answer concerns** (the System Administrator only views; add yourself as a recipient
  to answer), a **Record in FWMS** step and a Common problems row. The System Administrator Help video's concern scenes
  say the same (new narration over the same screenshots, now 10:16, `?v=3`), and the Help topics
  `admin-answer-concern` and `admin-contact-ims` too. Frontend only, SPA 0.43.1 (patch).
- **Concerns are view only for the System Administrator** (PR #115). The System Administrator still sees
  every concern (**Open**, **Closed**, page, ERS version, messages sent, TTP no.) but replies, closes and records in
  FWMS only as a Contact IMS recipient on the Rules page; otherwise the concern says "You can view this concern only"
  and reply, close and fwms-ttp answer 403. Their own concerns they still follow as the sender. `SupportOptionsDto`
  adds `canView` (Open and Closed tabs, Concerns in the navigation) and `SupportConcernDto` `showImsDetails`; `canAnswer`
  now means a recipient only. What's new slide for the System Administrator. No database script. API 0.26.0, SPA
  0.43.0 (minor); deploy backend, then frontend.
- **Record in FWMS only for the closer** (PR #115). The button shows only to the IMS user who closed the
  concern, and only when their account has a CRM link (`crm_employee_id`), since FWMS records the closer as the IMS
  engineer. `POST /api/support/concerns/{id}/fwms-ttp` answers 403 for anyone else. No database script. Ships in
  API 0.26.0 with the change below.
- **Record in FWMS button** (PR #114). A closed concern without a TTP no. shows **Record in FWMS** to IMS
  (who answers its category) while `FwmsTtp` is set: it sends the concern to FWMS now
  (`POST /api/support/concerns/{id}/fwms-ttp`, `FwmsTtpSender.SendNowAsync`), also after a 400/422 or a skipped send
  once the cause is fixed, and for concerns closed before `FwmsTtp` was set. FWMS's refusal is shown in words
  (Domain `FwmsTtpRules.RefusalMessage`: not an IMS engineer, sender not found, a field, the key, no answer); 409 for
  data FWMS refused, 503 when FWMS does not answer. Audited `Support.FwmsTtpRequested`. No database script.
  API 0.25.0 (minor; 0.24.0 was deployed without it); the SPA stays 0.42.0 in the same PR. Deploy backend, then
  frontend.
- **Closed concerns recorded in FWMS** (PR #114). When IMS closes a Contact IMS concern, the API sends it to
  FWMS (`POST /sr/servicettp/internal`, `X-Api-Key`), which records it as an IMS Internal Support TTP: reference,
  the closer's and the sender's CRM employee IDs, category, `<subject> - <message>`, the closing note, sent and closed
  times. No screenshots, replies, numbers or emails. The send is a `support_concern_deliveries` row (`closed`, `FWMS`,
  `Recipients`; Sent, Failed or Skipped when either person has no CRM link); no answer, 401 and 5xx are retried
  hourly for three days by `FwmsTtpRetryJob`, 400 and 422 are not. IMS sees **FWMS: Recorded as TTP #…** on the
  concern (`support_concerns.fwms_ttp_no`). New optional `FwmsTtp` section; off until it is set. Script `037`,
  `SchemaVersion.Required` 37. API 0.24.0, SPA 0.42.0 (minor); apply `037`, deploy backend, then frontend, then set
  `FwmsTtp` once FWMS sends the key.
- **Named people for one department** (PR #113). A Named people (`Individual`) scope assignment may name a
  department in the new **Only for reports charged to** box: it then signs only the named people's reports charged to
  that department, whatever **Reports for other departments** says, and beats a Named people assignment without a
  department and the department's signatories; for any other department it does not apply. For an employee who files
  for two departments with a different approver in each. Blank works as before, so existing assignments are unchanged.
  Script `036` loosens `ck_scope_department` (Department and Exclusion still need a department), `SchemaVersion.Required`
  36; saving checks those department routes for two signatories too. API 0.23.0, SPA 0.41.0 (minor); apply `036`,
  deploy backend, then frontend.

### 2026-12-16

- **Finance hears of a full approval** (PR #112). The final approval also texts and emails every active
  Finance user ("… of <employee>: Fully approved by X. It is now in the Finance queue, waiting for the original
  receipts.", email subject `<ref> fully approved - for Finance`, R47 attached), one SMS per person and one email to
  all; a Finance user who is the claimant, the approver or a signatory of the report hears through the usual notice
  only. Key `ReportApproved:finance:{reportId}:{cycle}`. For reports approved before this, **Rules → Notifications and
  sign-in → Notify Finance of approved reports** (System Administrator) shows how many fully approved reports still
  have Finance status Pending and, after a confirm, sends every Finance user one summary SMS (as many references as
  fit, "and N more") and one email listing each report with its `/open/{id}` link, no PDFs
  (`GET`/`POST /api/admin/finance-pending-notice`, Domain `FinancePendingSummary`, `FinancePendingNoticeService`;
  each press sends again; audited `Finance.PendingSummarySent` with counts only). What's new slides for Finance and
  the System Administrator. No database script. API 0.22.0, SPA 0.40.0 (minor); deploy backend, then frontend.

- **Maintenance script `create_approved_test_report.sql`** (PR #118). Creates one test report filed by
  `test.employee` and approved by `test.l1` and `test.l2`, waiting in the Finance queue. See **Test accounts**.
  No numbered script, no version change.

- **Fare legs carry their own fare on the R47** (PR #111). When a Transportation line's fare legs
  add up to its total (every fare above 0, no VAT), each leg prints as its own row with its fare in the amount
  columns, e.g. `Taxi: base → LRT Gil Puyat` 200.00, and the Invoice/OR no. on the first leg's row; the line's
  own row is not printed. Otherwise the line keeps its row and the legs stay text rows under it, so totals never
  depend on fares that do not add up (Domain `R47FareLegs.SplitsTotal`). No database script. API 0.21.3 (patch);
  deploy backend only.
- **One R47 row per fare leg** (PR #110). Each fare leg prints as its own text row under its
  Transportation line, e.g. `Taxi: base → LRT Gil Puyat (₱200.00)` (Domain `R47FareLegRow`, `R47FareLegs.Text`;
  the leg's fare only when not 0). The line's row keeps the Particulars and all amounts, so totals are unchanged;
  leg rows count toward the page height and continue under the repeated group header. Replaces the single-cell
  join below. No database script. API 0.21.2 (patch); deploy backend only.
- **Fare legs print on the R47** (PR #109). A Transportation line's fare legs follow its Particulars
  in the R47 cell, e.g. `Transportation: base → cgh (Taxi); cgh → office (Jeep ₱40.00)` (Domain `R47FareLegs`, read by
  `ExpenseReportDocumentLoader`; the typed mode for Others, a leg's fare only when not 0; long routes wrap). Both
  engines. No database script. API 0.21.1 (patch); deploy backend only.

### 2026-12-13

- **ERS Stories, Employee** (PR #118). New kit `Document/help-video/stories/`: one story per role with
  the ERS Process cast plus a System Administrator and the ERS Guide who explains, and a roadmap scene of the
  story's stops. First story: Employee, "My first report" (21 scenes, eight stops), as
  `Document/ERS Story - Employee.mp4` and the click-through `stories/deck.html`. Second story: Level 1, "A report
  is waiting for you" (19 scenes, seven stops), `Document/ERS Story - Level 1.mp4`; the deck now holds both, picked
  by `#<key>` links or its Story menu. Third story: Level 2, "The final say" (16 scenes, five stops: Level 1's
  work, approve, return or reject, Override of a stuck Level 1, and Queries after a Not verified finding),
  `Document/ERS Story - Level 2.mp4`. Fourth story: Expense Verifier, "Checking the facts" (17 scenes, five stops:
  automatic and Finance requests, Pick up, checking gas and vehicle emergency lines, Record finding, what happens
  after), `Document/ERS Story - Expense Verifier.mp4`. Fifth story: Finance, "From approved to cleared" (21 scenes,
  six stops: the queue, credit, verifications and queries, Record receipts, Follow up and Aging, Clear for payment,
  plus Meal claims, Signatures and Budgets), `Document/ERS Story - Finance.mp4`. Sixth story: System
  Administrator, "Setting the rules of the road" (21 scenes, eight stops: accounts and links, roles, scope, rates,
  master data, the Rules tabs, Concerns, the Audit log), `Document/ERS Story - System Administrator.mp4`. All six
  stories are now in the videos and the deck, and in one combined video, `Document/ERS Stories.mp4`
  (`join_stories.py`: one opening, fades between stories, a chapter per story). `make_video.py`
  takes `CDP_PORT` to render one story while another builds. Docs only, no version change.
- **ERS Process motion deck** (PR #118). `Document/help-video/process/deck.html`: the ERS Process video's
  23 scenes as a click-through narrative motion deck for live training (same cast, props and reveals, paced by the
  presenter; narration as speaker notes). Reuses the kit's `characters.js`, `stage.js`, `scenes.js` and
  `player.js` unchanged. Docs only, no version change.

### 2026-12-11

- **Help → What's new** (PR #108). The Help page has a **What's new** strip with **See what's new**, which
  reopens the tour with every release up to the running version for the user's roles (`allSlidesFor`). This copy can
  be closed (✕, Esc, outside click; `WhatsNewDialog` `closable`) and doesn't change the "seen" record; the tour after
  sign-in stays mandatory. Release 0.39.0 adds a slide saying so. Frontend only, SPA 0.39.0 (minor).
- **What's new after sign-in** (PR #107). After a new SPA version, the first signed-in page shows a
  **What's new** tour that can't be skipped: one slide per change, **Back** / **Next**, and **Done** only on the last
  slide (no close button, no outside click or Esc). Each slide is for everyone or for some roles only. Users who missed
  several versions get them all in one tour; a browser that has seen none gets only the newest release. The tour shows
  before the Quote of the day, not while a password change is forced, and the last version seen is kept per user in
  the browser (`erfweb.whatsNew.<userId>`). The content lives in `src/features/whats-new/releases.ts`; the first entry
  (0.38.0) covers what PR #105 and #106 changed: the required report period box, the **This file is a** upload card
  (with PR Form), the Summary dates on phones, the Meal claims dates (Finance only) and **Master data → Document
  types** (System Administrator only). Frontend only, SPA 0.38.0 (minor).
- **Expense summary and Meal claims dates on phones** (PR #106). **From** and **To** stay side by side on phones with the
  calendar icon at the field's edge: new `shared/ui/AppDateField.vue` stretches Chrome's own icon, invisible, over the
  date (a tap anywhere opens the picker) and shows a Vuetify icon that opens it too (`showPicker`); before, Chrome's icon
  needed ~170 px and was cut off (`ExpenseSummaryView.vue`, `DailyMealClaimsView.vue`). Frontend only, SPA 0.37.1 (patch).
- **Document types are master data** (PR #105). The **Receipts → This file is a** list comes from the new
  **Master data → Document types** tab (`GET/POST/PUT /api/admin/master-data/document-types`, table
  `attachment_document_types`, script `035`, `SchemaVersion.Required` 35), so the System Administrator can add more
  receipt and form types (code, name, hint, order). Built-in types (the eight the Finance rules check) keep their code
  and stay active; their name, hint and order can change. Added types, and PR Form (seeded as one), are labels only:
  no line or filing needs them. The upload picker reads `GET /api/lookups/document-types` (cached 10 minutes) and the
  server refuses an inactive or unknown `documentType` (400). Attachments return `documentTypeName`. The enum
  `AttachmentDocumentType` keeps only the built-in types (`PurchaseRequestForm` removed; stored codes map through
  Domain `AttachmentDocumentCodes`). Finance rule messages keep the built-in names. API 0.21.0, SPA 0.37.0 (minor);
  apply `035`, deploy backend, then frontend.
- **Report period redesigned and required** (PR #105). The report header's Date from / Date to became one
  **Report period** box marked **Required** (From → To, quick picks This week, Last week, This month, Last month, a
  day count and range summary), moved above Purpose; a missing date blocks **Create report** / **Save changes** with
  an error and focus on it (`ReportPeriodField.vue`, `ReportHeaderForm.vue`, Help topic `create-report`). On phones
  From and To stack. The API enforces it as well: a header without both dates answers 400 on `dateFrom` / `dateTo`
  (Domain `ReportWorkflowRules.ReportPeriodErrors`), and filing refuses an older draft that has none. No database
  script. Minor; ships in API 0.21.0 and SPA 0.37.0 with the document types change above (SPA 0.36.0 was never
  released); deploy backend, then frontend.

### 2026-12-10

- **Receipts upload area redesigned** (PR #105). **This file is a** is now the top row of one upload
  card (type icon and name, chevron) above the drop area (**Choose a file**, or drop it here) or the Take photo /
  Choose file buttons. The type list opens as a bottom sheet on phones and tablets and as a menu on desktop (the
  dropdown and `AppPickerField` are gone there); each type has an icon and says which lines use it (e.g. Food receipt
  "For Representation lines"; `documentTypeOptions` `hint`, `icon` in `features/expenses/labels.ts`), no search and
  no Clear. Frontend only, SPA 0.35.1 (patch).
- **PR Form upload type** (PR #104). **Receipts → This file is a** offers **PR Form** (Purchase
  Request, `AttachmentDocumentType.PurchaseRequestForm`); it is a label only, no line or filing needs it. On phones
  and tablets the field opens a pop-up list (`AppPickerField`) instead of the dropdown; desktop keeps the dropdown.
  No database script (`document_type` is text). API 0.20.0, SPA 0.35.0 (minor); deploy backend, then frontend.
- **Search on the Scope page** (PR #103). The **Assignments** tab gets a search box that narrows the
  loaded list by signatory, covered or excluded person, department or who set it (in the browser, no new request;
  works with the level and Include inactive filters); the count reads "x of y assignments" while searching.
  Frontend only, SPA 0.34.0 (minor); no database script.
- **MDMPI.App Collection activity on the review page** (PR #102). The review page's calendar card is now
  the **Field calendar**: besides the CRM activities it lists the visits (Field, Deferred, with their outcome),
  bank deposits and CWT pick-ups a collector logged in the MDMPI.App mobile app, each marked **CRM** or
  **Collection**. ERFWeb reads MDMPI.App's database `mdmpi_app_db` directly with the read-only login `erfweb_reader`
  (new optional `ConnectionStrings:MdmpiApp`; script `Database/mdmpi_app/001_erfweb_reader.sql` creates the role
  with column grants, no GPS, plus collector/date indexes). A collector is linked by their MDMPI.App (Firebase)
  username on the user form (**MDMPI.App link**, picked from the collectors MDMPI.App has activity for;
  `users.mdmpi_app_username`, script `034`, `SchemaVersion.Required` 34). Each source fails on its own: the card says
  which one could not be loaded instead of failing (the CRM part used to answer 503). Picking a collector on the user
  form also fills an empty Full name, Username, Mobile no. and Email: the name from `mdmpi_app_db`, mobile and email
  from MDMPI.App's Firebase through a read-only service account (new optional `MdmpiAppFirebase` section,
  `GET /api/admin/mdmpi-app/collectors/{username}/profile`), and the CRM search starts with their surname.
  API 0.19.0 (0.18.0 was deployed before the Firebase lookup), SPA 0.33.0 (minor);
  apply `034` to `erms_db` and `mdmpi_app/001` to `mdmpi_app_db`, set the `erfweb_reader` password and
  `ConnectionStrings:MdmpiApp` on the server, deploy the backend, then the frontend.
- **Cookie notice and blocked-cookies message** (PR #101). The sign-in page says ERS uses only the
  cookies it needs (no tracking) and opens **What ERS stores**; the Help page has a **Cookies and privacy** section
  (`shared/ui/AppCookieList.vue`). When the browser blocks cookies (all cookies refused, or the session cookie
  dropped right after sign-in), the sign-in page tells the user to allow cookies for the site
  (`features/auth/cookies.ts`, `session.login` checks `/auth/me` once) instead of "Unable to sign in"; an antiforgery
  refusal after the retry, which a server-side problem can cause too, gets a neutral message that mentions cookies,
  trying again and IMS. No consent banner: both cookies are strictly necessary. Frontend only, SPA 0.32.0 (minor).
- **Clearing a search box no longer fails the page** (PR #100). Vuetify's clear button (✕) sets the field
  to `null`, and `search.value.trim()` then threw, so Users, My reports, Approvals and the Finance queue showed
  "Unable to load …" and the Scope coverage, Help, CRM activity and picker searches broke. The eight search fields
  now treat `null` as empty. Frontend only, SPA 0.31.4 (patch).
- **API responses compressed** (PR #99). Brotli or gzip for JSON, problem details and CSV exports
  (`ResponseCompressionSetup`, fastest level, `EnableForHttps`); `/api/auth` is never compressed (BREACH); PDFs and
  images are sent as they are. Before, nginx and the API sent JSON uncompressed over the shared link. No database
  script, no setting. API 0.17.5 (patch); deploy backend only.
- **Lookups cached in the browser** (PR #99). `shared/api/lookupCache.ts` keeps fare modes, departments,
  the Work With list, the user's vehicle and rates in memory for 10 minutes with one shared request for concurrent
  calls; the API modules clear the affected entries after Master data, user, rate, Rules page, vehicle and test-only
  saves, and sign-in and sign-out clear all. Reopening the report editor no longer refetches them. Frontend only, no
  database script. SPA 0.31.3 (patch).

### 2026-12-09

- **Several profiles on one target** (PR #98). A rate assignment now ends or clashes only with
  assignments of the **same profile** for the same target (`RateService.CreateAssignmentAsync` /
  `UpdateAssignmentAsync`, `RateAssignmentDialog.vue`). Before, a Meals profile could not be assigned to a job grade
  that already had a Lodging profile (409 overlap), and assigning it from a later date would have ended the Lodging
  one. Rates already resolve per category, so both apply. No database script. API 0.17.4, SPA 0.31.2 (patch);
  deploy backend, then frontend.
- **Usernames ignore case at sign-in** (PR #97). `UserAuthenticator` matches the username
  without regard to case (exact match first if two accounts differ only in case) and keeps the lockout count under
  the account's stored username; creating an account refuses a username that differs from another only in case;
  `App:TestRecipient` ignores case. No database script. API 0.17.3 (patch); deploy backend only.
- **R47 PDF readable on phones and tablets** (PR #96). Phone Chrome cannot show a PDF in a frame,
  so the R47 PDF page showed only a placeholder with the file's ID and an **Open** button. Below 960px the
  page now draws each R47 page as an image with pdf.js (`shared/pdfPreview.ts`, as the receipt check
  does), page 1 first; **Rotate** turns the pages and fits each one whole. Desktop keeps the PDF frame and
  Print. `views/reports/ReportPdfView.vue`. Frontend only, SPA 0.31.1 (patch).
- **New-address notice on the old site** (PR #95). Opened at `ersystemthreepointzero.onrender.com`,
  the sign-in page and every signed-in page show **ERS has a new address: erf.mdmpi.com.ph** with a
  **Go to erf.mdmpi.com.ph** button that opens the same page there (an old email link still lands on its
  report). Nothing shows at the new address. `shared/siteAddress.ts`, `shared/ui/AppMovedNotice.vue`. Remove
  both once the old address is switched off. Frontend only, SPA 0.31.0 (minor).
- **Frontend live at https://erf.mdmpi.com.ph** (PR #95). Render custom domain with a GoDaddy CNAME
  `erf` → `ersystemthreepointzero.onrender.com`; the server's `Cors:AllowedOrigins` lists both addresses, and
  sign-in on iPhone Safari works there. Phases 1 and 2 of
  [Move the frontend to a mdmpi.com.ph address](#move-the-frontend-to-a-mdmpicomph-address-fixes-sign-in-on-iphone)
  are done; `Smtp:AppUrl` (phase 3) and switching off the old address (phase 4) are not yet. Same change corrects
  that guide: after `CrossSiteCookies` is `false` the antiforgery cookie is `SameSite=Strict` (the session cookie
  `Lax`); step 10 and the **Check** line said `lax` for both. Docs only, no version change.
- **Level 2 no longer sees Scope and Rates either** (PR #94). **Signatory structure** (`/scope`, `/rates`)
  is now for Finance and the System Administrator only; the `EntitlementReader` policy answers 403 to signatories
  who hold neither role. No database script. API 0.17.2, SPA 0.30.4 (patch); deploy backend, then frontend.
- **Maintenance script `Database/maintenance/delete_user_reports.sql`** (PR #105): deletes one
  employee's expense reports (`employee_user_id`; username matched exactly, else ignoring case) with everything
  tied to them, optionally only some statuses or a report period; previews counts unless `dry_run` is false; the
  account itself is not touched; audited `Reports.DeletedByUserScript`. No numbered script, no version change.
- **Maintenance script `Database/maintenance/delete_department_reports.sql`** (PR #105): deletes one
  department's expense reports (by the department they were filed under; drafts by the picked or main department)
  with everything tied to them, optionally only some statuses or a report period; previews counts unless `dry_run`
  is false; audited `Reports.DeletedByDepartmentScript`. No numbered script, no version change.
- **Level 1 no longer sees Scope and Rates** (PR #93). The **Signatory structure** menu group and the
  `/scope` and `/rates` pages are for Level 2, Finance and the System Administrator only; the API's
  `EntitlementReader` policy (every `GET /api/scope/*` and `/api/rates/*`) now answers 403 to a Level 1 who holds
  none of those roles. Level 1 had read-only access to every scope assignment and rate profile in the company. No
  database script. API 0.17.1, SPA 0.30.3 (patch); deploy backend, then frontend.
- **Committed SPA `.env` back to `VITE_APP_MODE=prod`** (PR #92). Commit `15b689a` left it at `test`,
  and Render builds from this file, so the live site showed the red **TEST** chip and the System Administrator's
  test-only **Delete** buttons (the API still refused the deletes while its `App:Mode` was `Production`). Use
  `.env.local` for a test build. Frontend only, SPA 0.30.2 (patch).
- **Guide: move the frontend to a mdmpi.com.ph address** (PR #92). iPhone, iPad and Mac Safari users
  cannot sign in because Safari blocks the API's cross-site cookies (`onrender.com` → `sr.mdmpi.com.ph`). New
  section [Move the frontend to a mdmpi.com.ph address](#move-the-frontend-to-a-mdmpicomph-address-fixes-sign-in-on-iphone)
  in the Deployment guide: Render custom domain, DNS CNAME, both origins in `Cors:AllowedOrigins`, `Smtp:AppUrl`,
  then `CrossSiteCookies: false`, with checks and a way back. The Troubleshooting row links to it. Docs only, no
  version change.

### 2026-12-08

- **ERS process video** (PR #105). `Document/ERS Process.mp4` (7:11, 1920x1080, 26 MB) follows one
  made-up report from filing to clearing with an animated cast, one person per role (Employee, Level 1, Level 2,
  Expense Verifier, Finance), for training sessions; not on the Help page. Story: client visit, filing, Level 1
  told and checking lines beside receipts, side stories (returned and re-filed, a mistyped taxi amount lowered to
  the receipt with the reason "Wrong amount entered"),
  Level 2 final approval, Finance credits without waiting for the paper, verification (only Gas and Vehicle
  emergency purchase lines, or any line Finance doubts; the request opens by itself at final approval; the
  finding goes to Finance and the report is not cleared until it is closed), Finance follow up, what Finance can do when the paper never comes (report stays Pending, repeated follow-ups, aging report, receipts incomplete, no clearing), the signed R47
  and original receipts, texts, emails and daily reminders, Contact IMS, and one approval when one person holds
  both Level 1 and Level 2 scope for a department (set on the Scope page, so ERS follows the department's paper
  route; `ApprovalRouting` drops the second step). Same opening, logo glide and stock music
  as the orientation video. Build kit `Document/help-video/process/` (`characters.js`/`.css`, `scenes.js`
  storyboard and narration, `stage.js`/`.css`, `storyboard.html`, `player.js`, `frames.mjs`, `make_video.py`).
  Docs only, no version change.

### 2026-12-03

- **Help videos cover Contact IMS** (PR #90). The filing video gets a **Getting help** part (Report a
  problem, the Contact IMS form, screenshots, Concerns; now 8:02), the System Administrator video the **Contact IMS
  (concerns)** Rules card and answering a concern (now 10:07), and the Introduction's Need help? slide names Report a
  problem (6:26; `Document/ERS Introduction.mp4` copied again). New Help topics `help-report-problem`, `help-concerns`,
  `admin-contact-ims`, `admin-answer-concern`; admin start times from R47 designer on moved; `?v=` raised for the three
  videos. Shots from the live site (names blurred); one real TEST concern was sent for them, SUP-2026-000003 (delete it
  with `delete_support_concerns.sql`). Same change fixes the Contact IMS form's **Report** picker, which sent the
  report's name instead of its ID (400 "not valid for ReportId"). Frontend only, SPA 0.30.1 (patch).
- **Role guides cover Contact IMS** (PR #90). `Document/ERFWeb Employee Filing Guide` gets a **Getting help:
  Contact IMS** section (Report a problem, Add image and paste, following replies under Concerns) and three Common
  problems rows; the **Administrator Guide** gets **Rules → Contact IMS (concerns)** (recipients, categories, limit,
  office phone), **Answer a concern** under Everyday tasks and three Common problems rows; the Signatory, Finance and
  Expense Verifier guides get a short **Need help?** note (Finance: answering as a recipient). The Employee Filing
  and Administrator guides carry screenshots of the live screens (names blurred). Word and PDF re-exported (PDFs now
  all from Word).
- **Screenshots on Contact IMS concerns** (PR #89). **Report a problem** (the message icon in the header,
  desktop and phone, while Contact IMS is on) captures the page as the user sees it and opens the Contact IMS form
  with it attached; the form also takes **Add image** and pasted screenshots (Ctrl+V), up to 3, shrunk in the browser
  to JPEG (≤1600 px). They go **only as attachments of the IMS email** and are never stored in ERS; the SMS says how
  many came by email. `POST /api/support/concerns` also accepts `multipart/form-data` with `screenshots` (PNG, JPEG or
  WebP by their bytes, ≤2 MB each, Domain `SupportScreenshotRules`); the JSON form still works. The form now opens
  from any page (one shared form in the layout). New SPA dependency `html-to-image` pinned to 1.11.11 (MIT). No
  database script. API 0.17.0, SPA 0.30.0 (minor); deploy the backend, then the frontend.
- **Contact IMS (concerns)** (PR #88). A signed-in user sends IMS a concern from the Help page
  (**Contact IMS**: category, subject, message, optionally one of their own reports; the page and ERS version go
  along). It is saved first, then sent by SMS (Lasius) and email (SMTP) to the recipients the System Administrator
  picks on **Rules → Notifications and sign-in → Contact IMS (concerns)** (per account: SMS, Email, categories;
  on/off, sender confirmation, daily limit per user, office phone and hours). Everyone follows their own concerns on
  the new **Concerns** page (`/concerns`, Help group in the navigation); recipients and the System Administrator
  answer and close the open ones, and each reply reaches the other side by SMS and email. The sign-in page shows the
  office phone while Contact IMS is on. Script `033` (`support_concerns`, `support_concern_replies`,
  `support_concern_deliveries`; `SchemaVersion.Required` 33). API 0.16.0, SPA 0.29.0 (minor); apply `033`, deploy
  the backend, then the frontend, then switch it on and add recipients on the Rules page. Maintenance script
  `Database/maintenance/delete_support_concerns.sql` deletes test concerns (one, one sender's, or all).
- **ERS orientation video** (PR #91). `Document/ERS Orientation.mp4` is a narrated 1920x1080 video of
  the 14-slide ERS orientation deck for training sessions: each item rises in as it is spoken, earlier ones dim,
  and slides change with fades and slides. Same content as the Help page Introduction, in the deck's look; its "Where to get help" slide points to
  **Contact IMS** on the Help page and the **Concerns** page for replies. Build
  kit: `Document/help-video/orientation/` (`deck/` copy of the slides, `narration.py`, `render.js`, `frames.mjs`
  drives a headless Chrome or Edge frame by frame, `make_video.py`). It opens with a 9.6-second animated title
  (`intro.html`: the app's Ledger E logo builds bar by bar, then the ERS wordmark, title and role colours, music only). The logo also sits above the cover
  title and in the top-right corner of every other slide (deck and video); in the video it glides from the opening
  to the cover and from the cover to the corner instead of fading. Background music (a supplied stock
  track through `MUSIC`, or `music.py`'s synthesized one) ducks under the voice. Not on the Help page; docs only, no version
  change.

### 2026-12-01

- **Finance actions on the review page** (PR #87). Finance opening a report from the queue gets the
  queue's **Follow up**, **Receipts** and **Clear for payment** in the report's **Finance** card (new shared
  `features/finance/components/FinanceQueueActions.vue`, used by the queue too). No API or database change.
  SPA 0.28.0 (minor).
- **Maintenance script `create_test_users.sql`** (PR #86). Creates `test.employee`, `test.l1` (Signatory
  Level 1) and `test.l2` (Signatory Level 2) with by-name scope for `test.employee` only, using a supplied password
  hash. Maintenance script only; no version change.
- **Help: Introduction video** (PR #86). A new first Help tab, **Introduction**, for every signed-in
  user (`public/help/erfweb-intro-guide.mp4`, 6:19, 2.4 MB; HD 6.4 MB, also `Document/ERS Introduction.mp4` for
  training sessions; 11 `intro-*` questions): the goal "reimbursed without delay", where to open ERS, what you get,
  the journey of a report, one slide per role (employee, signatories, Expense Verifier, Finance, System
  Administrator), Finance crediting the reimbursement once a report is fully approved (no wait for the paper) and
  then monitoring and clearing it, the printed R47 signed by the employee and their manager plus the original
  receipts still going to Finance (Finance strictly monitors it), and whom to contact (IMS for ERS, Finance for
  receipts). Slides only, with no app screenshots, since new staff do not know the screens yet. It calls the
  application the **Expense Report System (ERS)** (narration spells "E R S"; ERFWeb appears only in small text on
  the title card), uses the app's "Ledger" palette (brass accent, one colour per role, amber numbered paper rules
  with an R47 drawing) and is paced for first-time viewers: crossfades, each slide item revealed as it is spoken, a
  2 to 3 second hold after each slide and a progress bar. Build kit: `build.py intro`, `scenes_intro.py` (`PACED`,
  `SLIDES`), `chapters_intro.json`. Same change: the report's **Finance** card (`FinanceSummaryCard.vue`) no longer
  says payment waits for the receipts or a verification; it says the reimbursement does not wait for the signed R47
  and receipts, Finance monitors every report until they arrive, and clears it once a verification is done. The
  **Clear for payment** button and the **Cleared for payment** status keep their names. Frontend only, SPA 0.27.0
  (minor).
- **Report emails link to the report** (PR #85). Every report email (filing, approvals, return,
  rejection, verification steps, SLA reminders and **Email** from the R47 page) ends with "Open the report in
  ERFWeb:" and a link `<SPA>/open/{reportId}` when the new optional setting `Smtp:AppUrl` (the SPA address) is set;
  without it the email says to sign in, as before. The new SPA page `/open/:id` (sign-in required; the login page
  returns to it) sends the employee who filed the report to their report and a signatory, Finance or Expense
  Verifier to the review page, so one email to all of them carries one link (Domain `ReportLinkRules`). SMS is
  unchanged. No database script. API 0.15.0, SPA 0.26.0 (minor); deploy the frontend, then the backend, then set
  `Smtp:AppUrl` on the server.

### 2026-11-26

- **Review page side panel scrolls on short windows** (PR #83). The approver review page's sticky
  right-hand panel (`.review__side`: totals, approval, Finance, Receipts) gets the same fix as the report editor:
  on a window shorter than the panel it scrolls on its own, so Receipts can be reached. Tall windows, phones and
  tablets are unchanged. Frontend only, SPA 0.25.1 (patch).
- **`unlock_user.sql` for all accounts except System Administrators** (PR #84). New switch
  `all_except_sysadmin` clears lockouts and sets the supplied password hash on every account without an active
  System Administrator role; inactive accounts stay inactive, `delete_reports` is refused in that mode. The audit
  event now records counts (`users`, `locksCleared`, `reactivated`). Maintenance script only; no version change.
- **Help: System Administrator video** (PR #82). System Administrators get a Help tab,
  **System Administrator**: a narrated 9:01 video (`public/help/erfweb-admin-guide.mp4`, 5.1 MB; HD 17.9 MB) from
  sharp 1920x1080 screenshots, with 19 `admin-*` questions covering Users (new user, roles, signature, reset
  password, deactivate), Scope and Coverage, Rates (lines, new version, assignments, who gets what), Master data,
  every Rules tab (Approvals, Filing and Finance with each Finance rule, R47, Notifications and sign-in), the R47
  designer and the Audit log. `HelpView` adds the tab for the SystemAdministrator role. Build kit: `build.py admin`,
  `scenes_admin.py`, `chapters_admin.json`, `ad-` blur boxes. All five role videos now exist. Frontend only, SPA
  0.25.0 (minor).
- **Help: HD plays in the player** (PR #81). The **Download HD** button under each Help video is
  replaced by a **Standard | HD (size)** switch: HD plays the 1920x1080 copy in the same player and carries on
  from the same second (still playing if it was); Standard (720p) stays the default, so the HD file is fetched only
  when a viewer picks HD. If the HD file cannot load, the player falls back to Standard. Frontend only, SPA 0.24.0
  (minor).
- **Report editor side panel scrolls on short windows** (PR #80). On a desktop window shorter than
  the panel (e.g. 1280x720) the sticky right-hand panel of the report editor (`.editor__side`: totals, Before you
  file, approval, Finance, verification, Receipts) now scrolls on its own, so the Receipts card can be reached;
  before, its bottom could never scroll into view. Tall windows, phones and tablets are unchanged. Frontend only,
  same release as the sharp filing video (SPA 0.23.3, patch).
- **Help: sharp filing video** (PR #80). The Filing a report video is re-shot from 1920x1080
  screenshots (`capture.mjs`), so all four Help videos and their HD downloads are now sharp in full screen. Same
  scenes, narration and start times (7:00); HD 13.5 MB; `?v=3`. Frontend only, SPA 0.23.3 (patch).
- **Help: sharp approving video** (PR #79). The Approving reports video is re-shot from 1920x1080
  screenshots (`capture.mjs`), so it and its HD download (now 10.2 MB) stay sharp in full screen. Same scenes,
  narration and start times (6:06); `?v=3`. Only the filing video is still from 800x450 shots. Frontend only,
  SPA 0.23.2 (patch).
- **Help: sharp Finance video** (PR #78). The Finance video is re-shot from 1920x1080 screenshots
  (`capture.mjs`), so it and its HD download (now 6.0 MB) stay sharp in full screen. The Under verification
  scene is folded into the verification scene (3:26, 14 scenes); later start times moved, `?v=2`. Frontend only,
  SPA 0.23.1 (patch).
- **Help: download in HD** (PR #77). Each Help tab has **Download HD (size)** under the video: a
  1920x1080 copy of that video (`public/help/<video>-hd.mp4`, 4.1 to 14.6 MB, 38 MB for all four) built with `build.py <name> --hd` from the
  same voice. The Expense Verifier video is re-shot from sharp 1920x1080 screenshots (`capture.mjs`, Chrome at
  CSS 1280x720 x1.5; now 2:31, start times moved, `?v=2`); the other three still come from 800x450 shots, so
  their HD copies look soft in full screen until re-shot. `redact.py` scales its 800x450 boxes. It is a plain download link, so the file is fetched only when the user clicks it;
  the player still streams the small 720p file. `HELP_VIDEOS` entries carry `hd: { url, size }`. Frontend only,
  SPA 0.23.0 (minor).
- **Help: Expense Verifier video** (PR #76). Expense Verifiers get a **Help** tab, **Expense Verifier**:
  a narrated 2:25 video (`public/help/erfweb-verifier-guide.mp4`, 1.2 MB, names blurred) with 7 questions
  (`verifier-*`: where requests come from, read-only report, Pick up, checking receipts side by side, recording a
  finding, what happens after it, My findings). `HelpView` adds the tab for the ExpenseVerifier role. Build kit:
  `build.py verifier`, `scenes_verifier.py`, `chapters_verifier.json`, `v-` blur boxes in `redact.py`. The Help page
  section below now lists the Finance and Expense Verifier tabs. Frontend only, SPA 0.22.0 (minor).
- **Help: Finance video** (PR #75). Finance users get a third **Help** tab, **Finance**: a narrated 3:26
  video (`public/help/erfweb-finance-guide.mp4`, 2.0 MB, names blurred) with 12 questions (`finance-*`: the Finance
  queue and aging, recording receipts, follow-up SMS, clearing for payment, asking for a line to be verified,
  Under verification, signatures, meal claims, summary, budgets). `HelpView` adds the tab for the Finance role;
  `HelpContent` takes its search hint per video. Build kit: `build.py finance`, `scenes_finance.py`,
  `chapters_finance.json`, `f-` blur boxes in `redact.py`. Frontend only, SPA 0.21.0 (minor).

### 2026-11-24

- **Help videos show reports for other departments** (PR #74). The filing video (now 7:00, 4.0 MB) has a
  scene on picking the **Department** on New report; the approving video (now 6:06, 3.2 MB) re-shoots the review
  page, which shows the department next to the report type, and says why such a report reaches that department's
  approvers. Two new Help questions (`report-department`, `approve-other-department`); every later start time in
  `topics.ts` moved with the videos, and both videos are `?v=2`. Build kit: `scenes.py` (`03c-new-report-department`),
  `scenes_approving.py`, `redact.py`. Frontend only, SPA 0.20.1 (patch).
- **Reports for other departments** (PR #73). An employee who works for more than one department can
  charge a report to one of them, and that department's approvers sign it. The System Administrator allows it per
  person on the user form (**Can file reports for other departments** plus **Other departments**; script `032`,
  `users.multi_department_enabled` / `other_department_ids`). The employee picks the **Department** in Report details
  (shown only when there is a choice); it is stored as `expense_reports.charged_department_id` (null = main department),
  routes the approval and is snapshotted into `department_id` at filing, so the cost center budget follows it. Rules page,
  Approvals tab, **Reports for other departments**: who signs when the employee also has a by-name approver (default:
  the other department's approvers) and whose rates apply (default: the main department). Turning the switch off never
  touches filed reports; a draft or returned report charged elsewhere is refused at filing until moved back to the main
  department. The review page shows the report's department. API 0.14.0, SPA 0.20.0 (minor); apply `032`, deploy the
  backend before the frontend.
- **Help for signatories** (PR #72). Level 1 and Level 2 signatories get a second **Help** tab,
  **Approving reports**: a narrated 5:54 video (`public/help/erfweb-approving-guide.mp4`, 3.1 MB, names blurred) with
  21 questions (finding reports, the review page, Check receipts side by side, the CRM calendar, Approve / Return /
  Reject, approving from the R47 PDF, lowering a line (Level 1), override and Queries (Level 2), delegations, budgets,
  summary). Employees without a signatory role see only **Filing a report**. The ERFWeb Signatory Guide (Word/PDF in
  `Document/`) adds the Dashboard card, Check receipts side by side, the CRM calendar and Reports I sign for.
  Frontend only, no database script. SPA 0.19.0 (minor).
- **Rates resolve per category** (PR #72). A person's rates no longer come from one profile: each
  category (and meal) takes its line from the highest-ranked assignment (Individual > Grade > Department > Company)
  whose profile has it. Before, the Lodging profiles assigned by job grade from 2026-11-19 hid the department
  MEALS profile, so meals pre-filled ₱0 from that date. `GET /api/rates/resolve` adds `sources`; **Check who gets
  what** lists them and names each line's profile. No database script. API 0.13.0 (minor), SPA 0.18.1 (patch);
  deploy backend before frontend.
- **Check receipts side by side** (PR #71). On the review page, approvers, Expense Verifiers and
  Finance open **Check receipts side by side** (Expense lines card) or select a file in **Receipts**: a full-screen
  view with every expense line listed in full and one receipt previewed at a time (phones and upright tablets:
  receipt on top, the lines below, Return and Approve in a bottom bar). Pinch or buttons to zoom, rotate, swipe or
  ‹ › for the next receipt, ↑/↓ and ←/→ keys; PDF receipts on phones and tablets are drawn in place with pdf.js
  (new SPA dependency `pdfjs-dist` 4.10.38, Apache-2.0, loaded only when needed); Approve, Return and Lower this
  amount work from it. Receipts are still attached to the report, not to a line. See "Checking receipts on the
  review page". Frontend only, SPA 0.18.0 (minor); no database script.

### 2026-11-23

- **Maintenance script `unlock_user.sql`** (PR #70). Lets one account sign
  in again: clears its sign-in lockout and, by switches at the top, reactivates it, sets a password hash you supply
  (a new password must then be chosen at the next sign-in; empty keeps the password) and deletes all of that user's
  expense reports with everything tied to them (off by default); works for `admin` too. Documented under "Letting
  one account sign in again". Maintenance script only; no numbered database script, no version change.
- **Help page** (PR #67). **Help** in the menu (`/help`, signed-in users) plays a narrated 6:45 video of
  filing a report beside a searchable list of questions (creating a report, each of the 11 expense categories, From
  CRM, OR no. and VAT, cash advance, receipts, filing); selecting a question plays the video from that part and shows
  a written answer. A **?** in the expense line window opens the question for the picked category in a new tab. The
  video is `public/help/erfweb-filing-guide.mp4` (3.8 MB: 720p at 5 fps, mono voice; names blurred, since Render
  serves it without sign-in); its build
  kit is `Document/help-video/`. Its address is one setting (`HELP_VIDEO_URL`, with a `?v=` cache version) that may
  also be an `https://` URL; a missing or failing video shows a notice and the answers stay. Frontend only, no database script. SPA 0.17.0 (minor).

### 2026-11-20

- **Leave and other activities on the CRM calendar** (PR #68). The review page's **CRM calendar** card
  shows the claimant's VL, SL, Holiday, Convention, MDMPI Office, EnRoute and Others entries from the CRM calendar as
  whole-day **Other activity** rows, and warns on a VL, SL or Holiday day that has expense lines (notice only). The
  server asks the CRM activity API with the new `includeLeave=true` (CRM change on its own branch,
  `feat/erf-activities-leave`); the line picker never does, and leave is never claimable. No database script. API
  0.12.0, SPA 0.16.0 (minor); deploy the CRM and the backend before the frontend (any order works, leave just shows
  once both are live).
- **CRM calendar decision recorded** (PR #66). `Document/CRM-API-Integration-Spec.md` section 8 and the
  CRM calendar section below record how the review page reads the claimant's CRM calendar and why the FWMS iframe
  embed page is not used. Docs only, no version change.
- **Same visit, other expense** (PR #65). After **Add line** the line dialog offers **Same visit, other
  expense**: the next line keeps the date, expense type, Location, Work with, service details, remarks and CRM
  links of the line just added, and only category, particulars, amount, VAT and Invoice/OR start over (e.g. Parking
  and Toll at one place). Frontend only, SPA 0.15.0 (minor); no database script.
- **CRM calendar on the review page** (PR #64). A signatory reviewing someone's report sees a **CRM
  calendar** card under **Expense lines**: one row per day of the report period with the claimant's CRM activities
  (time, customer, type, service no., instrument and serial, Lead or Companion, work with; Open and Cancelled greyed;
  **On this report** when a line uses it), and a warning on a day that has expense lines but no CRM activity. The
  server reads the claimant's CRM link (`users.crm_employee_id`) and calls the CRM activity API, so nobody signs in
  to FWMS (`GET /api/reports/{id}/crm-calendar`, Approver policy plus report view access; Domain
  `CrmCalendarRules`). The CRM activity's start time is now read too. No database script. API 0.11.0, SPA 0.14.0
  (minor); deploy the backend before the frontend.
- **Fleet card rule for Gas** (PR #62). An employee with a company fleet card (new **Has a fleet card**
  switch on the user form, `users.has_fleet_card`, script `031`, `SchemaVersion.Required` 31) is reimbursed for Gas
  only when the card could not be used: the Reason on their Gas line must be one of the reasons on **Rules → Filing
  and Finance → Finance rules → Fleet card** (on by default, 11 suggested reasons such as "Fleet card offline or
  system down", "No Shell station in the area", "Coding: issued vehicle coded, used another vehicle"; editable; an
  optional switch lets holders type another reason). Refused on save (400 on `particulars`) and at filing; the line
  dialog offers only those reasons with a note. Employees without a card and vehicle emergency purchases are
  unchanged. API 0.10.0, SPA 0.13.0 (minor); apply `031`, deploy backend before frontend.
- **Category tiles grouped by kind** (PR #61). The line dialog lists Meals,
  Lodging, Transportation, Gas, Toll, Parking, Vehicle emergency, Representation, Sponsorship, Demo, then Others
  last. Frontend only, in SPA 0.12.0.
- **Each meal once a day** (PR #61). A Meals line that repeats a meal the same
  employee already claimed that day (this report or another report that is not Rejected) is refused, with the
  message under the meal chips; filing checks again. In API 0.9.0.
- **Line date stays in the report period** (PR #61). The **Add expense line** Date
  picker offers only the report period's days, shows "Report period: <from> to <to>" under it, starts on a date
  inside the period, and a date typed outside it shows an error and cannot be saved. The server already refused
  such dates. After **Add line** the dialog asks whether the next line is on the next date (**Stay on** / **Go to**),
  except on the period's last day. Frontend only, in SPA 0.12.0.
- **Reason choices when lowering a line** (PR #61). The approver's **Lower this
  amount** dialog offers common reasons as chips; a pick fills the reason, which stays editable. On a line someone
  else paid for as Work With, **Paid by Work With** names them, the meal and their report. Frontend only, in SPA
  0.12.0.

### 2026-11-19

- **Maintenance scripts brought up to date** (PR #61). `delete_users_keep_admin.sql` clears
  `cost_center_budgets.updated_by_user_id` (script `022`), without which its last `DELETE FROM users` failed and
  rolled everything back, and removes deleted users from `expense_lines.work_with_user_ids` (script `030`).
  `reset_data_keep_admins.sql` deletes the cost center budgets before the cost centers (it failed the same way) and
  says it keeps the job grades. No version change.
- **Work With meals, Finance rules phase 7** (PR #61). Someone tagged as Work With on another
  employee's report (draft or filed, never Rejected) can no longer claim the meal the filer claimed that day: their line is refused on save and their report
  cannot be filed, with a message naming the filer, meal and date. **Rules → Finance rules → Work With meals** turns it
  on or off (on) and sets what the tag covers (Finance question 3): **The same meal on that date** (default) or **Any
  expense on that date**. The filer sees a notice under **Work with** while tagging. If
  the tagged person claimed the meal first, the payer's line still saves (the one who paid claims it): both lines
  show a warning naming the other person, report and state, for the approver (lower or return the line) and
  Finance. No verification request: the Expense Verifier has no part in meals. Tags are the picked names matched
  to accounts when the line is saved (`expense_lines.work_with_user_ids`, script `030`, `SchemaVersion.Required` 30);
  older lines tag nobody. API 0.9.0, SPA 0.12.0 (minor); apply `030`, deploy backend before frontend.
- **Verification card reads as a conversation** (PR #60). Each request on the review and report
  pages shows a step bar (Asked, Picked up, finding, and Sent to Level 2 / decision when needed), then a thread:
  automatic requests as "Opened automatically when <approver> gave final approval" with the Finance rule, the
  verifier picking it up, the finding, Finance's query to Level 2 and Level 2's decision, each with name, role and
  time. A footer says whose turn it is and since when, with that person's button, or how it ended; the header pill
  shows the outcome (Let through, Returned, Rejected, Verified) instead of Closed. The **Verifications** queue rows
  (Expense Verifier) and Level 2's **Queries** rows show one outcome pill instead of three, a trail of what happened
  after the finding (your finding, Finance sent it to Level 2, Level 2 decided, or who it waits on) and a closing line
  such as "Closed. Finance can clear the report."; automatic requests read "Finance rule" and "Opened automatically
  on <approver>'s final approval". Frontend only, SPA 0.11.1 (patch).
- **Test mode sends every SMS and email to one account** (PR #59, same release as phase 6, API
  0.8.0). With `App:Mode` `Test`, the SMS and email gateways (`TestModeSmsGateway`, `TestModeEmailGateway`) send
  everything (workflow and verification notices, Email R47, SLA reminders) to the user named by the new
  `App:TestRecipient` (username) instead of the real recipients, marked `[TEST]`; an email says how many recipients
  it was meant for. With no such active user, mobile number or email, nothing is sent. No database script.
- **Gas and Vehicle emergency purchase verification, Finance rules phase 6** (PR #59). New **Gas** and
  **Vehicle emergency purchase** categories for the issued vehicle, printed under OTHERS on the R47; their
  Particulars read **reason - vehicle model - plate no.** (three fields in the line dialog, checked by the server).
  **Rules → Filing and Finance → Finance rules → Gas and Vehicle emergency purchase** switches each on or off and
  sets how it is verified (Finance questions 6 and 7): **Both** (default: the receipt before filing and an Expense
  Verifier after approval), **Expense Verifier after approval**, **Document attached before filing** (new upload
  types **Gas receipt** and **Vehicle purchase receipt**; a vehicle emergency purchase also needs the ISO **Job Order
  (JO)**, form R42, checked like the R94 attendance sheet) or **No extra check**. With a verifier, final approval
  opens a verification request for each such line (raised by the final approver, audited `VerificationRequested`
  with `automatic`), the Expense Verifiers are notified, and Finance cannot clear the report until each is closed.
  Saved vehicle: after saving such a line with a vehicle the employee has not saved, ERFWeb asks **Save to my
  details**; new Gas and Vehicle emergency purchase lines then fill in the model and plate (`users.vehicle_model`,
  `users.vehicle_plate_no`, script `029`, `SchemaVersion.Required` 29). API 0.8.0, SPA 0.11.0 (minor); apply `029`,
  deploy the backend, then the frontend.
- **Docs: database script list and backup setup brought up to date** (PR #59). The script list
  includes `028_job_grades.sql`; **Backups and monitoring** names the backup folder as `<BACKUP FOLDER>` (live
  server `C:\ERFWeb-Backups`) and explains that on a workgroup server the tasks must run as a local backup account
  with a saved share login, since SYSTEM gets "Access is denied" on the share. No version change.
- **Docs: setting the backup task's account by hand** (PR #59). **Backups and monitoring** and
  `Backend/tools/README.txt` explain how to run **ERFWeb Database Backup** as an account with a saved share login
  from Task Scheduler (as on the live server), what breaks it, and a logon-failure troubleshooting row. No version
  change.
- **Job grades are master data** (PR #58). The System Administrator adds and renames grades on
  **Master data → Job grades** (`GET/POST/PUT /api/admin/master-data/job-grades`, table `job_grades`, script `028`,
  `SchemaVersion.Required` 28). Script `028` seeds the first three (`Staff`, `Specialist`, `Supervisor`). A grade's
  code cannot change once created (users and Grade rate assignments store it); the name can, and a grade is
  deactivated, never deleted. The user form and the Grade rate assignment dialog list the active grades; a record
  whose grade was deactivated keeps it. Replaces the fixed list of PR #57 (Domain `JobGrades` removed). API 0.7.0,
  SPA 0.10.0 (minor); apply `028`, deploy backend before frontend.
- **Wording fix** (PR #57). The filing message for a missing document says "a food or meal receipt", not
  "an food or meal receipt" (`CategoryDocumentRules` picks a or an from the document's label). Same release.
- **Job grade is a required dropdown** (PR #57). Creating or editing a user needs one of three job
  grades: Staff, Specialists/Engineers, or Team Leaders/Supervisors/Assistant Managers (Domain `JobGrades`). The
  short code (`Staff`, `Specialist`, `Supervisor`) is stored in `users.job_grade`; screens show the label. A
  **Grade** rate assignment uses the same list. Anything else is refused (400 on `jobGrade`). Users and grade
  rate assignments with an older free-text grade keep it until edited, and a grade rate stops matching once its
  people move to the new codes, so fix those first. No database script. Same release as Lodging (API 0.6.0,
  SPA 0.9.0).
- **Demo attendance sheet must be form R94** (PR #57). An upload marked **ISO attendance sheet** is
  searched for the form code (the R94's header prints "Document Code: R94"): a PDF whose text shows it is saved as
  **Code found**; a photo, a scan or a PDF without it asks the employee "Is this the attendance sheet?" and is saved
  as **Confirmed by employee** only when they confirm, otherwise refused (400 on `formCodeConfirmed`). The Receipts
  panel shows the result on each sheet so Finance knows which to check against the original. A Demo line, and
  filing, count only sheets with a result, so sheets uploaded before this change must be uploaded again. The code is
  set on **Rules → Filing and Finance → Finance rules → Demo** (`demoFormCode`, default `R94`). PDF text is read with
  **PdfPig** (Apache-2.0, new dependency; see [PDF libraries](#pdf-libraries--which-one-to-use)); only the outcome is
  logged. Script `027` (`receipt_attachments.form_code_check`, `SchemaVersion.Required` 27). Same release as
  Lodging (API 0.6.0, SPA 0.9.0); apply `027`, deploy the backend, then the frontend.
- **Lodging, Finance rules phase 5** (PR #57). New **Lodging** category, printed under OTHERS on the R47:
  the employee enters the amount **Per night** and the **Nights** (the multiplier); the line computation reads
  "(3 Nights) * 1500". **Rules → Filing and Finance → Finance rules → Lodging** switches it on or off and sets where
  the rate comes from (Finance question 5): **Rate profile** (default: the Lodging line of the employee's rate
  profile on the expense date, set on the Rates page) or **Flat amount** (one per-night amount for everyone).
  The line dialog pre-fills the rate (`/api/lookups/my-rates` returns `lodgingRate`); with **Refuse an amount per
  night above the lodging rate** on (default), the server refuses a higher amount (400 on `amount`); no rate set
  means no limit. A Lodging line needs the official receipt from the hotel or lodging attached first (upload type
  **Lodging receipt**; a plain Receipt does not count; checked again at filing), switched by **Lodging needs the
  official receipt from the hotel or lodging** (default on). Rates by location are not supported. No database
  script. API 0.6.0, SPA 0.9.0 (minor); deploy the backend before the frontend.

### 2026-11-12

- **Approvals up front for signatories** (PR #55). A signatory's **Dashboard** shows a **For your approval**
  card (only while reports wait for them): the pending count, up to five reports with employee, reference, whose
  turn it is and days waiting, a tap opens the review, and **All approvals** opens the inbox. **Approvals** takes the
  fourth main slot (phone bottom bar and rail) for signatories instead of **Summary**, which moves to a Reports card
  on the More page (rail group). Uses the existing `GET /api/approvals?view=Pending`; no backend change. SPA 0.8.0
  (minor, raises this PR's 0.7.2 patch); no database script.
- **More page on phones** (PR #55). The bottom bar's **More** opens a full page (`/more`) instead of a
  dropdown over the screen: a profile card (initials, name, roles), the sections not in the bottom bar as cards
  (Work queues, Signatory structure, Administration, Wellness), Appearance as one Light / Dark / System switch,
  Change password, and a separate red **Sign out**. The More tab stays highlighted on the sections it opens (never on a
  page that has its own bottom-bar tab), and on a
  phone each of them (and Change password) has a Back arrow to More, since they have no other way back. **Rates** lists
  its profiles as rows on phones (name and status, then lines in force and assignments) instead of a cut-off table, and
  so do a profile's **Rate lines** (category and amount, status and period, rule, then Edit / New version), the
  **Audit** log (event, then when and who; tap for the detail) and the report editor's **Cash advance received** (tap a
  row to edit; **Remove** is in the advance dialog on phones, as for expense lines). **Budgets** shows one block per
  cost center on phones (usage bar, used of budget, remaining; tap to list who spent it); its table no longer prints
  "Not set" beside a budget that is set. The Dashboard greets by the whole first name ("Ma. Agnes", not "Ma.";
  `greetingName` in `shared/format.ts`). **Tablets** (600-959px) use the phone layout: bottom bar, phone header with
  Back, row lists instead of tables, full-screen dialogs, no side rail. It is the tablet's own setting
  (`shared/composables/useLayoutMode.ts`, switch `TABLET_PHONE_LAYOUT`; `compact` = phone or tablet, `tablet` for
  tablet-only tweaks): a centred 760px column with 24px padding, and flat lists (My reports, Approvals, Users, Scope,
  coverage, rate assignments, role grants, Rates) in two columns (`rows--tablet` in `main.css`). Phones and desktop
  (960px and up) are unchanged. In the phone and tablet report editor the ⋮ menu is gone: a printer icon in the
  header opens the R47, **Reopen to edit** sits in the read-only banner that explains it, and only a draft keeps a ⋮
  (Delete report). The
  **R47 PDF** page draws its pages as images with pdf.js on phones and tablets (they cannot frame a PDF) and
  has a **Rotate** button that turns the pages a quarter turn and fits each page whole, so the landscape form fills the screen when the
  phone is held sideways (even with rotation lock on). Phone expense line rows show what tapping does: a chevron when the
  line can be edited, and on the review screen the lower-amount arrow, with the hint "Tap a line marked … to lower its
  amount". Tablet and
  desktop keep the rail and avatar menu; both read the same entries from `layouts/useAppNavigation.ts`. Frontend
  only, SPA 0.7.2 (patch); no database script.
- **Maintenance script `reset_user_first_sign_in.sql`** (PR #56). Puts every account except
  `admin` back to its first sign-in (`must_change_password` true, lockout cleared); roles and all other data stay.
  Documented under "Putting every account back to its first sign-in". Maintenance script only; no numbered database script, no
  version change.
- **Phone and tablet layout fixes** (PR #54). **Expense summary** and **Meal claims** no longer
  overflow: on tablets the table scrolls sideways with the Employee column held in place, and on phones each employee
  is a row (categories or meals claimed listed under the name, then a Total row). The **Rules** page's Save bar sits
  above the phone bottom navigation and wraps, and its tabs show scroll arrows below 960 px. The expense line dialog
  and the other large form dialogs (report details, cash advance, CRM activities, delegation, scope and rate dialogs)
  open full screen on phones; the expense line footer puts the total on its own line, and travel legs stack below
  700 px. Phone design pass: the bottom bar uses one-word labels (Home, Reports, New, Summary, More) with **New**
  as a filled button, and no longer clips its end items; the Dashboard shows its three counts in one row and each
  recent report on two lines (title and amount, then reference, period and status). In the report editor the expense
  lines come straight after the total, then Receipts, with **Report details** folded to one line below them (tap to
  open; labels sit above values). Phone line rows show the meals or location instead of repeating the category, the
  date header drops the "—" when there is no location, and the ✕ beside each amount is gone on phones: **Remove** is in the
  line dialog there (still confirmed first). On phones **Expense summary**, **Meal claims** and **Budgets** keep the bottom
  navigation: Export is a download icon in the header instead of a bottom bar that hid the nav and left no way back
  (`AppExportButton compact`). Detail screens (report editor, review, R47 PDF) keep their action bar and back arrow.
  Frontend only, SPA 0.7.1 (patch); no database script.
- **Sponsorship, Demo and Representation documents, Finance rules phase 4** (PR #53). Two new expense categories, both printed under
  OTHERS on the R47. A Sponsorship line can be added only once an approved **Activity Request Form** is attached to
  the report, and a Demo line only once an **ISO attendance sheet** is (the line dialog says so and can upload it on
  the spot); a Representation line likewise needs the **food or meal receipt** (Finance confirmed the three documents
  on 2026-11-11); filing checks again in case one was deleted. The Receipts panel asks what each upload is (`receipt_attachments.document_type`, script `026`, `SchemaVersion.Required` 26; older files count as
  receipts). **Rules → Filing and Finance → Finance rules → Sponsorship and Demo** switches each category and each
  document rule; a category switched off is hidden from employees and blocks filing a report that still has one
  (Domain `CategoryDocumentRules`). Apply `026`, then deploy the backend, then the frontend. API `0.4.0` → `0.5.0`,
  SPA `0.6.0` → `0.7.0` (minor).
- **Rules page in tabs** (PR #53). The Rules page (`/admin/settings`) shows one tab at a time instead of
  one long page: **Approvals** (routing, service levels, SLA reminders), **Filing and Finance** (filing rules and
  Finance rules), **R47** and **Notifications and sign-in** (notifications, sign-in security, email domains). The tab
  is in the URL (`?tab=filing`). It is still one form: edits on several tabs are saved together, the **Save rules**
  bar stays at the bottom of the screen with an "Unsaved changes" note, and a refused field opens its tab. Frontend
  only, in SPA `0.7.0`.
- **Take photo on phones and tablets** (PR #53). On a touch device the Receipts panel shows **Take photo**
  and **Choose file**, and the line dialog's document note **Photo** and **File**. **Take photo** opens a full-screen
  in-app camera (`src/shared/ui/AppCameraCapture.vue`, `getUserMedia`, back camera first): a frame guide, shutter,
  switch camera, then a review with **Rotate** (quarter turns) and **Scan look** (grey, paper whitened and ink
  darkened by a contrast stretch, done in the browser, no library), and **Retake** or **Use photo**; the photo uploads through the usual path (shrunk first, same type
  picker). If the browser refuses the camera it offers the phone's camera app instead. Needs HTTPS (Render is).
  Mouse-only PCs keep the drop box (`hasCamera` in `src/shared/images.ts`). Frontend only, in SPA `0.7.0`.

### 2026-11-11

- **Work With picks several people** (PR #52). The expense line dialog's **Work with** is a multi-select
  with chips: pick or type one or more people. Saved as one comma-separated text, as before, so the R47 prints all
  their initials and existing lines open with one chip per name. Frontend only, in SPA `0.6.0`.
- **Daily meal claims report, Finance rules phase 2** (PR #52). Finance's new **Meal claims** page
  (`/summaries/meals`, Finance nav) lists, for each day, the employees who claimed meals and which ones (Breakfast,
  Lunch, Dinner, OT meal, Other), with per-day counts, filtered by date range and department, approved only or filed
  and approved; **Export** gives a CSV with one row per employee per day. `GET /api/summaries/meals` and
  `/meals/export` (Finance policy), Domain `DailyMealClaimsBuilder`, audited `ExportGenerated`. No database script.
  API `0.3.0` → `0.4.0`, SPA `0.5.0` → `0.6.0` (minor).
- **Weekly processing cutoff, Finance rules phase 1** (PR #51). New **Rules → Finance rules** card
  (one JSON row `Business.FinanceRules` in `app_settings`, Domain `FinanceRuleSet`) for the Finance requirements of
  2026-11-11; phase 1 is the weekly processing cutoff (default Wednesday 12:00, business local time). The filing
  checklist says which Friday the report is processed in, and the File report dialog shows it in a coloured box (amber
  **Not processed this Friday** when filed after the cutoff, which sends it into the next Friday). Never blocks filing. With **Flag for Finance**, a late report shows **Late** in the Finance
  queue and its CSV (`expense_reports.filed_late`, script `025`, `SchemaVersion.Required` 25). Apply `025`, then
  deploy the backend, then the frontend. API `0.2.0` → `0.3.0`, SPA `0.4.1` → `0.5.0` (minor).

### 2026-11-10

- **Service details always shown in the expense line dialog** (PR #49). Instrument, serial no., service
  no. and remarks are no longer behind a **More details** toggle; they sit open under **Service details**. Frontend
  only; SPA `0.4.0` → `0.4.1` (patch).
- **Versions bumped, minor** (PR #48). API `0.1.1` → `0.2.0`, SPA `0.3.1` → `0.4.0`, for the sign-in
  lockout settings below. From now on every PR to `master` bumps the app(s) it changes, as major, minor or patch;
  see **Versions** under Frontend.
- **Sign-in lockout on the Rules page** (PR #47). **Rules → Sign-in security** sets how many failed
  sign-ins in a row lock a username (3 to 20, default 5) and for how many minutes (1 to 1440, default 15); failures
  older than the lock time no longer count. Stored as `Security.LoginMaxFailedAttempts` and
  `Security.LoginLockoutMinutes` in `app_settings` (`GET/PUT /api/admin/settings`), audited `SettingsChanged`, read
  by `UserAuthenticator` on each failed sign-in through Domain `LoginLockoutPolicy`; a lock already set keeps its end
  time. No database script; deploy backend before frontend.
- **Feature overview deck** (PR #49). `Document/ERFWeb Feature Overview.html` is a 21-slide overview of
  every ERFWeb feature (filing, approval, Finance, administration and controls), made with the
  [frontend-slides](https://github.com/zarazhangrui/frontend-slides) approach: one self-contained HTML file, no build
  step. Open it in a browser and use the arrow keys; press E to edit text in place. `Document/ERFWeb Feature
  Overview.pdf` is the same deck as a PDF (one image per slide). No code or database change.

### 2026-11-05

- **Documents refreshed** (PR #45). `Document/` now holds the Implementation Plan (updated to what is
  built), the CRM API spec, and Word/PDF copies of the five role guides (Employee Filing, Signatory, Finance, Expense
  Verifier, Administrator), exported from their Claude Docs after updating them to the current screens. The finished
  fare-modes revision note was removed; its two open items (fare legs on the R47, a line-level fare-mode export) moved
  to the plan's open items. No code or database change.
- **R47 designer** (PR #44). **Rules → Expense report (R47) → Open the R47 designer** (`/admin/r47-designer`,
  System Administrator): a drawing of the page whose band edges and column dividers are dragged (or moved with the
  arrow keys), plus exact values for margins, band heights, the 13 grid column widths, header boxes, cash advance
  and footer widths, type sizes, two colours and the fixed texts (promise, with Left or Center alignment; revolving fund line; BAL DUE note); Undo,
  Discard, Reset to standard; **Preview PDF** with either engine on a built-in sample report (made-up data, two
  pages) or on a report picked by employee name, purpose or ER reference, drafts included (only a report the
  administrator may view; saves nothing). Saved as one `app_settings` row `Reports.R47Design` (JSON), audited
  `SettingsChanged` with only the changed values; `GET`/`PUT /api/admin/r47-design`, `GET /api/admin/r47-design/reports`,
  `POST /api/admin/r47-design/preview`.
  Both engines now draw one layout: the new `R47Composer` places every shape from Domain `R47Design`, and
  `R47Document` (QuestPDF) and `R47PdfSharpDocument` (PDFsharp) only draw those shapes. Page breaks follow the design
  (Domain `R47GridMetrics`: wrap capacities from the PARTICULARS and Invoice/OR widths and the grid type size; the
  detail area height). Rules in Domain `R47DesignRules`. The standard layout prints exactly as before;
  `R47Report:DetailHeight` now only applies until a layout is saved. No database script. Deploy the backend before
  the frontend. See [R47 designer](#r47-designer-rules-page).
- **R47 can be drawn with PDFsharp; QuestPDF stays** (PR #44). New `R47PdfSharpDocument` draws the same
  form with PDFsharp; `QuestPdf` stays the default and draws the exports. `PDFsharp` is pinned to 6.2.4, the last MIT
  release (6.5.0+ is AGPL or paid). Domain `R47TextMetrics.Wrap` added for the PDFsharp grid text.
- **R47 format on the Rules page** (PR #44). **Rules → Expense report (R47) → Format of the R47**: the
  System Administrator chooses the PDF engine (QuestPDF or PDFsharp) and edits the header details (company name and
  short name, form title, document code, effectivity date, revision no.). Saved in `app_settings`
  (`Reports.R47Engine`, `Reports.R47CompanyName`, `Reports.R47CompanyShortName`, `Reports.R47Title`,
  `Reports.R47DocumentCode`, `Reports.R47EffectivityDate`, `Reports.R47RevisionNo`), audited as `SettingsChanged`, and
  applied to the next R47 printed or emailed with no restart. Until first saved, each value is the server's
  `R47Report` setting in `appsettings.json` (which also gained `Engine`). Domain `R47Format` / `R47FormatRules`. No
  database script (the rows go in the existing `app_settings` table). Deploy the backend before the frontend.
  See [Format of the R47](#format-of-the-r47-rules-page) and [PDF libraries](#pdf-libraries--which-one-to-use).

### 2026-11-03

- **R47 electronic signature rule and Finance signature approval** (PR #43). Script `024`, `SchemaVersion.Required` 24.
  - **Rules → Expense report (R47) → Signatures on the R47** (`Reports.R47SignatureMode`):
    - **E-signature** (default) prints approved signature images with an **ELECTRONIC SIGNATURE** watermark and
      "Electronically signed in ERFWeb <date time> · <ERF ref>".
    - **Status only** prints no images; each approved place reads "Electronically approved <date time>", and the
      employee line reads "Electronically filed <date time>".
  - **Finance approves each signature image** before the R47 prints it. A new upload starts as *Waiting for
    Finance*; Finance approves or rejects it on the new **Signatures** page (`/signatures`). A rejection removes
    the image. Nobody reviews their own signature. The decisions are audited as `Admin.SignatureApproved` /
    `Admin.SignatureRejected`.
  - Signatures already on file are marked approved by script `024`, so current R47s keep printing them.
- **`reset_reports.sql` also clears report audit rows without a `report_id`** (PR #42). The test-mode
  `TestData.Deleted` rows for a report, line, cash advance, receipt or verification and earlier
  `Reports.ResetByScript` rows are deleted with the reports; documented under "Clearing only the expense reports".
  Maintenance script only; no numbered database script.
- **Test mode and test-only deletes** (PR #42). A new optional appsettings `App:Mode` (`Test` or
  `Production`, default `Production`) and a SPA build variable `VITE_APP_MODE` (`test` or `prod`, `.env` keeps
  `prod`). With both set to test, the System Administrator gets a red **Delete** (trash) button on every record a
  create or update makes: master data rows, users, rate profiles, rate lines and assignments, scope assignments,
  delegations, cost center budgets, and whole reports (editor and review page headers). The app bar shows a red
  **TEST** chip. `DELETE /api/test-data/{kind}/{id}` (SystemAdministrator only, 403 unless `App:Mode` is `Test`)
  hard-deletes the record; a report goes with its lines, attachments, approvals, Finance tracking, verifications,
  SMS/email/reminder rows **and its `workflow_audit` rows** (the one place the API opts in to the script-021 purge).
  Other records go with what they own and answer 409 while something else still uses them. Each delete is audited
  as `TestData.Deleted`. No database script. The **Audit log** also gets a Delete on each entry
  (`audit-entries`), which removes that one `workflow_audit` row; the `TestData.Deleted` row it writes stays.
  The user page's Roles card gets a Delete on each grant (`role-grants`, id `{userId}-{role}`): deleting the audit
  entry of a revoke does not remove the Revoked row, which comes from `user_roles`. On one's own account only a
  revoked grant can be deleted.

### 2026-10-29

- **ERMS renamed to ERS, Expense Report System** (PR #41). The sign-in wordmark reads **ERS** /
  "Expense Report System", the public Healthy living page header reads "ERS · Healthy living", and the logo
  component is `AppErsMark`. Frontend only: the database name `erms_db` and the Lasius SMS `Application` value
  (`ERMS`, the name the SMS gateway knows this system by) are unchanged.
- **Bible verses in modern English** (PR #40). The 18 verses in the quote of the day now use the World
  English Bible, British Edition (modern English, public domain, keeps "the LORD") instead of the King James
  Version. Same verses and references; frontend only.
- **Administrator can remove a user's signature** (PR #39). **Users → (account) → Signature → Remove
  signature** deletes the signature on file after a confirmation (`DELETE /api/admin/users/{id}/signature`,
  SystemAdministrator only, never on the administrator's own account, audited as `Admin.SignatureDeleted`). The R47
  reads signatures when it prints, so that person's earlier reports and approvals print without it too.
- **Employee signature optional for filing** (PR #39). Filing no longer requires a signature on file:
  the claimant still sends the printed R47 to Finance and can sign it there. The **Before you file** checklist shows
  the signature as an optional grey item that does not disable **File report**, and the API no longer refuses
  filing without one. With no signature on file the R47 prints only the name above EMPLOYEE'S SIGNATURE.

### 2026-10-28

- **Bible verses in the daily quote** (PR #38). The quote of the day now alternates: a healthy-living
  saying one day, a Bible verse (King James Version, public domain) the next, shown with its reference on the page
  and in the dialog. The verses are `bibleVerses` in `src/features/wellness/quotes.ts`.
- **Healthy living page moved to `/random-quotes`** (PR #37). On Render:
  `https://ersystemthreepointzero.onrender.com/random-quotes`. The old `/healthy-living` address redirects there.
- **Daily quote dialog** (PR #37). The first page a user opens after signing in each day shows a
  **Quote of the day** dialog (the same quote as the Healthy living page) with **Healthy tips** and **Thanks**. It shows
  once a day per user in that browser (remembered in browser storage), not while a password change is forced and not
  on the Healthy living page itself. Frontend only.
- **Healthy living page** (PR #36). A public **Healthy living** page (`/healthy-living`, no sign-in
  needed; on Render `https://ersystemthreepointzero.onrender.com/healthy-living`) with a quote of the day and six
  everyday healthy habits. Signed-in users also reach it under **Wellness** in the navigation pane (in **More** on
  phones), and the sign-in page links to it. The quote changes at local midnight and is the same for everyone that
  day; the quotes live in `src/features/wellness/quotes.ts` (frontend only, no API or database change).

### 2026-10-27

- **SLA reminder status on the Rules page** (PR #35). Every daily reminder run is now recorded in
  `workflow_audit` (`ReminderRun` with its counts, or `ReminderRunFailed`), including a run with nothing to send.
  The System Administrator's **Rules** page has an **SLA reminders** card: on or off, run time, next run, whether
  email and SMS are set up, and the last run's time and result. `GET /api/admin/reminders/status`. See
  **SLA reminders**. No database script; deploy the backend before the SPA.
- **R47 signatory signatures above the names** (PR #34). ENDORSED BY and APPROVED BY signatures
  print in their own band above the printed name instead of over it, so the name stays readable.
- **Approve from the R47 PDF** (PR #33). A signatory who opens the R47 PDF from a review sees
  **Approve** beside Print, Email and Download (and in the mobile bottom bar) when they may approve. It uses the
  same confirmation and API as the review page; a final approval returns to the queue, an approval that moves
  to the next level reloads the PDF.
- **Several CRM activities on one expense line** (PR #32). A client visit that served several
  instruments is several CRM activities; the **From CRM** picker now has a checkbox on each activity and
  **Use N activities**, and the line takes the service no., instrument and serial of every ticked activity joined
  with " / " (e.g. `SR-FLD26286018 / SR-FLD26286048`). The line keeps every link in
  `expense_lines.crm_activity_ids`, and each one is still checked with the CRM and held to one report. Script
  `023` moves the existing links; `SchemaVersion.Required` is now 23. The API's line field is now
  `crmActivityIds` (a list): deploy the backend and the SPA together, since a line saved by the old SPA in
  between loses its links. See **CRM activities on expense lines**.
- **Edit scope assignments in full** (PR #32). The Scope edit dialog now changes the signatory, level,
  type, department and effective-from date as well as members, limit, end date and active, instead of requiring
  the assignment to be ended and created again. A new start date cannot be in the past; the holder and department
  are checked only when they change. Filed reports keep their routing. See **Scope & rate profiles**. No database
  script.

### 2026-10-26

- **Verification SMS and email** (PR #32). Verification steps now text and email the people they
  concern instead of only being logged: a new request reaches the claimant and the Expense Verifiers who may take
  it, a finding reaches Finance (and the claimant once closed), a query reaches the Level 2 Signatory, and Level
  2's decision reaches the claimant, Finance and the verifier. Each person is texted alone; one email with the R47
  goes to all of them. See **Verification & queries**. No database script.
- **Cost center budgets** (PR #31). A cost center is one department's spending code with one overall
  budget per calendar year, for monitoring only. The System Administrator sets the department (now required, one
  active cost center per department) and the current year's budget on **Master data → Cost centers**; each new year
  gets its own budget there, and earlier years stay saved (read-only in the cost center list, and on the Budgets page).
  The new **Budgets** page (`/summaries/budgets`) shows budget, used, remaining and % used per cost center, with the
  spending per employee and category; Finance sees every cost center, a signatory those of the departments their
  scope covers. Spending is counted by the department saved on the report when it is filed (script `022`, which also
  fills it in for reports already filed). The per-user Cost center field is no longer shown on the user form.
  `SchemaVersion.Required` is now 22. Sample data: `Database/maintenance/sample_cost_center_ims.sql`.
- **R47 Work With prints as initials** (PR #30). Each group header reads `<location> Work w/: <initials>`:
  every Work With name becomes the first letter of each word ("Jay C Abaoag" → `JCA`), several names are joined
  by `/`, and a one-word entry is kept as typed (`JSO`). Full names no longer print on the R47. Domain
  `R47Layout.WorkWithInitials`, tests in `R47LayoutTests`.
- **Sort expense lines into the R47 order** (PR #29). The editor's **Sort** menu (date or total) saves the order
  as `sort_order` through `PUT /api/reports/{id}/lines/order`; the lines table always shows the saved order,
  grouped like the R47. No database script.
- **CRM picker day arrows and File report from the R47 preview** (PR #28). **From CRM** steps a day at a time with
  previous/next arrows inside the report period; picking an activity sets the line's date. The claimant's R47
  preview shows **File report** / **Re-file report** when the report can be filed, opening the editor's filing
  checklist (`/reports/:id?file=1`).
- **Phase 8.4–8.6** (PR #27). Daily SLA approval reminders ([SLA reminders](#sla-reminders-plan-phase-84)),
  guardrail tests without a database and the append-only `workflow_audit` (script `021`,
  [Guardrail tests](#guardrail-tests-plan-phase-85)), and the nightly backup and health monitor
  ([Backups and monitoring](#backups-and-monitoring-plan-phase-86)).

## Layout

```
ERFWeb/
  Backend/   ERFWeb.sln  ->  src/{Api,Application,Domain,Infrastructure}  +  tests/ERFWeb.Tests
             tools/  publish, deploy and service scripts, plus the nightly backup and health monitor (README.txt)
  Database/  numbered SQL scripts (NNN_*.sql) and maintenance/ reset scripts
  Document/  plan, CRM spec, role guides (Word/PDF), feature overview deck (HTML/PDF)
  Frontend/  erfweb-client (Vue 3 + Vuetify SPA)
```

Clean Architecture dependency direction: `Api -> Application -> Domain`,
`Infrastructure -> Application -> Domain` (enforced by `tests/.../Architecture/DependencyTests.cs`).

## Prerequisites

- .NET SDK 10
- Node.js 20.19+ (built with 24.x)
- PostgreSQL 13+ (for `gen_random_uuid()` and `jsonb`)

## Backend

From `ERFWeb/Backend`:

```bash
dotnet restore ERFWeb.sln
dotnet build ERFWeb.sln -c Debug
dotnet test ERFWeb.sln
dotnet run --project src/ERFWeb.Api      # http://localhost:5080, Swagger at /swagger
```

### Configuration — `appsettings.json` is the single source of truth

**`appsettings.json` is gitignored and never committed** (it holds the database password). On a fresh
clone, create it from the committed template, then fill in the real values:

```bash
copy src\ERFWeb.Api\appsettings.Example.json src\ERFWeb.Api\appsettings.json
```

Because it is untracked, switching branches (`git switch` / `git checkout`) leaves it untouched.
Never run `git clean -x` (the `-x` flag deletes ignored files) and never `git add -f` it.

The API reads **only** `src/ERFWeb.Api/appsettings.json` plus the environment overlay
`appsettings.{Environment}.json` (e.g. `appsettings.Development.json`). Environment variables,
user secrets, and hard-coded fallbacks are **not** used — there is nothing configured anywhere
else. A missing required key stops startup with a clear error naming the key.

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:Postgres` | PostgreSQL connection string (**the one place it lives**) |
| `MdmpiAppFirebase:ProjectId` / `CredentialFile` / `TimeoutSeconds` (optional) | MDMPI.App's Firebase project (`mdmpi-app`) and the path of a read-only service-account JSON key (Cloud Datastore Viewer), to prefill a picked collector's name, mobile and email on the user form. Without `CredentialFile` the form skips that prefill |
| `ConnectionStrings:MdmpiApp` (optional) | MDMPI.App's database `mdmpi_app_db` with the read-only login `erfweb_reader`, for Collection activity on the Field calendar and the user form's collector picker. Without it the calendar says Collection is not configured |
| `Authentication:SessionCookieName` | Session cookie name (`ERFWeb.Session`) |
| `Authentication:SessionHours` / `SlidingExpiration` | Session lifetime and sliding renewal |
| `Authentication:AntiforgeryCookieName` / `AntiforgeryHeaderName` | Antiforgery cookie + header (`X-CSRF-TOKEN`; the SPA client sends this same header) |
| `Authentication:CrossSiteCookies` (optional, default `false`) | `true` when the SPA is on another site than the API (Render): session and antiforgery cookies become `SameSite=None; Secure`. Safari blocks such cookies |
| `Cors:AllowedOrigins` | SPA origins allowed to call the API with cookies |
| `Swagger:Enabled` | Swagger UI on/off (`false` in base, `true` in `appsettings.Development.json`) |
| `R47Report:*` | R47 form constants: company, document code, effectivity date, revision, rows per page, UTC offset, fonts, QuestPDF license tier, `Engine` (`QuestPdf` default or `PdfSharp`). Engine, company, title, document code, effectivity date and revision are only the starting values: once saved on the Rules page (**Format of the R47**), the saved values win. `DetailHeight` (rows per page) applies only until a layout is saved in the R47 designer |
| `Attachments:MaxFileSizeMb` / `MaxFilesPerReport` / `AllowedContentTypes` | Receipt upload limits (also sets the Kestrel/multipart body limit) |
| `ReferenceNumber:Prefix` / `Digits` / `UtcOffsetHours` | ERF reference number series, e.g. `ERF-2026-000142` (prefix, zero-padding, which local year a filing belongs to) |
| `Lasius:*` (optional) | Notification SMS gateway URL, API key and header (see Notification SMS) |
| `Crm:*` (optional) | CRM employee and activity lookups: `BaseUrl` (e.g. `https://<crm-host>/api2/erf/v1`), `ApiKey`, `ApiKeyHeaderName` (`X-Api-Key`), `TimeoutSeconds`. Without it the Add User CRM search answers 503, accounts save unlinked, and the line editor hides **From CRM** |
| `FwmsTtp:*` (optional) | FWMS TTP for closed Contact IMS concerns: `Url` (full endpoint, `https://<public-host>/sr/servicettp/internal`), `ApiKey` (from the FWMS team, never in git), `ApiKeyHeaderName` (`X-Api-Key`), `TimeoutSeconds` (default 10). Without it nothing is sent to FWMS and the hourly retry job is off (see Contact IMS) |
| `Smtp:*` (optional) | Mail server, sender mailbox and login for report email, and `AppUrl`, the SPA address the emails link to (see Report email) |
| `Reminders:Enabled` / `RunAt` (optional) | Daily SLA approval reminders; off unless `Enabled` is `true`, run at `RunAt` (`HH:mm`, business time, default `08:00`) on working days (see SLA reminders) |
| `App:Mode` (optional, default `Production`) | `Test` lets the System Administrator hard-delete test data and sends every SMS and email to `App:TestRecipient` (see Test mode); anything else is production |
| `App:TestRecipient` (optional) | Username of the account that receives every SMS and email when `App:Mode` is `Test`; empty means nothing is sent |
| `Kestrel:*` (server) | Endpoint the API listens on behind nginx |
| `RateLimiting:SignInPerMinute` (optional, default 30) | Sign-in and password-change attempts allowed per client address per minute (429 `rate_limited` beyond) |
| `RateLimiting:ApiPerMinute` (optional, default 1200) | All other API requests per client address per minute; only stops runaway clients |
| `ReverseProxy:KnownProxies` (optional) | nginx's IP address(es) as Kestrel sees them. Only these may set the client address and scheme through `X-Forwarded-For` / `X-Forwarded-Proto`; with none listed, every request appears to come from nginx and the per-address limits apply to all users together |
| `Logging:File:Directory` (optional, default `logs`) | Folder for the daily log files `erfweb-yyyyMMdd.log` (30 kept, 50 MB each at most); relative to the install folder |
| `Logging:*`, `AllowedHosts` | Standard ASP.NET Core; `Logging:LogLevel` filters the console and the log files alike |

Which environment overlay applies is chosen by `ASPNETCORE_ENVIRONMENT` (set in
`Properties/launchSettings.json` for local runs) — that selects the file; it never supplies values itself.

### Database setup — Option A: run the SQL scripts (current approach)

The canonical schema lives in `Database/` and matches the EF Core model exactly. Run in order
against an empty database (PostgreSQL 13+):

```bash
createdb erfweb
psql -d erfweb -f Database/001_initial_schema.sql    # tables, indexes, history trigger
psql -d erfweb -f Database/002_seed_admin.sql        # dept + admin login (admin / ChangeMe!123 — change it)
psql -d erfweb -f Database/003_reference_series.sql  # yearly ERF reference number counters
psql -d erfweb -f Database/004_seed_test_users.sql  # optional: employee1 / manager1 / manager2 / finance1 (password Test!1234) for a filing walkthrough
psql -d erfweb -f Database/005_cash_advance_lines.sql # cash advances become rows (replaces the one-row cash_advances table)
psql -d erfweb -f Database/006_user_roles_and_administration.sql # Phase 1: additive roles (user_roles), master data, rules, second admin
psql -d erfweb -f Database/007_scope_and_rate_profiles.sql # Phase 2: scope assignments and rate profiles (migrates routes and rates)
psql -d erfweb -f Database/008_approvals_and_finance.sql # Phase 5: line adjustments and Finance receipt tracking columns
psql -d erfweb -f Database/009_verification_requests.sql # Phase 6: verification requests and queries
psql -d erfweb -f Database/010_seed_test_verifier.sql   # optional, dev/UAT only: verifier1 / Test!1234 (needs 004)
psql -d erfweb -f Database/011_sms_deliveries.sql        # Lasius SMS delivery log
psql -d erfweb -f Database/012_sms_deliveries_report.sql # SMS deliveries linked to a report
psql -d erfweb -f Database/013_approval_delegations.sql  # Phase 7: approval delegation and "on behalf of" steps
psql -d erfweb -f Database/014_email_deliveries.sql      # Phase 7: R47 email delivery log (sent status)
psql -d erfweb -f Database/015_security_and_schema_versions.sql # Phase 8.3: forced password change, schema_versions
psql -d erfweb -f Database/016_fare_modes.sql             # fare modes (Taxi, Grab, Jeepney, ...) on fare legs
psql -d erfweb -f Database/017_admin_only_authority.sql  # no countersign, no Business Owner: activates pending grants
psql -d erfweb -f Database/018_crm_employee_link.sql     # users.crm_employee_id: an account's link to its CRM employee
psql -d erfweb -f Database/019_user_r47_reviewed_by.sql  # users.r47_reviewed_by: an employee's own R47 REVIEWED BY
psql -d erfweb -f Database/020_expense_line_crm_activity.sql  # expense_lines.crm_activity_id: the CRM activity a line came from
psql -d erfweb -f Database/021_workflow_audit_append_only.sql # Phase 8.5: the database refuses UPDATE/DELETE/TRUNCATE of workflow_audit (9.9)
psql -d erfweb -f Database/022_cost_center_budgets.sql   # cost_center_budgets + expense_reports.department_id (filing department)
psql -d erfweb -f Database/023_expense_line_crm_activities.sql # expense_lines.crm_activity_ids: several CRM activities per line (re-run after the deploy)
psql -d erfweb -f Database/024_signature_approval.sql          # Finance approval of signature images (existing ones marked approved)
psql -d erfweb -f Database/025_filing_cutoff.sql               # expense_reports.filed_late: filed after the weekly processing cutoff
psql -d erfweb -f Database/026_attachment_document_type.sql    # receipt_attachments.document_type: Activity Request Form, ISO attendance sheet
psql -d erfweb -f Database/027_attachment_form_code_check.sql  # receipt_attachments.form_code_check: attendance sheet form code (R94) found or confirmed
psql -d erfweb -f Database/028_job_grades.sql                  # job_grades master data (Staff, Specialist, Supervisor)
psql -d erfweb -f Database/029_user_vehicle.sql                # users.vehicle_model / vehicle_plate_no: the employee's saved vehicle
psql -d erfweb -f Database/030_expense_line_work_with_user_ids.sql # expense_lines.work_with_user_ids: accounts a line tags as Work With
psql -d erfweb -f Database/031_user_fleet_card.sql             # users.has_fleet_card: Gas only for the fleet card reasons
psql -d erfweb -f Database/032_multi_department_reports.sql     # reports charged to another department (user switch + report choice)
psql -d erfweb -f Database/033_support_concerns.sql            # Contact IMS concerns, their replies and the SMS/email sent
psql -d erfweb -f Database/034_user_mdmpi_app_username.sql     # users.mdmpi_app_username: the collector's MDMPI.App username
psql -d erfweb -f Database/035_attachment_document_types.sql   # "This file is a" upload types as master data (nine seeded)
psql -d erfweb -f Database/036_scope_named_department.sql      # a Named people scope assignment may name a department
psql -d erfweb -f Database/037_support_concern_fwms_ttp.sql     # the FWMS TTP no. of a closed concern
psql -d erfweb -f Database/038_expense_report_vismin.sql         # expense_reports.is_vismin: copy of a VISMIN report's full approval
psql -d erfweb -f Database/039_toll_gates.sql                     # toll gates for Toll legs (106 seeded), Invoice/OR no. per toll leg
psql -d erfweb -f Database/040_toll_rates.sql                     # Class 1 toll matrix filled in on Toll legs (27 seeded, [VERIFY])
psql -d erfweb -f Database/041_expense_report_credit_date.sql     # expense_reports.credit_date: Finance credit day set at full approval
psql -d erfweb -f Database/042_expense_report_vismin_recipients.sql # expense_reports.vismin_recipient_user_ids: who the employee picked for the VISMIN copy
```

`Database/mdmpi_app/` holds scripts for **MDMPI.App's database** (`mdmpi_app_db`), not for `erms_db`, and they are
not recorded in `schema_versions`. `001_erfweb_reader.sql` (run as `postgres`) creates the read-only login
`erfweb_reader` without a password (set one with `ALTER ROLE erfweb_reader PASSWORD '...'` and put it only in the
server's `appsettings.json`), lets it read only the Collection columns the Field calendar shows (no GPS, no remarks,
no client contacts) and adds (collector, date) indexes. Only needed where `ConnectionStrings:MdmpiApp` is set.

Run the scripts in order on a new database. `004` inserts into the `users.role` column that `006` drops, so it
cannot be run on its own after `006`; on an existing database, add test users through the administration console.

Every script is idempotent (safe to re-run) and ends with a commented rollback. Do **not** also run `dotnet ef database update`
against the same database unless you first baseline the migration history.

**Starting over with the data (keeps the administrators).** `Database/maintenance/reset_data_keep_admins.sql` runs a
`DELETE FROM` on every table and deletes every user except `admin` (`admin2` is deleted too). Only `admin` (with its System Administrator role),
its department, the PHP currency, the fare modes, the job grades and `schema_versions` stay (cost centers go with their yearly budgets). It runs as one transaction and stops without deleting anything if `admin` is missing. Create a second administrator again from the
administration console afterwards, since an administrator cannot change their own account. It is destructive and has no rollback, so
take a `pg_dump` first:

```bash
psql -d erms_db -f Database/maintenance/reset_data_keep_admins.sql
```

**Clearing only the expense reports.** `Database/maintenance/reset_reports.sql` deletes every report (draft to paid)
with its lines, meal and fare items, receipts, cash advances, approval steps, finance tracking, verifications and
SMS/email/reminder deliveries, plus the `workflow_audit` rows about them: those with a `report_id`, the test-mode
`TestData.Deleted` rows for a report, line, cash advance, receipt or verification, and earlier
`Reports.ResetByScript` rows. It also clears their `record_history` and the `reference_series` counters, then writes
one `Reports.ResetByScript` event with the counts. Users, roles, scope, rates, delegations, master data, settings
and all other audit rows stay. One transaction, safe to re-run, no rollback, so take a `pg_dump` first:

```bash
psql -d erms_db -f Database/maintenance/reset_reports.sql
```

**Putting every account back to its first sign-in.** `Database/maintenance/reset_user_first_sign_in.sql` sets
`must_change_password` to true for every user except `admin` and clears their `login_security` lockout rows, so
each user signs in with their current password and must choose a new one, as a new account does. Roles, scope,
rates, routes, delegations, reports and audit are not touched; one `Users.FirstSignInResetByScript` event with the
count is written. Run the whole script in pgAdmin's Query Tool or with `psql -d erms_db -f`; safe to re-run. To
give one user a new password, use **Reset password** on the Users page instead.

**Letting one account sign in again.** `Database/maintenance/unlock_user.sql` takes one username (set
`target_username` in its `DECLARE` block) and deletes its `login_security` row, so failed attempts and any lockout are
cleared. The password stays unless `new_password_hash` is filled in with a PBKDF2 hash of a password you know (copy
`password_hash` from an account that already uses it); then it is set with `must_change_password` true, so the user
signs in with that password and must choose a new one first. Never commit a password or hash in the script: the
repository is public. `reactivate` (default true) also sets `is_active` to true.
`delete_reports` (default false; set true to delete) also deletes every expense report of that user
(`employee_user_id`), any status, with the same tied rows as `reset_reports.sql` (lines, meal and fare items,
verification requests, receipts and documents, approval steps, finance tracking, cash advance lines, reminder, email
and SMS delivery rows, the reports' audit rows); other people's reports, `record_history` and used ERF numbers stay.
There is no rollback for that part or for a replaced password, so take a `pg_dump` first. It works for `admin` too, for when no administrator can open the Users page. An unknown username stops
the script with nothing changed; one `Users.UnlockedByScript` event is written and the result shows as a NOTICE.
Safe to re-run. `all_except_sysadmin` (default false) applies the lockout clear and `new_password_hash` to every
account without an active `SystemAdministrator` role instead of one username (e.g. a common starting password for
everyone); inactive accounts stay inactive and `delete_reports` is refused in that mode. The script header has a
query that lists who it changes.

**Deleting one department's expense reports.** `Database/maintenance/delete_department_reports.sql` takes a
department code (`department_code` in its `DECLARE` block, as on Master data) and deletes that department's reports
with the same tied rows as `reset_reports.sql` (lines, meal and fare items, verification requests, receipts and
documents, approval steps, finance tracking, cash advance lines, reminder, email and SMS delivery rows, the reports'
audit rows). A report belongs to the department it was filed under (`department_id`, as Budgets counts it); a draft
to the department picked on it, else the employee's main department. Optional filters: `statuses` (empty = any) and
`period_from` / `period_to` (report period overlaps them). `dry_run` (default true) only shows the counts as a
NOTICE; set it to false to delete. Other departments' reports, `record_history` and used ERF numbers stay. One
`Reports.DeletedByDepartmentScript` event is written; an unknown code or status stops it with nothing changed. Safe
to re-run, no rollback, so take a `pg_dump` first. The header has a query that lists the department's reports.

**Deleting one employee's expense reports.** `Database/maintenance/delete_user_reports.sql` takes a username
(`target_username` in its `DECLARE` block; matched exactly first, else ignoring case, and stops if that matches more
than one account) and deletes that employee's reports (`employee_user_id`) with the same tied rows as
`delete_department_reports.sql`. Same optional filters (`statuses`, `period_from` / `period_to`) and the same
`dry_run` (default true: counts only as a NOTICE; set it to false to delete). The account, its roles, scope, rates,
password and lockout stay (use `unlock_user.sql` for those); other people's reports, Work With tags naming this
user, `record_history` and used ERF numbers stay. One `Reports.DeletedByUserScript` event is written; an unknown
username or status stops it with nothing changed. Safe to re-run, no rollback, so take a `pg_dump` first. The header
has a query that lists the employee's reports.

**Deleting Contact IMS test concerns.** `Database/maintenance/delete_support_concerns.sql` (needs script `033`)
deletes concerns with their replies and sent-message rows: set `target` in its `DECLARE` block to `reference` (one
concern, `reference_no` such as `SUP-2026-000012`), `username` (every concern that account sent) or `all`.
`delete_audit` (default true) also deletes the `Support.*` audit rows of those concerns; `turn_off` (default false)
also deletes the `Support.ConcernRouting` setting, so Contact IMS is off with no recipients again. SMS and emails
already sent cannot be called back. One `Support.ConcernsDeletedByScript` event is written and the result shows as a
NOTICE; the header has a query that lists the concerns with their references. Safe to re-run, no rollback.

**Test accounts.** `Database/maintenance/create_test_users.sql` creates `test.employee` (Employee), `test.l1`
(Signatory Level 1) and `test.l2` (Signatory Level 2), all active in the department set by `department_code`
(default `IMS`), job grade Staff, with `must_change_password` true, plus two by-name (Individual) scope assignments
making `test.l1` Level 1 and `test.l2` Level 2 for `test.employee` only (by-name beats by-department, so no one
else's routing changes). Roles and scope are recorded as granted by `admin_username` (default `admin`).
`skip_cooling_period` (default true) dates the accounts 30 days back so `test.employee` can file at once. Fill
`new_password_hash` with a PBKDF2 hash as for `unlock_user.sql`; never commit it. Safe to re-run (existing accounts,
roles and scope stay); one `Users.TestUsersCreatedByScript` event is written. The header has the rollback.

**Test approved report.** `Database/maintenance/create_approved_test_report.sql` adds one report filed by
`employee_username` and approved by `level1_username` then `level2_username` (defaults: the three test accounts),
status Approved with Finance tracking Pending, so it waits in the Finance queue. It writes the rows filing and
approval write: the next ERF reference no. from `reference_series`, two lines (Parking, Toll) in the report period,
two Approved `approval_steps`, `finance_tracking`, and the `ReportFiled`, `ReportStepApproved`, `ReportApproved`
audit rows plus `Reports.TestReportCreatedByScript`. It skips routing and the filing checks and sends no SMS or
email; the approvers only need an active Signatory Level 1 / Level 2 role. Each run adds one report; remove them
with `delete_user_reports.sql` (the reference numbers stay used).

### Database setup — Option B: EF Core migrations (when EF tooling is available)

The DbContext and entities are migration-ready. Generate and apply the initial schema:

```bash
dotnet tool install --global dotnet-ef        # if not already installed
dotnet ef migrations add InitialCreate \
  --project src/ERFWeb.Infrastructure --startup-project src/ERFWeb.Api \
  --output-dir Persistence/Migrations
dotnet ef database update \
  --project src/ERFWeb.Infrastructure --startup-project src/ERFWeb.Api
```

After generating `InitialCreate`, append the row-history trigger objects to its `Up()` (and the
drops to `Down()`) using the SQL in `src/ERFWeb.Infrastructure/Persistence/HistorySql.cs`:

```csharp
migrationBuilder.Sql(ERFWeb.Infrastructure.Persistence.HistorySql.CreateFunction);
migrationBuilder.Sql(ERFWeb.Infrastructure.Persistence.HistorySql.CreateTriggers);
// Down():
migrationBuilder.Sql(ERFWeb.Infrastructure.Persistence.HistorySql.DropAll);
```

**Audit trail is append-only (script 021).** A trigger refuses any change to or deletion of `workflow_audit` rows,
and `TRUNCATE`. The maintenance scripts that clear audit rows (`reset_data_keep_admins`, `reset_reports`,
`delete_users_keep_admin`) opt in for their own transaction with `SET LOCAL erfweb.allow_audit_purge = 'on'`. The
API does so only in the test-only report and audit-entry deletes (`TestDataService`, `App:Mode` `Test`; see Test mode). Any other
script that must delete audit rows needs the same line.

### Guardrail tests (plan Phase 8.5)

The RBAC v0.6 guardrails 9.1–9.18 are tested without a database: the Domain rules (`tests/ERFWeb.Tests/Domain`)
and the code itself (`Architecture/GuardrailCodeTests`, named `G9_NN_…`): only the System Administrator policy may
change roles, scope and rates; Finance and the administrator read the audit trail; the audit endpoint only reads;
the Finance service has no reject; and no server code updates or deletes audit rows except the test-only report
delete, which needs the administrator policy and `App:Mode` `Test`.

### Schema notes

- **Enums** are stored as readable text (e.g. `'ForApproval'`) via EF string conversions.
- **Concurrency** uses the PostgreSQL system column `xmin` as the token.
- **Row history** on the high-churn tables (`expense_reports`, `expense_lines`, `approval_steps`,
  `finance_tracking`, `cash_advance_lines`) is captured by the `fn_record_history` trigger into
  `record_history`; the app sets `SET LOCAL app.current_user_id` per transaction to record the actor.
- snake_case table/column naming via `EFCore.NamingConventions`.

## Frontend

From `ERFWeb/Frontend/erfweb-client`:

```bash
npm ci
npm run dev          # http://localhost:5173, proxies /api (including /api/health) to VITE_API_TARGET (see below)
npm run build        # type-check (vue-tsc) + production build
npm run lint
npm run type-check
```

The dev proxy target is `VITE_API_TARGET` in `.env` (default `http://localhost:5080`, the Kestrel
`http` launch profile). If you run the API from Visual Studio with the **IIS Express** profile, set it to
`https://localhost:44387` instead; the proxy accepts the self-signed dev certificate (`secure: false`).
Put a machine-specific value in `.env.local` (gitignored) rather than editing `.env`.

When the target is a reverse proxy that already maps to the API's `/api` root (the `sr.mdmpi.com.ph` nginx rule
forwards `/erf/*` to `/api/*`), set `VITE_API_PROXY_STRIP_PREFIX=true` so the dev proxy drops the SPA's `/api`
prefix. For a production build served behind that rule, set `VITE_API_BASE_URL` to the public prefix (e.g. `/erf`).

**Test mode:** `VITE_APP_MODE=test` (in `.env.local` or the build's environment; the committed `.env` keeps
`prod` because Render builds from it) shows the red **TEST** chip in the app bar and the System Administrator's
test-only **Delete** buttons (`shared/ui/AppTestDeleteButton.vue`, calling `shared/api/testData.ts`). It only
decides what is shown; the API refuses the deletes unless its `App:Mode` is `Test` (see Test mode).

**Cached lookups:** fare modes, upload document types, active departments, the unfiltered Work With list, the user's own vehicle and their
rates (per date and department) are kept in memory for 10 minutes by `shared/api/lookupCache.ts`, so opening the
report editor or a summary page again sends no request for them; two calls at once share one request, and a failed
request is not kept. The API modules clear what a save changes (Master data departments, fare modes and document types, users, rate
profiles and assignments, the Rules page for rates, a saved vehicle, test-only deletes), and sign-in and sign-out
clear everything. Nothing goes to browser storage. A change made in another browser shows after at most 10 minutes;
the server validates every save, so a stale entry only affects pick lists and pre-filled amounts. Treat cached
values as read-only. Finance's credit schedule is cached the same way and cleared after Finance saves it. The filing
checklist (`my-filing-readiness`) is not cached, since its credit notice depends on the time.

**Version shown to users:** the sign-in page and the bottom of every page show `ERFWeb v<version> · <commit>`. The
version is `"version"` in `package.json`; the commit comes from `RENDER_GIT_COMMIT` on Render, otherwise
`git rev-parse --short HEAD`, otherwise `local`.

**Versions:** the SPA version is `"version"` in `package.json` (and `package-lock.json`); the API version is
`<Version>` in `Backend/Directory.Build.props`, shown by `/erf/health` as `<version>+<commit>` and in the release
folder name. Every PR to `master` bumps the app(s) it changes, in the same PR (`npm version major|minor|patch
--no-git-tag-version` for the SPA; edit `<Version>` for the API):

| Level | When | Example |
| --- | --- | --- |
| **Major** `x.0.0` | Breaks compatibility: an endpoint or field removed or changed so the other side's deployed version stops working, a database script the previous release cannot run against, a feature removed or a workflow rule users must re-learn | Removing an endpoint the SPA calls |
| **Minor** `0.x.0` | New and backward compatible: a screen, feature, setting, endpoint, optional field or additive database script | The sign-in lockout settings (API 0.2.0, SPA 0.4.0) |
| **Patch** `0.0.x` | No new behaviour: a bug fix, wording, style, performance or refactor | Fixing a label or a rounding bug |

A backend-only change bumps only the API, a frontend-only change only the SPA. Docs-, test- or tooling-only changes
bump nothing. Name the level in the PR description and the change-log line.

**Healthy living page:** `/random-quotes` (`views/HealthyLivingView.vue`; the old `/healthy-living` redirects here; content in
`features/wellness/components/HealthyLivingContent.vue`) is public: signed-out visitors get a plain page with a
**Sign in** button, signed-in users see it inside the app shell. It shows one quote a day from
`features/wellness/quotes.ts` (picked by the local calendar day, so consecutive days differ) plus general
healthy-habit tips. Even local days show a saying from `healthyQuotes`, odd days a Bible verse
(World English Bible, British Edition: modern English, public domain) from `bibleVerses` with its reference. To add or change quotes or verses, edit those lists;
nothing is stored or sent to the API.
The same quote also appears once a day in a dialog on the first signed-in page
(`features/wellness/components/DailyQuoteDialog.vue`, mounted by `AuthenticatedLayout`); the day it was last shown
is kept per user in the browser's `localStorage` (`erfweb.dailyQuote.<userId>`), so a new browser shows it again.

**What's new:** after a new SPA version, `AuthenticatedLayout` shows `features/whats-new/components/WhatsNewDialog.vue`
before the daily quote (not while a password change is forced). It is mandatory: persistent, no close button, and
**Done** only on the last slide. `useWhatsNew` keeps the last version seen per user in `localStorage`
(`erfweb.whatsNew.<userId>`) and shows every release after it, up to the running version; a browser with nothing
stored gets only the newest release, and a user with no slides for their roles gets nothing (the version counts as
seen). To add an entry, put a release at the top of `releases` in `features/whats-new/releases.ts` in the same PR as
the SPA version bump: `version` equal to the new `package.json` version, one slide (icon, title, text) per change users
can see, using the screen's exact labels, and `roles` (API role names) on slides meant for some roles only. Leave out
fixes nobody notices, and add no screenshots (`public/` is served without sign-in). **Help → See what's new**
(`views/HelpView.vue`) reopens the tour with every release up to the running version (`allSlidesFor`); that copy is
`closable` and doesn't change what was seen.

**Help page:** `/help` (`views/HelpView.vue`, signed-in users; **Help** in the rail and on the phone More page) plays a
narrated video beside a searchable list of questions (`features/help/topics.ts`: video, question, written answer,
start time, optional Level 1 / Level 2 badge; `features/help/components/HelpContent.vue`). Everyone sees the
**Introduction** tab first (`public/help/erfweb-intro-guide.mp4`, `intro-*`: what ERS is, what you get, every
role, the paper still submitted to Finance, contacts) and the **Filing a report** tab (`public/help/erfweb-filing-guide.mp4`); Level 1 and Level 2 signatories also see
**Approving reports** (`public/help/erfweb-approving-guide.mp4`, `approve-*` questions), Finance **Finance**
(`public/help/erfweb-finance-guide.mp4`, `finance-*`) and Expense Verifiers **Expense Verifier**
(`public/help/erfweb-verifier-guide.mp4`, `verifier-*`), and System Administrators **System Administrator**
(`public/help/erfweb-admin-guide.mp4`, `admin-*`). The tabs only decide what is
shown; the files themselves are public. The **Standard | HD** switch under the video plays the 1920x1080
copy (`<video>-hd.mp4`) in the same player from the same second; it is fetched only when HD is picked.
Selecting a question plays the video from that part and opens its answer; `/help?topic=<id>` opens a question and
cues the video without playing it. Category questions are `category-<ExpenseCategory>` (e.g. `category-Representation`);
the **?** beside Close in the expense line window opens that topic for the picked category in a new tab, so the line
being typed stays open. Render serves `public/` without sign-in, so the video holds no names: screenshots are blurred
by `Document/help-video/redact.py` before the build. To change a video, follow `Document/help-video/README.txt`
(screenshots, `redact.py`, `build.py filing|approving`, which writes the video here and `chapters.json` /
`chapters_approving.json`), then copy the new start times into `topics.ts` and raise that video's `?v=` in
`HELP_VIDEOS` so browsers drop the cached copy. `HELP_VIDEOS` (in `topics.ts`) is the one place the video addresses
are set: built from Vite's base path, or a full `https://` URL to a file server or CDN. `safeVideoUrl` plays only a same-site path or an `https://` URL; anything else
shows "Video coming soon", and a file that fails to load shows "This video could not be loaded"; the written answers
stay in both cases. Nothing is sent to the API.

`Document/ERS Orientation.mp4` is a separate narrated video of the ERS orientation deck for training sessions,
not played on the Help page. It is built by `Document/help-video/orientation/make_video.py` from the slides in
`orientation/deck/` (`--stills` renders one picture per slide to check the layout first); its narration is in
`orientation/narration.py`, one piece per slide item. It opens with an animated title (`orientation/intro.html`, drawn by `intro()` in `render.js`). Background music comes from `orientation/music.py` (or your
own track in the `MUSIC` environment variable, repeated with crossfades; the current video uses a supplied stock track) and is lowered while the voice speaks; `--music-only` remixes it
without rebuilding the frames.

`Document/ERS Process.mp4` is a second training video, also not on the Help page: an animated cast (one person
per role) walks one made-up report from filing to clearing, with side stories for a return, a lowered amount,
verification and a Finance follow up. It is built by `Document/help-video/process/make_video.py` from the
storyboard in `process/scenes.js` (scenes and narration; `storyboard.html` shows them all, `characters.html` the
cast and its moves). Every frame is drawn because the characters keep moving; `--stills` checks scene starts,
ends and logo handovers first. It reuses the orientation opening and music handling (`MUSIC`, `--music-only`).

`process/deck.html` is the same story as a click-through motion deck for live training: one slide per scene, each
click (or →) plays the next narration piece's reveal with `player.js` timing while the cast keeps moving, ← goes
back, N shows the narration as speaker notes, F is full screen, and `#<scene>-<piece>` opens a given step. It reads
`scenes.js`, so a storyboard change reaches the video and the deck alike. It needs a web server for its scripts
(e.g. `python -m http.server` in the `process` folder); it is also published as a private Claude artifact.

`Document/help-video/stories/` builds the **ERS Stories**: one character-driven story per role (Employee, Level 1,
Level 2, Expense Verifier, Finance, System Administrator), each as a narrated video and a click-through deck. They
reuse the ERS Process cast and add two people: the System Administrator and the **ERS Guide**, who explains each
step. A **roadmap** scene (a winding road with one stop per chapter, the hero walking to the next stop) opens each
story and comes back between chapters. `config.js` holds the cast, palette, logo and the `stories` list with each
video's file name; `scenes/<story>.js` holds one story's scenes and narration. Commands, from the `stories` folder:
`python make_video.py --cast` (cast sheet), then with `--story <key>`: `--thumbs`, `--stills`, or no option for the
full build (`MUSIC` for the stock track). `deck.html` is the deck for every story: the logo opening, then one click
per narration piece, N for notes, F for full screen. `#<key>` opens a story and `#<key>-<scene>-<step>` a step in it
(`?story=<key>` works locally too); the **Story** menu in the bottom bar lists the stories marked `ready: true` in
`config.js`. Done so far: Employee ("My first report", `Document/ERS Story - Employee.mp4`), Level 1 ("A report is waiting
for you", `Document/ERS Story - Level 1.mp4`), Level 2 ("The final say", `Document/ERS Story - Level 2.mp4`) and
Expense Verifier ("Checking the facts", `Document/ERS Story - Expense Verifier.mp4`), Finance ("From approved to
cleared", `Document/ERS Story - Finance.mp4`) and System Administrator ("Setting the rules of the road",
`Document/ERS Story - System Administrator.mp4`). All six are done. `python join_stories.py` joins them into one video,
`Document/ERS Stories.mp4`: the logo opening once, each later story from its cover, a fade through black between
stories and one chapter per story.

## Reporting — R47 "EXPENSE REPORT" (plan Phase 3)

`GET /api/reports/{reportId}/pdf` streams the R47 controlled form as PDF (inline; add `?download=true`
for an attachment). Access: Finance/Admin see all; an employee sees their own; an approver sees reports
with an approval step assigned to them.

Pipeline: `ExpenseReportDocumentLoader` (LINQ read model) → Domain `R47Bucketing` / `R47Layout`
(column bucketing — each column carries the line total (amount × multiplier), VAT is its own memo column —
fare legs of a Transportation or Toll line: one amount row per leg when the fares add up to the line total with no VAT (`R47FareLegs.SplitsTotal`; Invoice/OR no. on the first leg), otherwise the line's row followed by one text row per leg (`R47FareLegRow`: `Taxi: base → LRT Gil Puyat (₱200.00)`, a leg's fare only when not 0) — per-date "Work With" grouping (a line with no location and no Work With joins the group above on the same date, so no empty header row prints) — the header prints `<location> Work w/: <initials>`, each Work With name shortened to its initials (`R47Layout.WorkWithInitials`: "Jay C Abaoag" → `JCA`, names joined by `/`, a one-word entry kept as typed) so full names never print — Crystal-style pagination by height — the detail area height comes from the R47 design (standard 255 pt, about 19 single-line rows; each wrapped line of a long client heading or particulars adds 8.2 pt; `R47Report:DetailHeight` until a design is saved; the old `RowsPerPage` key is ignored), grid text is 5.8 pt `R47Report:GridFont` (Tahoma) as on the Crystal printout, wrapped with the design's `R47GridMetrics`, a group header is never orphaned and is repeated with its date when a group continues on the next page — and the running cash-advance reconciliation: each page carries `cash advance − prior pages' expenses`, less this page's total, giving that page's BAL DUE) → `R47Composer` (every box, rule, text and image at its position, from the R47 design) → `R47Document` (QuestPDF, US Letter landscape) or `R47PdfSharpDocument` (PDFsharp) draws those shapes, as the R47 format says (see [Format of the R47](#format-of-the-r47-rules-page)) → `R47PdfRenderer`.

The PDF engine and the header details (company, title, document code, effectivity date, revision) are the R47
format, set on the Rules page; sizes, widths, type, colours and fixed texts are the R47 design, set in the
[R47 designer](#r47-designer-rules-page). Technical constants (fonts, UTC offset, QuestPDF licence tier) live in
the `R47Report` section of `appsettings.json` (`R47ReportOptions`), which also supplies the R47 format until it is
first saved and the detail height until a design is saved. The MDMPI logo is an embedded resource. Fidelity is checked against the reference printout: `R47PdfRendererTests`
writes `R47-sample-page1.pdf` to the test output folder for side-by-side comparison.

Footer signatories: with a two-step route the Level 1 approver prints in ENDORSED BY and the Level 2 approver
in APPROVED BY (a one-step route fills only APPROVED BY); each signature prints in its own band just above the
name (never covering it) once that step is approved. What prints follows the R47 signature rule (**Rules →
Expense report (R47) → Signatures on the R47**, `Reports.R47SignatureMode`, Domain `R47Signatures`):

| Place on the R47 | E-signature (default) | Status only |
| --- | --- | --- |
| Approved step, image approved by Finance | Image with the ELECTRONIC SIGNATURE watermark + "Electronically signed in ERFWeb <date time> · <ERF ref>" | "Electronically approved <date time>" |
| Approved step, no image or not yet approved | "Electronically approved <date time>" | "Electronically approved <date time>" |
| Employee line, report filed | Approved image with the watermark + "Electronically signed in ERFWeb …", otherwise "Electronically filed <date time>" | "Electronically filed <date time>" |

The stamps sit in the existing signature bands, so the form keeps its height. REVIEWED BY is not an approver; the first value set wins: the employee's own (**Users → Edit →
Reviewed by (R47)**, `users.r47_reviewed_by`, script `019`), then the department's (**Master data → Departments →
Reviewed by**), then the setting `Reports.R47ReviewedBy` (default `FINANCE`) under **Rules → Expense report (R47)**. The employee's
signature, when one is on file, prints over their full name above EMPLOYEE'S SIGNATURE; without one only the name
prints, for the claimant to sign the paper copy.

> **License:** ERFWeb uses QuestPDF under the **Community** license (free, including commercial use)
> because MDMPI's annual gross revenue is under the USD 1M threshold. The threshold is assessed on the
> whole organisation including affiliates/parent group — re-verify at questpdf.com/license if that
> changes, and set `R47Report:QuestPdfLicense` to `Professional`/`Enterprise` if a paid tier is ever needed.

SPA: `/reports/:id/pdf` (view / print / download / open in new tab); the dashboard has a report-ID launcher.
When the claimant previews a report they can file (draft or returned), the page also shows **File report** /
**Re-file report**, which opens the editor at `/reports/:id?file=1` to run the filing checklist and confirmation.

### Format of the R47 (Rules page)

**Rules → Expense report (R47) → Format of the R47** (System Administrator, `PUT /api/admin/settings` with
`r47Format`) sets:

| Field | Printed | Limit |
| --- | --- | --- |
| PDF engine | QuestPDF (`R47Document`) or PDFsharp (`R47PdfSharpDocument`); both print the same form | — |
| Company name | Header, next to the logo | 50 characters |
| Company short name | PDF author and the BAL DUE TO line (e.g. "If due to MDMPI …") | 20 |
| Form title | Header, under the company name | 30 |
| Document code | "Document Code:" box | 12 |
| Effectivity date | "Effectivity Date" box, as typed | 18 |
| Revision no. | "Revision No." box | 10 |

Rules: every value is required and must fit its limit (Domain `R47FormatRules`, also checked in the form); the
limits keep each value inside its header box. Saving stores all seven rows (`Reports.R47Engine` … `Reports.R47RevisionNo`
in `app_settings`), records the changes in `workflow_audit` as `SettingsChanged`, and the next R47 printed, downloaded
or emailed uses them, with no restart. A key never saved (or blank, or an unknown engine name) falls back to the
server's `R47Report` value. The R47 reads the format when it prints, so earlier reports reprint with the current
format, as they do with signatures. Font families and the page size are not on the Rules page; they stay in
`appsettings.json`. Sizes and rows per page are set in the [R47 designer](#r47-designer-rules-page).

### R47 designer (Rules page)

**Rules → Expense report (R47) → Open the R47 designer** (`/admin/r47-designer`, System Administrator) edits the layout
both PDF engines print. The R47 is a stack of bands, top to bottom: header, DATE stamp, employee block, grid headings,
detail area, page totals, revolving fund / GRAND TOTAL row, cash advance and reconciliation, footer, ER reference. The
order of the bands and what each prints are the controlled form and do not change; their sizes do.

- **Drawing.** A scaled drawing of the page (US Letter landscape, 792 × 612 pt). Drag a band edge or a column
  divider, or Tab to it and use the arrow keys (0.5 pt; Shift 5 pt). A grid divider moves width between its two
  columns, so the grid always fills the page. Clicking a band opens its values. Undo (also Ctrl+Z), Discard changes,
  Reset to standard. The drawing is a guide; **Preview PDF** shows the real print.
- **Values** (Domain `R47Design`, limits in `R47DesignRules`): margins; header height and the logo, Document Code and
  Page No. box widths (the company name and title get the rest, at least 150 pt); company name, title, box label and
  box value type sizes; DATE stamp height; employee line height and label width; grid heading and sub-heading heights,
  one-line row height, detail area height (rows per page); the 13 grid column widths (they must add up to the width
  between the margins; a margin change is taken from PARTICULARS); page totals and GRAND TOTAL row heights; cash
  advance box width, row height and reconciliation line height; footer height and promise box width; body, small,
  grid and amount type sizes; the headings/labels colour and the notes/stamps colour; the promise (up to 6 lines of
  70 characters) and its alignment (Left, the standard form, or Center over the employee's signature), the revolving fund line and the note after BAL DUE TO (`{ShortName}` prints the company short name).
- **Checks.** Each size has a range; the form must fit the page (with one cash advance row; more rows push the footer
  down, as before), the promise and the employee's signature must fit the footer, and the reconciliation and
  signatories keep their room. The designer shows the problems as you go; the API checks again on save and preview.
- **Page breaks follow the layout.** The wrap capacity of PARTICULARS and Invoice/OR scales with their widths and the
  grid type size (`R47GridMetrics`), and the detail area height sets how much fits a page. The grid font stays Tahoma
  because the widths are Tahoma's.
- **Preview PDF.** Choose what to print and the engine (the Rules page's, QuestPDF or PDFsharp);
  `POST /api/admin/r47-design/preview` prints it with the unsaved layout. Nothing is saved, sent or audited.
  - **Sample report** (`sample: true`, `R47SampleReport`): made-up data with no real employee or report: three weeks
    of lines, Work With groups, long particulars and invoice numbers that wrap, a cash advance, the filed, endorsed
    and approved stamps, and enough lines for a second page. Use it to check a layout before any report exists.
  - **A report** (`reportId`): search by employee name, purpose or ER reference (`GET /api/admin/r47-design/reports`,
    the 20 most recently updated matches). Drafts are listed too: a report only gets its ER reference when it is
    filed, so a new report shows "Not filed yet". Only reports the administrator may view are listed and printed
    (the same rule as the R47 PDF). The API also still accepts `referenceNo` for a filed report.
- **Save layout** (`PUT /api/admin/r47-design`, after a confirmation): one `app_settings` row `Reports.R47Design` holding
  the layout as JSON; `workflow_audit` gets `SettingsChanged` with only the values that changed. The next R47 printed,
  downloaded or emailed uses it, with no restart; earlier reports reprint with it too. Until a layout is saved (or if
  the stored one cannot be read), the standard form prints with `R47Report:DetailHeight`. A property missing from a
  stored layout keeps its standard value. To go back to the standard form: **Reset to standard**, then **Save layout**.

### PDF libraries — which one to use

ERFWeb has two PDF libraries for making and editing PDFs, both referenced only by `ERFWeb.Infrastructure` (code under
`Infrastructure/Reporting`); Domain, Application, the API and the SPA never reference either. The table also lists
the two that only read PDFs. QuestPDF is never removed.

| Job | Library |
| --- | --- |
| **R47**: chosen on the Rules page (**Format of the R47 → PDF engine**; until saved, `R47Report:Engine`) | `QuestPdf` (default): `R47Document`. `PdfSharp`: `R47PdfSharpDocument`. Both draw the same shapes laid out once by `R47Composer` from the R47 design and the Domain layout (`R47Design`, `R47Layout`, `R47Signatures`, `R47TextMetrics`) |
| **Summary and list exports** (`ExportPdfDocument`) and any new printed form or report | **QuestPDF** |
| **Work on PDF files that already exist**: merge or append (e.g. an R47 plus PDF receipts), split, import or reorder pages, overlay on a page ERFWeb did not make, page count | **PDFsharp** (QuestPDF cannot open existing PDFs) |
| **Read the text of an uploaded PDF** (only the attendance sheet's form code, `Infrastructure/Expenses/PdfFormCodeReader`) | **PdfPig** (Apache-2.0); PDFsharp cannot extract text |
| **Show a PDF receipt in the browser on phones and tablets** (SPA only, `src/shared/pdfPreview.ts`; desktop frames the PDF) | **pdf.js** (`pdfjs-dist`, Apache-2.0), pinned to exactly 4.10.38: 5.x needs newer browsers than some Android phones have. Loaded only when a PDF receipt is shown, in its own chunk with its worker; scripts in a PDF never run (`isEvalSupported: false`) |
| **Capture the page for a Contact IMS concern** (SPA only, `features/support/screenshots.ts`) | **html-to-image** (MIT), pinned to exactly 1.11.11. Loaded only when Report a problem is selected; draws the page's own DOM in the browser, nothing leaves the page until the user sends the form |

Switching the R47 engine: **Rules → Expense report (R47) → Format of the R47 → PDF engine**, then **Save rules**; the
next R47 uses it, with no restart. Nothing else changes: same URL, same layout and pagination, same signature rule.
`R47Report:Engine` in `appsettings.json` only applies until the format is first saved on the Rules page; an unknown
value there stops the API's R47 from rendering, so use exactly `QuestPdf` or `PdfSharp`.

Rules:

- **PDFsharp is pinned to exactly 6.2.4** (`[6.2.4]` in `ERFWeb.Infrastructure.csproj`), the last MIT release.
  PDFsharp 6.5.0 and later are AGPL-3.0 or a paid empira licence and refuse to run until one is chosen in code
  (`PdfSharpLicense`); AGPL would oblige ERFWeb to offer its source code to its users. Do not upgrade without that
  licence decision.
- Both R47 engines must print the same form. A change to what the R47 prints (a column, a label, a signature rule)
  goes into `R47Composer`, the one place the form is laid out, and a new size or text the designer should control
  goes into Domain `R47Design` (with its range in `R47DesignRules` and the SPA's `features/admin/r47Design.ts`). The
  two documents only draw shapes (boxes, rules, one-line texts, runs of styled text, images) and stay free of layout.
  `R47PdfRendererTests` runs every R47 test on both engines and writes `R47-sample-*.pdf` (QuestPDF) and
  `R47-sample-*-pdfsharp.pdf` to the test output folder for side-by-side comparison.
- Neither engine lays the R47 out: the composer places every box and text, and wraps grid text with Domain
  `R47TextMetrics.Wrap` and the design's `R47GridMetrics` (the same Tahoma widths pagination counts), so a row always
  holds the lines it was paginated for. QuestPDF draws each shape in an absolutely positioned layer; its text boxes are
  widened away from their anchor so a line never wraps, as in PDFsharp.
- PDFsharp fonts come from the Windows fonts folder through `PdfSharpFonts` (Calibri, Tahoma, Times New Roman,
  Arial, Segoe UI, Verdana). Another `R47Report` font name fails the PDFsharp engine with a clear error; QuestPDF is
  unaffected. The PDFsharp engine therefore needs Windows, as the API server is.
- New layouts other than the R47 are QuestPDF.
- Never write uploaded PDFs, their text or their file names to logs or `workflow_audit`; log page counts only.
- PDFsharp 6.2.4 needs no licence setting. QuestPDF's licence tier stays in `R47Report:QuestPdfLicense`.

## Authoring & filing (plan Phase 4)

Employees create, edit, and file their own ERFs; everything is EF Core + LINQ inside the serializable
`ITransactionRunner` (commit on success, rollback on any failure). Each transaction first publishes the
acting user to PostgreSQL (`set_config('app.current_user_id', …, true)`) so the `fn_record_history`
trigger stamps `record_history.changed_by`.

**Report period is required in the form.** The report header (**New expense report** and **Report details**)
shows **Report period** as one boxed range, marked **Required**: **From** → **To**, quick picks **This week**, **Last
week** (Monday to Sunday), **This month** and **Last month**, and a summary ("7 days · Dec 1, 2026 – Dec 7, 2026")
once both are set (`ReportPeriodField.vue`); on phones From and To stack. It sits above Purpose, which is filled from it. **Create report** or
**Save changes** with a date missing marks the box and focuses the empty date; a To before From shows at once. The
API requires both too: creating or saving a header without them answers 400 on `dateFrom` / `dateTo` (Domain
`ReportWorkflowRules.ReportPeriodErrors`, used by `ExpenseReportService.ValidateHeader`), and filing refuses a draft
saved without them earlier ("The report period is required…", `FilingBlockers` `hasReportPeriod`).

**Line date and the report period.** A line's date must fall in the report period (`ExpenseLineRules.Validate`,
400 on `transactionDate`). The line dialog's **Date** picker offers only the period's days, says "Report period:
<from> to <to>" under the field, starts a new line on a date inside it, and refuses a date typed outside it before
saving (`ExpenseLineDialog.vue`). After **Add line** the dialog stays open on the same date and asks "Line added. What
is the next line?" with **Stay on <date>** and **Go to <next date>**; it does not ask on the period's last day, and
changing the date by hand dismisses those two.

**Same visit, other expense.** The same banner offers **Same visit, other expense** (also on the period's last day)
for another expense at the same place, e.g. Parking and then Toll: the next line keeps the date of the line just
added, its expense type, Location, Work with, service no., instrument, serial, remarks and linked CRM activities;
category, particulars, amount, VAT and Invoice/OR start over. Each line is still saved and checked on its own.

**Each meal once a day.** An employee claims Breakfast, Lunch, Dinner and OT meal at most once a day, across this
report and their other reports that are not Rejected (Domain `DuplicateMealRules`, `DuplicateMealCheck`; "OT Meal"
and "OTMeal" alike; a Meals line without a meal type is not compared). A Meals line repeating a meal is refused on
save (400 on `meals`, shown under the meal chips: "You already claimed Lunch on 17 Nov 2026 on this report.", or the
other report's ERF number), and filing checks again (`ReportWorkflowRules.FilingBlockers`).

| Endpoint | Purpose |
| --- | --- |
| `GET /api/reports` | My reports, paged (`page`, `pageSize`, `sort`, `direction`, `status`, `search`) |
| `POST /api/reports` · `GET/PUT/DELETE /api/reports/{id}` | Create / read / update header + cash advance / delete (never-filed only) |
| `POST /api/reports/{id}/lines` · `PUT/DELETE …/lines/{lineId}` | Expense lines with meal / fare-leg items. Every Transportation fare leg saved names its fare mode (`fareModeId`, plus `fareModeDetail` for modes such as Others); legs saved before script 016 have none until the line is saved again. Toll lines take legs too (one per toll road), saved with no mode |
| `PUT /api/reports/{id}/lines/order` | Body `{ lineIds }`: every active line once, in the order the R47 prints them (saved as `sort_order`). A list that no longer matches the report's lines → 409. The editor's **Sort** menu (date or total) calls it |
| `GET /api/lookups/fare-modes` | Active fare modes for the fare-leg picker, in sort order |
| `GET /api/lookups/document-types` | Active "This file is a" upload types (`code`, `name`, `hint`), in order |
| `POST /api/reports/{id}/cash-advances` · `PUT/DELETE …/cash-advances/{lineId}` | Rows of the CASH ADVANCE RECEIVED block (Liquidation of Cash Advance only); the R47 reconciles against their total |
| `GET/POST /api/reports/{id}/attachments` · `GET …/{aid}/content` · `DELETE …/{aid}` | Receipt scans (`multipart/form-data`, field `file`, optional `documentType`: the code of an active type on **Master data → Document types**, default `Receipt`, else 400; the list returns `documentTypeName`); stored as `bytea` in `receipt_attachments`, not on disk. The browser shrinks JPEG/PNG photos first (`src/shared/images.ts`: longest side 1600 px, JPEG 80 %, EXIF orientation applied, PDFs untouched, original kept if not smaller). On phones and tablets **Take photo** opens the in-app camera (`AppCameraCapture`) |
| `POST /api/reports/{id}/file` | File / re-file → `ForApproval`; snapshots the approval route into `approval_steps` |
| `POST /api/reports/{id}/reopen` | Pull a `ForApproval`/`Approved` report back to `New` (supersedes the cycle) |
| `GET /api/lookups/copy-recipients` | Active accounts a listed employee may pick for the VISMIN copy |
| `GET /api/lookups/work-with` · `my-rates` · `my-filing-readiness` | Editor lookups (`crmActivitiesAvailable` turns on **From CRM**) |
| `GET/PUT /api/lookups/my-vehicle` | The signed-in employee's own saved vehicle (`model`, `plateNo`; both empty clears it; plate saved upper-case); audited `Account.VehicleChanged` without the values |
| `GET /api/reports/{id}/crm-activities?date=YYYY-MM-DD` (report owner) | The owner's CRM activities on the line's date, every status, Completed first and marked when already claimed (see CRM activities on expense lines) |

Rules (Domain, unit-tested): a report is editable only while `New` or `Returned`; filing requires ≥ 1 active
line, a configured approval route, a purpose, a cash-advance amount for a
Liquidation of Cash Advance, and a revolving-fund amount for a Replenishment of Revolving Fund. The money block
follows the type exactly as the desktop form did: only a Liquidation stores the CASH ADVANCE RECEIVED block, only a
Replenishment stores the revolving fund, a Reimbursement stores neither. A line's total is **amount × multiplier**
(per-diem: `(days − minus) × daily`) rounded the desktop way: a receipt-backed line with multiplier 1 keeps centavos,
every other line rounds to whole pesos (midpoint to even, like VB `Math.Round`). VAT is a separately entered memo
figure allowed only with an Invoice/OR number. **BAL DUE TO** on the R47 is never stored: it follows the sign of
`cash advance − expenses` (`BalanceDueRules`) — positive is due to MDMPI, otherwise due to the employee — because the
legacy `sp_rptER` never read the old `BalanceTo` column and the desktop always wrote `'EMPLOYEE'`. Re-filing after a return
opens a new `cycle`; reopening supersedes pending steps and withdraws Finance tracking. Every mutation
carries the row's `rowVersion` (`xmin`); a stale value → **409** and the SPA reloads.

**Finance credit schedule (Finance rules phase 1, Finance-owned since 2026-12-22).** Finance credits approved ERs
once a week. On **Credit schedule** (`/credit-schedule`, Finance only; the System Administrator does not set it)
Finance sets the credit day (Monday to Friday, default Friday), the approval cutoff day (on or before it) and time,
default Wednesday 12:00 in the business time zone (`ReferenceNumber:UtcOffsetHours`), and **Holiday weeks**: for one
credit day, an earlier last approval date (within the 6 days before it, or on it) and time, with a note for
employees; the credit day stays. An ER **fully approved** before a week's cutoff is credited that week's credit day,
later the next week's (Domain `CreditScheduleRules`: `UpcomingWeeks`, `CreditDateFor`). On final approval
`ApprovalService` stores it in `expense_reports.credit_date` (script `041`; cleared on re-file), shown on the
report's Finance card (**Credit day**), as **Credit <day>** in the Finance queue and in the **Credit date** column of
its CSV. Every signed-in user reads the next weeks through `GET /api/lookups/credit-schedule` (Dashboard **Next
Finance credit** card, **See schedule**); `my-filing-readiness` `nextCredit` feeds a grey checklist item and a box
in the File report dialog (amber in a holiday week). A notice only: filing and approval are never blocked, and
nothing is sent by SMS or email. Stored as one JSON row `Finance.CreditSchedule` (Domain `CreditSchedule`, every
property defaulted; at most 30 holiday weeks, those over 60 days past dropped on save), audited `SettingsChanged`.
Until Finance first saves it, it is built from the cutoff saved on the Rules page before (the `cutoffEnabled`,
`cutoffWeekday`, `cutoffTime` properties `FinanceRuleSet` keeps for that only). `expense_reports.filed_late` (script
`025`) is no longer set; older reports keep their **Late**.

The other Finance rules are stored as one JSON row, `Business.FinanceRules` (Domain `FinanceRuleSet`, validated by
`FinanceRuleSetRules`; a property missing from the stored JSON keeps its default), audited `SettingsChanged`, read
at save or filing time, so a change applies at once.

**Sponsorship, Demo and Representation (Finance rules).** Categories that need a document attached to the report
before a line can be added (confirmed with Finance on 2026-11-11): an approved Activity Request Form for Sponsorship
(new category), an ISO-registered attendance sheet for Demo (new category), the food or meal receipt for
Representation. When uploading under **Receipts** the employee picks what the file is (**This file is a**: the active
types on **Master data → Document types**, script `035`: built in are Receipt, Activity Request Form, ISO attendance
sheet, Food receipt, Lodging receipt, Gas receipt, Vehicle purchase receipt and Job Order (JO), which the rules below
check, so their code is fixed and they stay active; PR Form and any type the System Administrator adds are labels
only, nothing requires them; a form type (Activity Request Form, ISO attendance sheet, Job Order, PR Form) shows an
amber notice to upload only the approved, signed form); the field is the top row of the upload card and opens a
bottom sheet on phones and tablets, a menu on desktop, each type with an icon and its hint; `documentType` (the code) in the upload form, stored in `receipt_attachments.document_type`, NULL for older files = Receipt).
The document comes first: choosing Sponsorship or Demo in the line dialog shows an amber note with **Upload** until
the report has that document, **Save** stays off, and the server refuses the line (400 on `category`). Filing checks
again (checklist item and blocker) in case the document was deleted afterwards (Domain `CategoryDocumentRules`). **Rules → Finance rules → Sponsorship and Demo** switches each category (`sponsorshipEnabled`,
`demoEnabled`) and each document rule (`sponsorshipRequiresDocument`, `demoRequiresDocument`,
`representationRequiresDocument`), all on by default (Representation itself cannot be switched off); a
category switched off is hidden in the line dialog (`my-filing-readiness` returns `unavailableCategories` and
`requiredDocuments`), refused when a line is saved, and blocks filing a report that still has one. Both categories
print under OTHERS (Foreign: Other Exp.).

**Lodging (Finance rules).** A Lodging line is an amount per night times the nights (the line multiplier, labelled
**Nights** in the dialog; computation "(n Nights) * amount"). The per-night rate (Domain `LodgingRules`) comes from
**Rules → Finance rules → Lodging**: `lodgingRateBasis` `RateProfile` (default, the claimant's rate profile Lodging
line in force on the expense date, so per employee, grade, department or company) or `Flat` (`lodgingFlatRate`,
required above 0). `my-rates` returns it as `lodgingRate` and the dialog pre-fills it on a new line. With
`lodgingCapAtRate` (default on) a per-night amount above the rate is refused when the line is saved; no rate set
means no limit. `lodgingEnabled` switches the category like Sponsorship and Demo. With `lodgingRequiresDocument`
(default on) a Lodging line needs a `LodgingReceipt` attachment (the official receipt from the hotel or lodging)
before it is saved and at filing, like Representation's food receipt. Lodging prints under OTHERS
(Foreign: Other Exp.). Location-based rates are not supported.

**Gas and Vehicle emergency purchase (Finance rules).** Two categories for the issued vehicle (`Gas`,
`VehicleEmergency`; `gasEnabled`, `vehicleEmergencyEnabled`, on by default). Their Particulars must read
"reason - vehicle model - plate no." (Domain `VehicleParticulars`, 400 on `particulars` otherwise; the reason may
itself contain " - "); the line dialog shows Reason, Vehicle model and Plate no. instead of Particulars. Reason is
picked from suggested reasons per category (`vehicleReasons` in `features/expenses/labels.ts`, e.g. Client visit,
Flat tire) or typed. Reason and **Work with** use `shared/ui/AppPickerField.vue` instead of a dropdown: tapping the
field opens a pop-up list (full screen on phones and tablets) with a search box, one tap for Reason, tick boxes and
**Done** for Work with, and "Use “…”" for a typed entry. The line dialog's category tiles are grouped by kind
(Meals, Lodging, Transportation, Gas, Toll, Parking, Vehicle emergency, Representation, Sponsorship, Demo, Others
last; `TILE_ORDER` in `ExpenseLineDialog.vue`, the rate pages keep their own order) and are all one height (labels
at most two lines; the Vehicle emergency purchase tile reads "Vehicle emergency") and Local / Foreign is as tall as
the Date field. Lines are
verified as **Rules → Finance rules → Gas and Vehicle emergency purchase** says (`gasVerification`,
`vehicleEmergencyVerification`: `Both` default, `Person`, `Document`, `None`; Domain `CategoryVerification`).
`Document` works like Lodging's receipt: the line needs a `GasReceipt` or `VehiclePurchaseReceipt` attachment before
it is saved and at filing. A vehicle emergency purchase needs both the receipt and the company's ISO **Job Order
(JO)** (`JobOrder`; two `RequiredDocument` entries for the category); the line dialog's warning names every document
still missing and offers a choice of which one to upload. Gas needs only its receipt. Like the Demo attendance sheet,
a Job Order must be form **R42** (`jobOrderFormCode` on the same card, `CategoryDocumentRules.FormCodeFor`): a PDF is
searched for the code, a photo or scan needs the employee's confirmation ("Is this the Job Order?"), and an upload
without either does not count. `Person`: when the last signatory approves, `ApprovalService` opens one verification
request per active Gas or Vehicle emergency purchase line that has none open, in the same transaction, requested by that signatory with the reason "Automatic:
… (Finance rule)"; the Expense Verifiers who did not approve the report get one notification after commit. The
requests then follow the normal verification flow and Finance cannot clear the report while one is open. A rule
changed later does not touch requests already raised. Both categories print under OTHERS (Foreign: Other Exp.).
**Saved vehicle:** each user may keep one vehicle (`users.vehicle_model`, `users.vehicle_plate_no`, script `029`;
Domain `VehicleParticulars.VehicleProblems`: both or neither, model up to 60 and plate up to 20 characters, no
" - "). A new Gas or Vehicle emergency purchase line fills Vehicle model and Plate no. from it. After such a line is
saved with a model and plate that differ from the saved ones (or none is saved), the report editor asks **Save your
vehicle?** (or offers to replace it); **Save to my details** calls `PUT /api/lookups/my-vehicle`, **Cancel**
remembers that plate in the browser so it is not offered again. There is no vehicle field on the admin user page.

**Fleet card (Finance rules).** The System Administrator marks an employee who has a company fleet card with **Has a
fleet card** on the user form (`users.has_fleet_card`, script `031`; `hasFleetCard` on the user DTOs, an update
without it leaves it as it is; audited in `Admin.UserUpdated`). With **Rules → Finance rules → Fleet card** on
(`fleetCardRuleEnabled`, default on), such an employee is reimbursed for Gas only when the card could not be used: the
Reason part of their Gas line's Particulars (Domain `VehicleParticulars.Reason`) must match one of
`fleetCardGasReasons` (ignoring case and extra spaces; up to 30 reasons of at most 80 characters, no " - "; 11
defaults in Domain `FleetCardRules.DefaultReasons`). `ExpenseLineService` refuses another reason (400 on
`particulars`) and filing lists every Gas line whose reason is not on the list (lines saved before the card or a
renamed reason). `my-filing-readiness` returns the list as `fleetCardGasReasons` (null for employees without a card
or with the rule off) and the line dialog offers only those reasons, with a note. With
`fleetCardOtherReasonAllowed` the holder may type another reason and nothing is refused. Vehicle emergency purchases
and employees without a card are not affected.

**Work With meals (Finance rules, requirement 2).** The employee who tags someone as Work With is liable for their
meal, so the tagged person cannot claim it. When a line is saved, `WorkWithMealCheck` matches each Work With name
(split like the R47 initials, Domain `WorkWithMealRules.Names`) to an active Work With account by full name, ignoring
case, and stores the matches in `expense_lines.work_with_user_ids` (script `030`; lines saved before it tag nobody).
A typed name, or a name two accounts share, tags nobody. A tag counts as soon as the other employee's line is saved,
on a draft too; a Rejected report never counts, and removing the line or deleting the draft frees the tagged person. **Rules → Finance rules → Work With meals**
(`workWithMealsEnabled`, on; `workWithScope`, Finance question 3): **The same meal on that date** (`MealsOnly`,
default: the filer's Meals line refuses the tagged person's Meals line on that date with a shared meal type, "OT Meal"
and "OTMeal" alike; other meals that day are fine) or **Any expense on that date** (`AllExpenses`). The tagged person's
line is refused on save (400 on `meals`, or `transactionDate` for All expenses, naming the filer, the meal and the
date), and filing re-checks every line (`ReportWorkflowRules.FilingBlockers`), which catches a tag saved after the
line was. While someone is picked under **Work with**, the line dialog shows the notice from
`my-filing-readiness` (`workWithNotice`, null when the rule is off). The one who paid
(who tagged) claims the meal, so a tag saved after the tagged person already claimed it is never refused; instead
both lines carry a warning, worked out when the report is read (`WorkWithMealCheck.WarningsAsync`, line field
`workWithWarnings`, shown under the line in the editor and on the review page): on the payer's line "<B> also claimed
this Lunch on <date> (<ERF ref>, <state>). You paid as Work With, so you claim it; Finance sees both.", on the tagged
person's line "<A> paid for this Lunch … <A> claims it; remove this line or lower it." The tagged person's approver
can **Return** the report or lower the line (the **Paid by Work With** reason chip names A); the warnings stay even
on a line lowered to 0.00, as the record, and Finance sees them on both reports. No verification request is opened:
the Expense Verifier has no part in meals (Gas and Vehicle emergency purchase stay as phase 6 set them). If the
tagged person was already paid, Finance settles it outside ERS (recover it, or lower the payer's line before it is
approved).

**ERF reference number.** Issued by the system on **first filing** as a yearly series
`ERF-2026-000142` (`ReferenceNumberFormat` + `ReferenceNumberGenerator`): one counter row per
`PREFIX-YYYY` in `reference_series`, incremented inside the filing transaction. Two filings racing for the
same number make PostgreSQL fail one with a serialization error, which the DbContext's
`EnableRetryOnFailure` replays through the transaction runner, so the series stays unique and gapless
(deleted drafts never consume a number; returns and re-files keep theirs). Drafts show "Assigned when filed".

Header/line updates, deletes, filing and reopening write `workflow_audit` rows in the same transaction.
Filing hands a `ReportFiledNotification` to `IApprovalNotifier`, which logs it, texts it (Lasius) and emails it
with the R47 attached (SMTP). Delivery runs after the filing commits and can never roll it back.

SPA: **My reports** (`/reports`, status/search filters, deep-linkable `?status=`), **New report**
(`/reports/new`), and the **editor** (`/reports/:id`: header + cash advance, grouped expense-lines table,
add/edit line dialog with meal chips, fare legs (each with its mode: Taxi, Grab, Angkas, Jeepney, ...), toll legs (entry, exit, toll) and per-diem preview, receipts panel, approval timeline,
filing checklist, file / re-file / reopen / delete with confirmations).

## Auth (plan Phase 0)

Cookie session (`ERFWeb.Session`) + antiforgery (`X-CSRF-TOKEN`). Endpoints:
`GET /api/auth/antiforgery`, `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`,
`POST /api/auth/password`, `GET /api/health`. Passwords verify with PBKDF2; the administration console (below) creates
users, or seed one with a `Pbkdf2PasswordHasher.Hash` value. The session's Role claims are the account's **Active**
grants in `user_roles` plus the implicit `Employee`.

**Usernames ignore case:** sign-in finds the account whatever case is typed (`JDelaCruz`, `jdelacruz`); if two old
accounts differ only in case, the exact match wins. A new account cannot differ from an existing one only in case
("That username is already taken."). The account keeps the case it was created with. `App:TestRecipient` ignores case too.

**Sign-in lockout (Phase 8.3):** five failed sign-ins in a row lock that username for 15 minutes (`login_security`;
failures older than the lock time no longer count). The System Administrator changes both on **Rules → Sign-in
security** (3 to 20 attempts, 1 to 1440 minutes; `Security.LoginMaxFailedAttempts` and `Security.LoginLockoutMinutes`
in `app_settings`, Domain `LoginLockoutPolicy` / `LoginLockoutRules`); a change applies to the next lock. The count is
kept under the account's stored username whatever case is typed (unknown names under their lower-case form), so another
case gets no extra attempts. Unknown usernames are counted the same way, so a lockout never reveals
whether an account exists. While locked, `POST /api/auth/login` answers **423** `account_locked` with how many minutes
are left, without checking the password. A successful sign-in clears the count; an administrator's password reset
unlocks the account. Each lockout writes `Auth.LockedOut` (username tried, never the password) to `workflow_audit`.

**Rate limits:** per client address, `RateLimiting:SignInPerMinute` (default 30) for sign-in and password change and
`RateLimiting:ApiPerMinute` (default 1200) for everything else. Beyond them: **429** `rate_limited` with `Retry-After`.
The client address comes from nginx's `X-Forwarded-For` only when nginx is listed in `ReverseProxy:KnownProxies`.

**Password change:** `POST /api/auth/password` `{ currentPassword, newPassword }` (signed in). The new password needs at
least 8 characters, must differ from the username and from the current one; a wrong current password is a 400 on
`currentPassword`. Success re-issues the session cookie and writes `Auth.PasswordChanged`. SPA: **Change password**
in the account menu (`/account/password`).

**Must change password (script `015`):** a password set by an administrator (new account or reset) sets
`users.must_change_password`. Sign-in still works, but the SPA goes straight to the change-password page and the API
answers every other call with **403** `password_change_required` until the user picks their own. Existing accounts are
not affected (the column defaults to `false`).

**Cookies:** the API sets two cookies, both strictly necessary: the session cookie (`Authentication:SessionCookieName`)
and the antiforgery cookie (`Authentication:AntiforgeryCookieName`). The SPA keeps preferences in `localStorage` only (`erfweb.theme`, `erfweb.nav.expanded`,
`erfweb.dailyQuote.<userId>`, `erfweb.declinedVehiclePlates`); there are no analytics or third-party cookies, so there
is no consent banner. The sign-in page states this and opens **What ERS stores**, and Help has **Cookies and privacy**
(both `shared/ui/AppCookieList.vue`; update it when a cookie or storage key is added). If the browser refuses
cookies (`navigator.cookieEnabled`) or `/auth/me` answers 401 right after a successful sign-in (`session.login`), the
sign-in page asks the user to allow cookies for the site (on iPhone and iPad: Settings → Safari → Block All Cookies
off). An antiforgery refusal that survives the client's retry is not proof of blocked cookies (changed server keys
give the same `antiforgery_validation_failed`, and the SPA cannot read the API's cookie), so it gets a neutral
message: allow cookies if the browser blocks them, otherwise try again or call IMS.

**Security headers** on every API response: `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`,
`Content-Security-Policy: frame-ancestors 'self'` plus the `Cors:AllowedOrigins`, and `Cache-Control: no-store` unless
the endpoint set its own. HSTS is left to nginx (it serves other applications on the same host).

**Response compression** (`Middleware/ResponseCompressionSetup.cs`): JSON, problem details and CSV exports go out
Brotli or gzip compressed (fastest level) when the browser asks for it, since nginx in front does not compress them.
`EnableForHttps` is on because requests reach Kestrel marked as HTTPS. `/api/auth` (sign-in, the session user, the
antiforgery token) is never compressed, so no secret is compressed next to text a third party controls (BREACH).
PDFs and images are already compressed and are sent as they are. nginx must keep passing `Accept-Encoding` to the
API (its default; do not add `proxy_set_header Accept-Encoding ""` to the `/erf/` location).

## Administration & accounts (plan Phase 1, RBAC v0.6)

Roles are additive rows in `user_roles` (script `006`): `Employee` (implicit, everyone), `SignatoryLevel1`,
`SignatoryLevel2`, `Finance`, `ExpenseVerifier`, and `SystemAdministrator`. The old
`users.role` column is migrated by `006` (`Manager` → `SignatoryLevel1`, `Admin` → `SystemAdministrator`) and dropped.

Rules enforced by the API (Domain `RoleRules` / `AccountRules`, unit-tested):

- **No countersign.** A grant is `Active` as soon as a System Administrator saves it. Dual approval (9.8) and the
  `BusinessOwner` role were dropped by script `017`, which activated any grant still pending and deleted Business
  Owner grants (both audited). The `countersigned_*` and `is_bootstrap` columns remain as history.
- **No self-change (9.7).** An administrator cannot edit, deactivate, reset, or change roles on their own account.
  One administrator (`admin`) is enough; `admin2` from `006` is optional and can be deactivated.
- **Stacking (section 3).** A System Administrator holds no transacting role; Finance cannot be a Signatory;
  Finance cannot be an Expense Verifier. Violations return 400 with `errors.role`.
- **Separation of duties.** A System Administrator never sees report contents (`ReportAccessPolicy`) and never
  edits an ERF (`ReportEditGate` is owner-only; there is no proxy filing).
- **Cooling period (9.11).** A new account can file only after `Business.CoolingPeriodDays` (default 3) have
  passed since registration; `my-filing-readiness` reports `coolingPeriodElapsed` / `coolingPeriodEndsAt`.
- Every change writes an `Admin.*` row in `workflow_audit` inside the same transaction; `GET /api/admin/audit`
  is read-only for System Administrators **and Finance** (9.10).

| Endpoint (policy) | Purpose |
| --- | --- |
| `GET/POST /api/admin/users`, `GET/PUT …/{id}`, `POST …/{id}/active`, `…/password`, `GET/POST/DELETE …/signature` (SystemAdministrator) | Register and maintain accounts; load or remove the signature printed on the R47 |
| `POST /api/admin/users/{id}/roles` · `POST …/roles/{role}/revoke` (SystemAdministrator) | Grant, revoke |
| `GET/POST/PUT /api/admin/master-data/{departments,cost-centers,currencies,sites,job-grades,fare-modes,toll-gates,toll-rates,document-types}` · `GET …/expense-categories` | Master data (deactivate, never delete). A job grade's or document type's code is fixed once created; a built-in document type (`isBuiltIn`, used by the Finance rules) stays active. Fare modes replace the legacy `dbo.tbFare` list. Toll gates (expressway, name, order) and toll rates (expressway, entry, exit, Class 1 amount, effective from) feed Toll legs (`GET /api/lookups/toll-gates`, `/toll-rates`). A cost center needs a department and carries `budgets` (`[{ year, amount }]`); saving sends the years to set or clear (`amount: null`) |
| `GET/PUT /api/admin/settings` | Workflow rules (Level 2 threshold, SLAs, escalation), business rules (filing cut-off, receipt threshold, cooling period), notification switches, account email domains, the R47 REVIEWED BY and signature rule (`r47SignatureMode`: `ESignature` or `StatusOnly`), the sign-in lockout (`loginMaxFailedAttempts`, `loginLockoutMinutes`), Contact IMS (`supportConcerns`, see [Contact IMS](#contact-ims-concerns)); stored in `app_settings` |
| `GET /api/signatures?status=Pending\|Approved` · `GET …/{userId}/image` · `POST …/{userId}/approve` · `POST …/{userId}/reject` (Finance) | Finance's review of signature images. Approve and reject send `{ uploadedAt, note? }` (the upload reviewed; a newer one answers 409). Rejecting removes the image. Your own signature answers 403 |
| `GET /api/admin/crm/employees?search&includeInactive` · `GET …/{employeeId}` (SystemAdministrator) | CRM employee lookup for the user form (see CRM employee link) |
| `GET /api/admin/audit?event&actorUserId&from&to` (SystemAdministrator, Finance) | Append-only audit trail |

**Job grade** is required on every account and picked from the active grades on **Master data → Job grades**
(`job_grades`, script `028`; seeded with `Staff`, `Specialist` and `Supervisor`). The code is stored on the user
and on Grade rate assignments, so it cannot change once created; the name is shown on screen and can change. A
deactivated grade stays on the users and rates that already have it (`JobGradeCheck`).

First-time setup (plan flow 1): sign in as `admin`, create accounts and master data, set the rules, grant the
signatory roles, then give each signatory a scope (Scope page) so reports route to them.
A department's own R47 REVIEWED BY is edited on **Master data → Departments** (stored in
`department_signatories.reviewer_initials`; blank uses the Rules default). The endorser and approver initials
in that table are only a fallback before filing and are still maintained by SQL.

### CRM employee link

The CRM holds no employee email, so an account is tied to the CRM by the CRM **employee ID** (e.g. `CNT-001`),
stored in `users.crm_employee_id` (script `018`). The later CRM activity endpoints (visits and service work to
claim on expense lines) take this ID. The data contract with the CRM team is
`Document/CRM-API-Integration-Spec.md`; their side is the "CRM Employee Lookup API for ERFWeb".

- **Picking.** On New user and Edit, the CRM link field searches the CRM by name, initials or employee ID
  (2 characters or more; "Include people who have left" adds leavers). The admin picks one person; the stored
  ID shows in the read-only **CRM employee ID** box beside it. Names are never matched automatically.
- **Prefill.** Picking fills **Full name** and **Mobile no.** from the CRM (`fullName`, `mobileNumber` = CRM
  `CNTNUM`) only when those fields are empty. Email, department and the other fields are entered by hand.
- **Rules (`UserAdminService`).** One CRM employee links to one account (also a unique index). On create, and on
  edit when the link changes, the server asks the CRM whether the ID exists; an ordinary profile edit never calls
  the CRM. Clearing the field and saving removes the link. The ID is in the `Admin.UserCreated` /
  `Admin.UserUpdated` audit rows.
- **Server to CRM.** `CrmEmployeeDirectory` calls `GET {Crm:BaseUrl}/employees?search=` and
  `/employees/{employeeId}` with the key in `X-Api-Key`. It logs only the HTTP status, never the search text,
  the key or the response. The browser never calls the CRM.
- **Errors.** 400 when the search is shorter than 2 characters; 503 `crm_not_configured` without the `Crm`
  section; 503 `crm_unavailable` when the CRM refuses (wrong key, 5xx), times out or answers unreadable JSON.
  The account can always be saved without a link.

### CRM activities on expense lines

An employee whose account is linked to the CRM can pre-fill an expense line from a completed CRM activity: a
Sales itinerary visit (`ITI-…`) or a PS/TSG service report (`SR-…`), including reports where another engineer
listed them as work-with. The CRM supplies what, where, when and with whom; the employee still picks the
category and enters the amount, Invoice/OR, VAT and receipts. Their side is the CRM team's "CRM Employee and
Activity API for ERFWeb".

- **Picking.** **From CRM** in the line editor (shown when `my-filing-readiness` reports
  `crmActivitiesAvailable`) lists all the employee's activities on the line's date: Completed ones first, which
  can be picked, then Open and Cancelled ones, shown greyed out so the day is complete (one CRM call per status).
  The previous/next day arrows step one day at a time inside the report period (the API refuses days outside
  it), so an empty day no longer means closing the picker. Each pickable activity has a checkbox, so a visit that
  served several instruments (one activity each) goes on one line: tick them and press **Use N activities**
  (ticks are for one day; stepping to another day clears them). The ticked activities fill Date (`activityDate`),
  Location (`customer.name`), Work With (the other people, by their ERFWeb name where linked), Service no.,
  Instrument and Serial no., each joined with " / " in the order ticked (e.g.
  `SR-FLD26286018 / SR-FLD26286048`), and on a Transportation line the first fare leg (`travel.origin` →
  `travel.destination`). Particulars keeps the category default (Meals, Transportation, Toll, Parking…) and every
  field stays editable. The line keeps the links in the order ticked (`expense_lines.crm_activity_ids`, scripts
  `020` and `023`; at most 10); removing every chip makes it an ordinary typed line. Typing lines by hand always works.
- **Rules (`CrmActivityClaimCheck`).** For each activity a line gains, the server asks the CRM
  (`GET /activities/{activityId}`) that the activity exists, is Completed, belongs to the employee (owner or
  companion), and covers the line's date (any day from its start to its completion for multi-day work). One
  activity may fill several lines of one report (a meal and a fare from one visit), but not lines of another of
  the employee's reports unless that report was Rejected. Links the line already had are not asked about again.
- **Server to CRM.** `CrmActivityDirectory` calls `GET {Crm:BaseUrl}/activities?employeeId=&dateFrom=&dateTo=&status=`
  with the account's own `crm_employee_id`; it logs only the HTTP status. The browser never calls the CRM.
- **Errors.** 400 when the date is outside the report period; 409 when the CRM no longer knows the
  linked employee ID (relink the account); 503 `crm_not_configured` / `crm_unavailable` as for the lookup.
- **Not used yet.** `distanceKm`, `isOutOfTown` and the customer branch/city are always null in the CRM for
  now; the "claimed" callback to the CRM is not built.

### Checking receipts on the review page

Everyone who reviews a report (signatories, Expense Verifiers, Finance) can compare each expense line with the
scans without switching tabs. **Check receipts side by side** on the **Expense lines** card (phones: **Receipts**,
or **Check receipts** in the ⋮ menu) or a file name in the **Receipts** panel opens a full-screen view
(`features/expenses/components/ReceiptCheckDialog.vue`): every line in R47 order, in full (date, particulars,
amount, category, meals, location, computation; labelled **Invoice / OR**, **VAT** and **Work with** when the line
has them, a **No OR no.** pill when it has no OR; service details, remarks, lowered amounts and Work With warnings;
the line count and total on top), and one receipt at a time
(`ReceiptViewer.vue`) with previous/next, zoom and rotate, document-type and form-code pills, open in a new tab and
download. Selecting a line highlights it and offers **Lower this amount** when the viewer may lower amounts. Pictures
and PDF pages zoom from fit to 5x: pinch (around the fingers), double-tap (on that spot; again to fit), the mouse
wheel, or the − / % / + buttons (over the bottom-left of the receipt on phones and tablets, in the toolbar on
desktop; % fits again); drag pans and stops at the edges, and a swipe (not zoomed) moves to the next receipt. PDF
pages are drawn about 2400 px wide so small print stays sharp zoomed in. Keys: ↑/↓
line, ←/→ receipt. Desktop and sideways phones and tablets show the lines left and the receipt right; upright
phones and tablets show the receipt on top (46 % of the height, ‹ 1 / 3 › over its bottom edge, the file name and
pills under it) and the lines below, with **Return** and **Approve** in a bottom bar. Desktop frames a PDF in the
browser's viewer; phones and tablets cannot (Android shows a blank frame, iOS only page 1), so each page is drawn
as an image with pdf.js (`src/shared/pdfPreview.ts`, page ‹ › for longer PDFs). **Approve**, **Return** and
**Lower this amount** open the review page's own dialogs. Files are fetched once with the session cookie, shown
from blob URLs (the API's `frame-ancestors` header would block a PDF framed from it) and kept for the time the view
is open. Receipts belong to the report, not to a line, so the reviewer picks the
file for each line. The claimant's editor still opens files in a new tab.

### MDMPI.App link (collectors)

Collectors log their field visits, deposits and CWT pick-ups in the MDMPI.App mobile app, which files them under the
collector's MDMPI.App (Firebase) username (`collectorcode` in `mdmpi_app_db`). That username lives only in
Firebase, so it cannot be matched to an ERFWeb account automatically: the System Administrator sets it on New user
and Edit under **MDMPI.App link** (`MdmpiAppCollectorPicker.vue`), stored in `users.mdmpi_app_username` (script
`034`). The list comes from `GET /api/admin/mdmpi-app/collectors` (System Administrator; `CollectionActivityDirectory`
reads the distinct collectors with their latest name and activity date and marks those already linked); a collector
with no activity yet, or a list that cannot load, is typed (the list's load error shows as a hint, not a form
error). Picking a collector fills an empty **Full name** with their MDMPI.App name and, on New user, an empty
**Username** with the same sign-in name; nothing already typed is overwritten. MDMPI.App's database holds no
collector mobile number or email: those are in MDMPI.App's Firebase (Firestore `Users`, project `mdmpi-app`). With
`MdmpiAppFirebase` set, the form then asks `GET /api/admin/mdmpi-app/collectors/{username}/profile`
(`FirebaseUserDirectory`) and fills an empty **Full name**, **Mobile no.** and **Email** from that user's
`FirstName`, `LastName`, `PhoneNumber` and `Email` (exact `Username` match; anything but one match is 404). The lookup
uses the Firestore REST API with a read-only Google service account: `GoogleServiceAccountTokenSource` signs the
OAuth 2.0 JWT-bearer assertion with .NET's own RSA (no Google package) and caches the token. Nothing is stored and
only HTTP status or exception type is logged; a late answer is ignored. When mobile or email stay empty, the
**MDMPI.App username** hint says why: no single Firebase user with that username, the key not set up, Firebase not
reachable, a server older than API 0.19.0, or no value in Firebase.
While the account has no CRM link, picking a collector also types their surname into the CRM search and opens the
list (`CrmEmployeePicker` `suggest`); the admin picks the person to link the CRM. Nothing is linked automatically.

**Set up the Firebase key (once, by the administrator).** In the Google Cloud console for project `mdmpi-app`:
IAM & Admin → Service accounts → Create (e.g. `erfweb-reader`) with only the role **Cloud Datastore Viewer**
(reads Firestore, changes nothing; not the Firebase Admin key) → Keys → Add key → JSON. Save the file on the API
server outside the release folder (e.g. `C:\ERFWeb-Secrets\mdmpi-app-firestore.json`), let only the service's
account and administrators read it, set `MdmpiAppFirebase:CredentialFile` to its path and restart `ERFWeb.Api`.
Never commit the key.
One username links to one account, ignoring case (also a unique index); empty means not a collector. An older SPA that sends no value keeps the link. It is in the
`Admin.UserCreated` / `Admin.UserUpdated` audit rows.

### Field calendar on the review page (CRM and MDMPI.App Collection)

A signatory reviewing another employee's report sees a **Field calendar** card under **Expense lines** (open on
desktop, folded on phones; `features/approvals/components/CrmCalendarCard.vue`). It lists every day of the report
period with the claimant's CRM activities and MDMPI.App Collection activity that day, each marked **CRM** or
**Collection**. A Collection entry is a visit (Field or Deferred, with its outcome: Collected, Follow Up, ...), a bank
deposit or a CWT pick-up / document routing, with its time, client, area, purpose or bank and amount. CRM entries are
ordered by start time: time from and to (Philippine time),
customer, activity type, service no., instrument and serial, Lead or Companion, and who they worked with (ERFWeb
names where linked). Open and Cancelled activities are greyed out; **On this report** marks an activity a line of
this report uses; a day with expense lines but no CRM activity shows a warning. A multi-day activity shows on every
day from its date to the day it ended (Domain `CrmCalendarRules`). The claimant's leave and other activities from the
CRM calendar (VL, SL, Holiday, Convention, MDMPI Office, EnRoute, Others with the employee's own text) show first as
whole-day **Other activity** rows, and a day with VL, SL or Holiday that has expense lines shows "Expense lines on a
leave or holiday day." (`CrmCalendarRules.IsTimeOff`; a notice only, nothing is blocked).

- **Server.** `GET /api/reports/{id}/crm-calendar` (`CrmCalendarController`, `CrmCalendarService`) needs the
  Approver policy (Signatory Level 1 or 2) and view access to the report (`ReportAccessPolicy`); Finance and Expense
  Verifiers get 403. The CRM employee ID comes from the claimant's account, never from the browser. The service calls
  `GET /activities` once per status (Completed, Open, Cancelled) for the whole period, paging by 100, with
  `includeLeave=true` so the CRM adds its `LVEMST` entries (`LVE-` IDs, `workflow` `Leave`). The expense-line
  **From CRM** picker never sends it, and the CRM answers 404 for an `LVE-` ID, so leave can never be claimed.
- **Collection.** When the claimant has an MDMPI.App link, `CollectionActivityDirectory` reads
  `a_tblcollectionengagement`, `a_tblcollectiondeposit` and `a_tblcollectionactivity` (client name and area from
  `a_tblcollectionclient`) in `mdmpi_app_db` through `MdmpiAppDbContext` (read-only, EF Core, lower-case column
  names, only the granted columns mapped). MDMPI.App stores dates as text (`yyyy-MM-ddTHH:mm:ss.ffffff`, Philippine
  time), so the period is a text range served by the (collector, date) indexes and each value is read as +08:00
  (Domain `CollectionCalendarRules`; a row with an unreadable date is skipped and counted in the log).
- **Each source on its own.** The response's `sources` says for CRM and Collection whether it was Shown, NotLinked,
  NotConfigured, Unavailable or (CRM) LinkStale; the card shows a note with **Try again** for a linked source that
  could not be loaded and still lists the other. Linked to neither: the card says so.
- **Limits.** At most 62 days (the CRM's range; a longer period answers 400). Logs carry only the HTTP status or the
  exception type, never usernames or rows.
- **Needs the CRM release with `includeLeave`.** An older CRM ignores the parameter; the card then shows no leave.
- **Not shown yet.** Planned visits without a report, call-center sessions and check-in times are not in the CRM
  activity API. The CRM team plans a calendar endpoint (`/api2/erf/v1/calendar/{employeeId}`); the card can switch
  to it when it exists.
- **No FWMS iframe (decided 2026-11-20).** The FWMS calendar embed page (`#/embed/calendar`) was tried and dropped:
  it needs an FWMS sign-in, which does not reach a frame from the Render site, and it shows the head's department
  viewer instead of the claimant's days. Do not frame FWMS pages in ERFWeb; read CRM data through the server.
  Details: `Document/CRM-API-Integration-Spec.md` section 8.

### Account email domains

The Email field on the user form is a name plus a domain dropdown. The domains are the setting
`Accounts.EmailDomains` (default `marsmandrysdale.com`), edited under **Settings → Account email domains**: type a
domain and press Enter; the first one is the default for new accounts. `EmailDomainRules` trims, lower-cases,
drops a leading `@` and duplicates, and refuses an invalid domain, an empty list or more than 20. Typing a full
address (with `@`) in the name box keeps it as typed, for addresses outside the list; the server accepts any valid
email. No database script: a missing row falls back to the default.

## Scope & rate profiles (plan Phase 2)

Script `007` adds `scope_assignments` (+ `scope_assignment_members`) and `rate_profiles`, `rate_profile_lines`,
`rate_profile_assignments`, and copies the old `approval_routes` and `employee_rates` rows across as bootstrap
records, so existing employees keep their approvers and rates. The old tables are kept but no longer read.

**Scope: who signs for whom.** An assignment gives a signatory (holder) a Level 1 or Level 2 scope over a
department (`Department`), named people (`Individual`), or a department minus named people (`Exclusion`), with an
optional approval limit and effective dates. A Named people assignment may also name a department (**Only for
reports charged to**, script `036`); it then applies only to reports charged to that department. Domain `ScopeRules`
resolves an employee for a report's department on a date: a by-name assignment for that department beats a by-name
assignment without a department, which beats a by-department one; within the winning tier there must be exactly one
holder. A save that
would give anyone two signatories at one level is refused (400 `errors.scope`). Every field of an assignment can
be edited, including the signatory, level, type and department; a changed effective-from date cannot be in the
past, and a new signatory must hold the matching Active signatory role. Reports already filed keep the signatories
they were routed to. `GET /api/scope/coverage` lists every active employee with their resolved Level 1 and
Level 2, or the problem, for the main department (by-name assignments limited to another department do not show there).

**Routing at filing** (Domain `ApprovalRouting`, replaces `approval_routes`). Level 1 comes from scope. A Level 2
step is added when the rules say Level 2 is always required (the default), when the total reaches the Level 2
threshold, when the total exceeds the Level 1 approval limit, or when the claimant is a signatory. A Level 1 who
files their own report goes to their Level 2 alone, and nobody is ever routed to their own report (9.1). The steps
are snapshotted into `approval_steps` (with `signatory_level`) so later scope changes never re-route a filed report
(9.3). Zero matches or an ambiguous match block filing with the reason.

**Reports for other departments** (script `032`, Domain `MultiDepartmentRules`). An account with **Can file reports
for other departments** on (`users.multi_department_enabled`) may charge a report to its main department or one of
its **Other departments** (`users.other_department_ids`, never the main one). The report keeps the choice in
`expense_reports.charged_department_id` (null = main; set on create or update, `departmentId` in the request, 400 for
a department the account may not use). Routing resolves scope for that department; a by-name assignment limited to
that department always counts, and one without a department counts for it only when the Rules page says **The by-name approver, for every report** (`Workflow.MultiDepartmentByName`, default
`DepartmentWins`). Rates follow the main department unless the Rules page picks the report's department
(`Workflow.MultiDepartmentRates`; `my-rates?departmentId=`, the Lodging cap). `my-filing-readiness?departmentId=` lists
the allowed `departments` and previews that route. Filing re-checks the choice: if the switch was turned off or the
department removed, filing is refused with a message to change the department; reports already filed keep their
approvers, department and budget. A verification query to Level 2 falls back to the report's department too.

**Rate profiles.** A profile holds versioned lines per category (Meals per meal: Breakfast, Lunch, Dinner, OTMeal).
A planned change adds a version and closes the open one the day before, so a report always uses the rate in force
on its expense date. **Edit** corrects one version in place (amount, rule, receipt, cap, dates; category and meal
stay) with a required reason, audited as `Rates.LineCorrected`; its dates may not overlap another version. Filed
reports keep their own amounts, and the old values stay in `record_history`. A profile reaches a person by assignment,
ranked Individual > Grade > Department > Company on the expense date (latest start first within a tier). Each
category (and meal) takes its line from the highest-ranked profile that has one in force (Domain `RateRules.ResolveLines`),
so a grade profile with only Lodging leaves the department's Meals profile in charge of meals. A target may hold
several profiles at once (e.g. a grade's Lodging and Meals profiles); a new assignment ends only the open assignment of
the **same profile** for that target. **Check who gets what**
and `GET /api/rates/resolve` (`sources`) name the profile each line came from. **Edit** on an assignment (`PUT /api/rates/assignments/{id}`) corrects
its target or dates in place (the profile stays) with a required reason, audited as `Rates.AssignmentCorrected`;
its period may not overlap another assignment of the same profile for the same target, and it needs `backdateOverride` only when it
changes a day before today. A change that starts before today and replaces what is in force (a new version, a correction, an assignment that ends another of the same profile for the same target) needs `backdateOverride` and a reason; the first rate line for a category/meal and the first assignment for a target may start in the past freely, e.g. to cover claims from before go-live.
`GET /api/lookups/my-rates?date=` gives the line editor the rates in force on that date. A person assigned a
profile gets only that profile's lines; categories it does not define are zero.

**Authority** (Domain `EntitlementAuthority`). Scope at both levels and rates are administration settings: only a
System Administrator changes them. The administrator holds no signatory role, so never sets scope they hold; the
one self-interest guard left is that they cannot name themselves in a rate assignment (9.12). Grade, department
and company targets stay open because the only administrator may share them. Older rows created under the
previous Level 2 / Business Owner rules may still show `isBootstrap`. Finance reads scope and rates
(signatories do not, since 2026-12-09); every change is in the audit trail Finance reviews.

| Endpoint (policy) | Purpose |
| --- | --- |
| `GET /api/scope/assignments` · `GET …/{id}` · `GET /api/scope/coverage?date` (Finance, System Administrator) | Read scope and who covers whom |
| `POST /api/scope/assignments` · `PUT …/{id}` (System Administrator) | Create; edit any field (signatory, level, type, department, members, limit, dates, active) |
| `GET /api/rates/profiles` · `GET …/{id}` · `GET /api/rates/assignments` · `GET /api/rates/resolve?userId&date` (Finance, System Administrator) | Read profiles, versions, assignments, what applies to a person on a date |
| `POST/PUT /api/rates/profiles` · `POST …/{id}/lines` · `PUT …/{id}/lines/{lineId}` · `POST /api/rates/assignments` · `POST …/{id}/end` (System Administrator) | Maintain profiles, add or correct rate versions, assign and end |
| `GET /api/lookups/departments` (any signed-in user) | Department picker |

Change notifications to affected employees (9.14) go through `IEntitlementChangeNotifier`, which still only logs:
the scope/rate change email is not built yet.

## Approvals & Finance receipts (plan Phase 5)

Script `008` adds the line-adjustment columns to `expense_lines` (`original_amount`, `original_total_amount`,
`adjusted_by_user_id`, `adjusted_at`, `adjustment_reason`) and the clearance and follow-up columns to
`finance_tracking`. New status text needs no schema change: reports can be `Rejected`; steps can be `Rejected`
or `Overridden`.

**Approver actions** (Domain `ApprovalWorkflow`, one serializable transaction with the audit row):

- **Approve**: the current step only; steps go in order, so acting out of turn or twice is 409. The last
  approval approves the report and opens its Finance tracking row.
- **Return** (reason required): the report goes back to the employee; later steps are superseded and approval
  restarts from the first approver when it is re-filed.
- **Reject** (reason required): final. The report cannot be re-filed or reopened.
- **Override** (Level 2 only, reason required): approves past a pending Level 1, which is marked `Overridden`.
- **Lower a line** (`PUT /api/approvals/{id}/lines/{lineId}`): only the current Level 1, only before the first
  approval, only downwards, with a reason. The filed amount is kept and shown to everyone. Amounts lock after
  the first approval. The **Lower this amount** dialog offers common reasons as chips (Paid by Work With, Above the
  allowed rate, No receipt or the receipt does not match, Not a company expense, Already claimed on another line or
  report, Wrong amount entered); a pick fills the reason, which stays editable. On a line someone else paid for as
  Work With, **Paid by Work With** names them, the meal and their report (`AdjustLineDialog.vue`, frontend only).

Nobody acts on their own report (9.1). Each action sends the report's `rowVersion` (a line adjustment sends the
line's), so a stale screen gets 409 and reloads. The employee can reopen a filed report only until an approver
acts; after that they ask the approver to return it.

**Finance receipt queue** (Domain `FinanceRules`): `Pending` → `ReceiptsIncomplete` (remarks name what is
missing) → `ReceiptsReceived` (one-time, never reverted) → `ClearedForPayment` (final). Follow-ups are allowed
while receipts are outstanding and are counted. Finance never processes its own report (403), and out-of-order
steps are 409. A fully approved report shows its credit day (see Finance credit schedule); reports filed late
under the old cutoff rule still show **Late**.

| Endpoint (policy) | Purpose |
| --- | --- |
| `GET /api/approvals?view=Pending\|Acted&search&page` (Level 1, Level 2) | Approver inbox: my turn, waiting for an earlier step, or already acted |
| `POST /api/approvals/{id}/approve` · `/return` · `/reject` · `/override` (Level 1, Level 2; service decides) | Body `{ note, rowVersion }` |
| `PUT /api/approvals/{id}/lines/{lineId}` (current Level 1) | Body `{ amount, reason, rowVersion }` |
| `GET /api/finance/queue?status&openOnly&search&page` (Finance) | Approved reports awaiting receipts or clearance |
| `POST /api/finance/{id}/receipts` · `/clear` · `/follow-up` (Finance) | Record receipts `{ status, remarks, rowVersion }`, clear `{ remarks, rowVersion }`, follow up `{ message }` |
| `GET /api/approvals/export?view&search` (Level 1, Level 2) | The whole inbox view as CSV |
| `GET /api/finance/queue/export?status&openOnly&search` (Finance) | The queue for the same filters as CSV |
| `GET /api/finance/credit-schedule` · `PUT /api/finance/credit-schedule` (Finance) | The credit schedule with the next 6 weeks; `PUT` body is the whole schedule (field errors keyed `creditWeekday`, `cutoffWeekday`, `cutoffTime`, `overrides[i].creditDate` …) |
| `GET /api/lookups/credit-schedule?weeks` (any signed-in user) | The regular week in words and the next weeks (default 8, at most 12) whose approval cutoff is ahead |
| `GET /api/finance/aging` · `GET /api/finance/aging/export?format=Csv\|Pdf` (Finance) | Open reports by days since final approval (0-7, 8-15, 16-30, 31-60, over 60) |
| `GET /api/summaries/expenses?from&to&scope=Mine\|Approvals\|All&departmentId&approvedOnly` · `/expenses/export?…&format=Csv\|Pdf` (any user; scope checked) | Expense summary by expense date: Mine for everyone, Approvals for signatories, All for Finance. CSV is one row per line; PDF has employee totals by category, then the lines. Exports are capped at 10,000 rows and audited as `ExportGenerated` |
| `GET /api/summaries/meals?from&to&departmentId&approvedOnly` · `/meals/export?…` (Finance) | Daily meal claims: per day, the employees with an active Meals line on a filed or approved report and which meals (meal items; "OT Meal" and "OTMeal" both count as OT meal; a line with no or an unknown meal type is Other). Department is the one saved on the report at filing, else the employee's current one. CSV is one row per employee per day, Yes/No per meal, capped at 10,000 lines and audited as `ExportGenerated` |
| `GET /api/summaries/budgets?year&approvedOnly` · `/budgets/export?year&approvedOnly` (Finance, Level 1, Level 2; 403 otherwise) | Cost center budgets for a calendar year: budget, used, remaining, % used, and spending per employee and category. Finance sees every active cost center, a signatory those of the departments a Department or Exclusion scope assignment of theirs covers today. CSV is one row per cost center, audited as `ExportGenerated` |

`GET /api/reports/{id}` now also returns `review` (what the viewer may do as an approver, from the same rules)
and `finance` (receipt status). SPA screens: **Approvals** (`/approvals`) and the review page (`/review/{id}`)
for signatories, **Finance queue** (`/finance`) for Finance. The R47 PDF opened from a review also shows
**Approve** when the viewer may approve (`review.canApprove`). For Finance (not on their own report) the review
page's **Finance** card has the queue's **Follow up**, **Receipts** and **Clear for payment** buttons
(`FinanceQueueActions`, shared with the queue; the card finds the queue row by the reference no.). Workflow notifications go through
`IApprovalNotifier.NotifyWorkflowEventAsync`, which logs every event and sends the SMS and email described below.

## Verification & queries (plan Phase 6, Flow 6)

Script `009` adds `verification_requests` (row history through `fn_record_history`, one unresolved request per
line by a partial unique index). The optional `010` seeds a test Expense Verifier, `verifier1`, for walkthroughs.

**Flow** (Domain `VerificationRules`, each step one serializable transaction with its audit row):

1. **Finance raises** a request on one line of an **approved** report that is not yet cleared (9.18), with the
   reason. The report stays in the Finance queue marked *Under verification*; receipts can still be recorded,
   but **clearing for payment is refused (409)** while any request is unresolved.
2. **An Expense Verifier picks it up** from the pool. Nobody verifies their own report, one they approved, or
   one they raised (9.16); those requests are left out of their pool and refused (403).
3. **The verifier records a finding**, once (9.17): *Verified* (closes the request), *Verified with note*
   (closes it; note required), or *Not verified* (note required; goes back to Finance). The verifier never
   changes amounts, approves, or rejects.
4. **Finance queries Level 2** on a Not verified finding. The query goes to the Level 2 who approved the report,
   or, for a route without a Level 2 step, to whoever holds Level 2 scope over the employee today.
5. **Level 2 decides** (9.4, Finance never rejects on merit): *let it through* (Finance carries on), *return*
   (reason required; the report goes back to the employee, leaves the Finance queue, and approval restarts on
   re-filing), or *reject* (reason required; final). Returning or rejecting closes the report's other requests.

**Visibility.** A verifier sees a report only while it has a request in the open pool or one they picked up. A
Level 2 sees reports they were queried about. The claimant sees which line is under verification, its status,
the finding, and Level 2's decision, but not Finance's reason, the verifier's notes, or the query (open decision
9c, defaulted to not showing findings to the claimant until it is decided).

**Notifications (SMS and email).** Each step texts and emails only the people it names, never the person who acted:

| Step | Who hears | Message |
| --- | --- | --- |
| Finance raises | Claimant; every active Expense Verifier except one who approved the report | Which line is to be verified; clearance is paused |
| Pick up | Nobody | — |
| Finding | Requester (Finance, or the final approver for an automatic request), claimant and every active Finance user | Verifier, the line (category, particulars, date, amount), the finding, the next step when not verified, and the verifier's remarks (`VerificationTexts`) |
| Finance queries | The Level 2 Signatory queried | Finance's query note |
| Level 2 decides | Claimant, Finance requester, verifier | Let through, or returned / rejected with Level 2's reason |

Messages read "`<ref>` of `<employee>`: `<what happened>`". The SMS is shortened to fit 320 characters and ends
"See ERFWeb."; Finance's reason and the verifier's note are never in a message. Each recipient gets their own SMS
(key `{event}:{requestId}:{userId}` in `sms_deliveries`); one email with the R47 attached goes to all of them (key
`{event}:{requestId}` in `email_deliveries`), so each step notifies once. Both run after the step commits and never
fail it.

| Endpoint (policy) | Purpose |
| --- | --- |
| `POST /api/verifications` (Finance) | Raise `{ reportId, lineId, reason }` |
| `GET /api/verifications?view=Open\|Mine\|Done` (Expense Verifier) | The pool, my requests in progress, my findings |
| `POST /api/verifications/{id}/pick-up` · `/finding` (Expense Verifier) | `{ rowVersion }` · `{ finding, note, rowVersion }` |
| `POST /api/verifications/{id}/query` (Finance) | Refer a Not verified finding to Level 2 `{ note, rowVersion }` |
| `GET /api/verifications/queries?view=Pending\|Decided` · `POST /api/verifications/{id}/decision` (signatories; service checks it is addressed to you) | Level 2's queries; decide `{ disposition: Resume\|Return\|Reject, note, rowVersion }` |

Every action returns the report detail, which now carries `verification` (the requests with what the viewer may
do) and `finance.underVerification`; Finance queue rows carry `openVerifications` and `needsQuery`. SPA:
**Verifications** (`/verifications`) for Expense Verifiers, a **Queries** tab in Approvals for Level 2, and a
Verification card on the review and report pages (a step bar, the request as a thread of who did what, and a footer saying whose turn it is). Events are written as `VerificationRequested`,
`VerificationPickedUp`, `VerificationFound`, `QueryRaised`, and `QueryDecided`.

## Delegation, signatures, summaries and exports (plan Phase 7)

**Approval delegation** (script `013`): a signatory names a delegate of the same level or higher for a date range
(at most 90 days); while it is in force the delegate approves in their place, and the step reads "by Delegate on
behalf of Signatory". A Level 2 may assign a delegate for an absent Level 1 they are over (the scope Level 2 of that
Level 1's account, or routed after them on a pending report). Only approving is delegated; scope, rates and
entitlement never are. A delegate never fills a second step on a report they already approve.

| Endpoint (Level 1, Level 2) | Purpose |
| --- | --- |
| `GET /api/delegations` | Delegations I gave, received, or assigned for a Level 1 |
| `GET /api/delegations/options` | Who can stand in, and the Level 1s I may assign for |
| `POST /api/delegations` · `POST /api/delegations/{id}/cancel` | Create or cancel one |

SPA: **Delegations** (`/delegations`).

**Approver signatures on the R47:** the R47 prints each routed approver's signature on file once their step is
approved (ENDORSED BY for Level 1, APPROVED BY for Level 2); a delegated step prints the delegate's name and
signature, never the absent signatory's. The System Administrator loads signatures in the user console, with a
preview, and can remove one there (**Remove signature**, confirmed first; not on their own account; audited as
`Admin.SignatureDeleted`). Signatures are read when the R47 is printed, so removing one also removes it from that
person's earlier reports and approvals.

**Signature approval (script `024`):** an image the System Administrator loads starts as *Waiting for Finance*
(`users.signature_uploaded_at` set, `signature_approved_at` empty) and prints on the R47 only after Finance approves
it on **Signatures** (`/signatures`, Finance only). Rejecting removes the image. A replaced image starts over, and
nobody reviews their own (Domain `SignatureApprovalRules`). The user console shows the status (*Not on file*,
*Waiting for Finance*, *Approved* by whom and when). Until an image is approved, that person's places on the R47
print their electronic status instead.

**Summaries and exports:** the endpoints are listed under Approvals & Finance above (expense summary as CSV/PDF,
approval inbox and Finance queue CSV, Finance aging). SPA: **Summary** page and export buttons on the Approvals and
Finance pages. No database script.

**Cost center budgets** (script `022`): a cost center is one department's spending code (department required, one
active cost center per department) with one overall budget per calendar year, kept in `cost_center_budgets`. It is
for monitoring only; going over never blocks filing or approval, and nothing about it prints on the R47. **Used** is
every active expense line dated in the year on a report that is For Approval or Approved (or Approved only, with the
switch), counted against the department in `expense_reports.department_id`. Filing (and re-filing) sets that column
to the employee's department, so moving an employee later never moves their past spending; the cost center is looked
up from it, so a budget set after filing still counts the report. Script `022` fills it in for reports filed before
it. The administrator sets the current year's budget in the cost center dialog on **Master data → Cost centers**
(a new budget each year); earlier years' budgets are never changed there and show read-only in the list's **Earlier
budgets** column. SPA: **Budgets** (`/summaries/budgets`,
under Work queues) for signatories and Finance, with a year picker (this year and the four before) and a row per
cost center that opens to its employees. The per-user `users.cost_center_id` is no longer
edited in the user console; the column stays and is sent back unchanged.
To try it with a sample, `Database/maintenance/sample_cost_center_ims.sql` (after `022`) adds cost center `CC-IMS`
for the IMS department with a 2026 budget of 500,000.00 (edit the year and amount at its top):

```
psql -d erms_db -f Database/maintenance/sample_cost_center_ims.sql
```

**Health and theme:** `GET /api/health` (anonymous) returns
`{ status, service, version, database, schemaVersion, requiredSchemaVersion }`: 200 when the database answers within 5
seconds and has every script this build needs; otherwise 503 `degraded` with `database` `unreachable` or
`schema_outdated` (`schemaVersion` is the highest script recorded in `schema_versions`, `requiredSchemaVersion` the one
the build needs). `version` is `Version` in `Directory.Build.props` plus the build commit (e.g. `0.1.0+edadad9`). Used by monitoring, deploy smoke tests and the dev proxy; the SPA has a
light / dark / system theme switch.

## Notification SMS (Lasius gateway)

Script `011` adds `sms_deliveries`; `012` links each row to its report (`report_id`). `POST /api/sms` (Level 1,
Level 2, Finance, Expense Verifier) takes `{ contactId, message, idempotencyKey?, reportId? }`: `contactId` is the
recipient's `users.id`, and the server texts the Philippine mobile numbers in that user's `mobile_no` (several may
be separated by `,` `;` or `/`). With `reportId`, `contactId` must be the report's claimant, and the report's
Level 1 and Level 2 signatories on the current approval cycle are texted in the same message. Whoever has a
mobile number receives it, and a shared number is texted once. The client never supplies a phone number. The API
posts `{ sender, recipients, message, application }` to Lasius, with `sender` set to the signed-in user's full
name and the API key in a request header. The Finance queue's **Follow up** sends this SMS with the report, then
counts the follow-up.

**Filing SMS:** when an employee files (or re-files after a return) a report, `SmsApprovalNotifier` sends one SMS
to the employee and the report's Level 1 and Level 2 signatories ("ERF-2026-000001 was filed by … and is waiting
for approval in ERFWeb."). It runs after the filing commits and never fails a filing; the key
`filed:{reportId}:{cycle}` texts once per approval cycle.

**Approval SMS:** each approval step, the final approval and a return send the same three people one SMS, sent as
the approver: "… was approved by X and is now waiting for Y's approval", "… was fully approved by X. Please submit
the original receipts to Finance.", or "… was returned by X: "note". Please update and re-file it in ERFWeb." (a long
note is shortened to fit). The key `{event}:{reportId}:{cycle}:{step}` texts once per decision. Reject, override,
line adjustments and Finance steps send no SMS (a rejection is emailed; see Report email). Verification steps text
their own recipients; see **Verification & queries**. The final approval also texts each active Finance user who is
not the claimant, the approver or a signatory ("… Fully approved by X. It is now in the Finance queue, waiting for
the original receipts."), key `ReportApproved:finance:{reportId}:{cycle}:{userId}`.

Configure the gitignored `appsettings.json` (template in `appsettings.Example.json`):

```json
"Lasius": { "Url": "https://…", "ApiKey": "…", "ApiKeyHeaderName": "X-API-Key", "Application": "ERMS", "TimeoutSeconds": 30 }
```

Without `Url` and `ApiKey` the API still starts and the endpoint answers 503 `sms_not_configured`.

| Outcome | HTTP | `code` |
| --- | --- | --- |
| Sent (or a retry of one already sent: `replayed: true`) | 200 `{ status, recipientCount, replayed }` | — |
| Invalid request | 400 | `validation_failed` (with `errors`) |
| User not found or inactive / report not found | 404 | `sms_user_not_found` / `sms_report_not_found` |
| No one to text has a mobile number | 422 | `sms_no_text_group` |
| SMS not configured | 503 | `sms_not_configured` |
| Lasius refused the message | 502 | `sms_gateway_failed` (may be retried with the same key) |
| Lasius did not answer | 502 | `sms_gateway_unconfirmed` (never resent under the same key) |
| Same key still sending / key reused for another message | 409 | `sms_in_progress` / `sms_idempotency_key_reused` |

Duplicate protection: a retry with the same `idempotencyKey` never texts twice. The key is claimed in
`sms_deliveries` (unique per sender) before Lasius is called. Without a key, the same message to the same user
from the same sender within a 10-minute window is treated as a retry. Once the call to Lasius starts, it
finishes even if the browser leaves the page. The message text, phone numbers, and API key are never logged,
stored, or returned. `workflow_audit` records `SmsSent`, `SmsFailed`, or `SmsUnconfirmed` with counts only.

## Report email (R47 over SMTP)

Script `014` adds `email_deliveries`, the report's email sent status. `POST /api/reports/{id}/email` takes
`{ idempotencyKey? }` and emails the R47 PDF of a filed report to its claimant, its Level 1 and Level 2 signatories
on the current approval cycle, and the sender: anyone who may view the report may send it, and the server picks
the addresses from `users.email` (a shared mailbox gets one copy). `GET /api/reports/{id}/email` lists the latest
20 emails about the report (kind, status, recipient count, sent by, times). The R47 PDF page has an **Email** button
and shows the last email.

**Workflow email:** `EmailApprovalNotifier` wraps the SMS notifier, so the employee hears at every stop. Filing,
re-filing, each approval step, the final approval, a return and a rejection email the employee and the Level 1 and
Level 2 signatories, with the R47 rendered after the event attached and the approver's remarks quoted. Keys
`filed:{reportId}:{cycle}` and `{event}:{reportId}:{cycle}:{step}` email once per event. It runs after the
workflow commits and never fails it. Override, line adjustments and Finance steps send no email. Verification
steps email their own recipients; see **Verification & queries**. The final approval also emails the active Finance
users (subject `<ref> fully approved - for Finance`, key `ReportApproved:finance:{reportId}:{cycle}`), leaving out
any who are the claimant, the approver or a signatory. Reports approved before that can be sent to Finance as one summary
from **Rules → Notifications and sign-in → Notify Finance of approved reports** (see the 2026-12-16 change log).
A report marked **VISMIN report** in Report details also, on final approval, texts and emails the people its employee
picked under **Send the R47 copy to**, while **Rules → Notifications and sign-in → VISMIN copy** is on and lists that
employee (subject `<ref> fully approved - VISMIN copy`, key
`ReportApproved:vismin:{reportId}:{cycle}`, R47 attached, no report link), leaving out the claimant, the approver
and the signatories; it is a copy only and changes no routing (see the 2026-12-22 change log).

Configure the gitignored `appsettings.json` (template in `appsettings.Example.json`); `Security` is `Auto`,
`None`, `StartTls` or `SslOnConnect`, and `Username` may be empty for a relay that needs no login:

```json
"Smtp": { "Host": "…", "Port": 587, "Security": "StartTls", "Username": "…", "Password": "…", "FromAddress": "erfweb@…", "FromName": "ERFWeb", "TimeoutSeconds": 30, "AppUrl": "https://ersystemthreepointzero.onrender.com" }
```

Without `Host` and `FromAddress` the API still starts, the endpoint answers 503 `email_not_configured`, and
workflow emails are skipped (logged).

**Report link:** with `AppUrl` set (absolute `https`, no query; `http` only for a localhost test), every report
email, workflow, verification, SLA reminder and manual alike, ends with "Open the report in ERFWeb:" and
`<AppUrl>/open/{reportId}` (Domain `ReportLinkRules.OpenUrl`). Empty or unusable, the email says "Sign in to
ERFWeb" as before. The SPA page `/open/:id` (`ReportOpenView.vue`) needs a sign-in (the login page returns to the
link), loads the report and sends the employee who filed it to `/reports/{id}` and a signatory to `/review/{id}`
(Finance and Expense Verifiers with their queue as the breadcrumb); a report the reader may not see shows that
page's own message. The link carries only the report's ID; access is checked by the API as always.

**From:** every email is from the configured mailbox (`FromName` <`FromAddress`>), which must be the account
`Username` logs in as, or one it may send as. The body names who sent or acted.

| Outcome | HTTP | `code` |
| --- | --- | --- |
| Sent (or a retry of one already sent: `replayed: true`) | 200 `{ status, recipientCount, replayed }` | — |
| Invalid key | 400 | `validation_failed` (with `errors`) |
| Not allowed to view the report | 403 | — |
| Report not found | 404 | `email_report_not_found` |
| Draft not filed yet / no one has an email address | 422 | `email_report_not_filed` / `email_no_recipients` |
| Email not configured | 503 | `email_not_configured` |
| Mail server refused (or connect/login failed) | 502 | `email_gateway_failed` (may be retried with the same key) |
| Mail server did not confirm | 502 | `email_gateway_unconfirmed` (never resent under the same key) |
| Same key still sending / key reused for another email | 409 | `email_in_progress` / `email_idempotency_key_reused` |

Same duplicate protection as SMS: the key is claimed in `email_deliveries` (unique per sender) before SMTP is
called; without a key, a second send of the same report within 10 minutes is a retry. Addresses, subject, body
and the PDF are never logged or stored. `workflow_audit` records `EmailSent`, `EmailFailed` or `EmailUnconfirmed`
with the kind and counts only.

## SLA reminders (plan Phase 8.4)

A background job inside the API service sends approval reminders once a working day (Monday to Friday) at
`Reminders:RunAt` in the business time zone (`ReferenceNumber:UtcOffsetHours`). It is off unless
`Reminders:Enabled` is `true`, so a developer PC pointed at a shared database never sends any:

```json
"Reminders": { "Enabled": true, "RunAt": "08:00" }
```

The timing is the System Administrator's **Settings** (Domain `ApprovalReminderRules`, no holiday calendar):

* A step's clock starts when it becomes the approver's turn (the filing, or the previous step's approval) and
  counts working days.
* After **SLA days** for its level (`Workflow.SlaDaysLevel1` / `SlaDaysLevel2`, default 3) the approver is
  reminded, then every 2 working days until they act. Their delegate, when one is in force, gets it too. An SLA
  of 0 turns reminders off for that level.
* A Level 1 step still waiting **Escalation after days** (`Workflow.EscalationAfterDays`, default 3) past its SLA
  is reported once to the report's Level 2, who can follow up, override, or assign a delegate.
* Each reminder goes by email (R47 attached) and SMS to the people it is for only, never the claimant.

Each reminder is claimed once in `reminder_deliveries` (unique per report, step, reminder number, channel and
audience: `Approver` or `Level2`) before it is sent, so a restart or a second run that day sends nothing twice.
A reminder the gateway refused (`Failed`) is retried on the next run while it is still the current one; one with
no answer (`Unconfirmed`) is not. Nobody with an address or number on file: `Skipped` with `failure_code`
`NoContact`. A channel whose `Smtp` or `Lasius` section is missing is left alone until it is configured. A service
started after `RunAt` on a working day runs at once. `workflow_audit` records `ReminderSent`, `ReminderFailed` or
`ReminderUnconfirmed` with counts only; the log has one line per run (`SLA reminder run: …`). No new script: the
table is in `001`.

**Did today's run go through?** Every run, even one with nothing due, is recorded in `workflow_audit` as
`ReminderRun` (detail: `stepsWaiting`, `sent`, `failed`, `skipped`) or `ReminderRunFailed` (detail: the exception
type only). The **SLA reminders** card on the System Administrator's **Rules** page (`/admin/settings`,
`GET /api/admin/reminders/status`) shows whether the server runs reminders (`Reminders:Enabled` and a valid
`RunAt`), the run time and next run, whether email (`Smtp`) and SMS (`Lasius`) are set up, and the last run's time
and result. "No run recorded yet" until the first run after this was deployed.

## Contact IMS (concerns)

Users reach IMS from inside ERS. **Help → Contact IMS** opens a form (category, subject, message, optionally one of
their own reports); the page they came from and the ERS version are sent along. Script `033` must be applied first.

**Screenshots:** **Report a problem** (message icon in the header on every signed-in page while Contact IMS is on)
captures the visible part of the page (`features/support/screenshots.ts`, `html-to-image`; pop-ups and
`data-no-capture` elements are left out; videos, PDF previews and images from other sites may come out blank) and opens
the same form with it attached. In the form the user can also **Add image** or paste (Ctrl+V), up to 3 in all; each is
shrunk in the browser to a JPEG at most 1600 px wide. They are sent with the concern as `multipart/form-data`, checked
by Domain `SupportScreenshotRules` (PNG, JPEG or WebP by their bytes, ≤2 MB each, ≤3) and go **only as attachments of the
recipients' email**: they are never stored, so recipients with SMS only do not see them (the SMS says "N screenshots by
email"), and a failed email loses them while the concern itself is kept. The Rules card warns when no recipient has
Email. The form is one shared component in the layout (`ContactImsHost`, `useContactIms`), opened from the header, the
Help page and the Concerns page.

**Setting it up (System Administrator):** **Rules → Notifications and sign-in → Contact IMS (concerns)**, stored as
one JSON row `Support.ConcernRouting` in `app_settings` (Domain `SupportConcernRouting`, validated by
`SupportConcernRoutingRules`, audited `SettingsChanged`). Off by default.

- **Recipients:** up to 10 accounts, each with **SMS**, **Email** (at least one) and **Categories** (none = all:
  Sign-in or account, Error or problem, Rates and rules, Report stuck, Other). Numbers and addresses come from the
  account (`users.mobile_no`, `users.email`); the card warns when one is missing. Switching on needs a recipient.
- **Tell the sender IMS received it** (on by default): an SMS and email confirmation with the reference.
- **Concerns per user in 24 hours** (1 to 20, default 5): past it the form asks the user to call.
- **IMS office phone and hours:** shown on the form, the Help page and the sign-in page while Contact IMS is on.

**Flow:** the concern is saved with a reference `SUP-<year>-<id>` (Domain `SupportConcernRules`), then sent by SMS and
email to the recipients of its category, as the SLA reminders send (gateways directly, sender `ERFWeb`, `Smtp:AppUrl`
gives the email a link to `/concerns?id=<id>`). Each message is claimed once per (concern, event, channel, audience) in
`support_concern_deliveries`, so a retried request never sends twice; a gateway not set up or down never fails the
request, and the concern stays on the Concerns page. Logs and `workflow_audit` (`Support.*` events) hold ids and
counts only, never the text, numbers or addresses. Test mode (`App:Mode` `Test`) sends everything to `App:TestRecipient`.

**Concerns page** (`/concerns`, in the Help group of the navigation while Contact IMS is on or for those who answer):
everyone sees **My concerns**; recipients see **Open** (oldest first) and **Closed** for their categories, and the System
Administrator sees all of them but only views them (no reply or close) unless also a recipient. A concern opens as a conversation: the sender and IMS write in the same box and the other side
gets each reply by SMS and email; IMS closes it (optionally with a closing note sent to the sender). Who may answer is
read from the Rules page on every request, so removing a recipient takes their access away at once.

**Recorded in FWMS:** with `FwmsTtp` set (script `037`), closing a concern also sends it to FWMS, which records it as
an IMS Internal Support TTP (`FwmsTtpSender`, after the close is saved; a failed call never fails the close). It sends
the reference, the closer's CRM employee ID (`engineerId`) and the sender's (`requesterId`), the category, `<subject> -
<message>` (at most 8000 characters), the closing note (`actionTaken`) and the sent and closed times in Philippine
time; never screenshots, replies, numbers or emails (Domain `FwmsTtpRules`). When either person has no
`crm_employee_id` nothing is sent and the row is Skipped. The row in `support_concern_deliveries` is `closed` /
`FWMS` / `Recipients` with the HTTP status in `failure_code`; `FwmsTtpRetryJob` sends Failed rows again once an hour
for three days after the close when FWMS gave no answer, 401 or 5xx (FWMS answers a repeated reference with the same
TTP no.); 400 and 422 (`ENGINEER_NOT_IMS`, `REQUESTER_NOT_FOUND`) stay Failed. On 200 the TTP no. is saved in
`support_concerns.fwms_ttp_no` and IMS sees **FWMS: Recorded as TTP #…** on the concern and **Recorded in FWMS** under
Messages sent. Audit `Support.DeliverySent` / `Support.DeliveryFailed` with ids and the HTTP status only.

**Record in FWMS:** a closed concern without a TTP no. shows **Record in FWMS** while `FwmsTtp` is set, only to the IMS
user who closed it and only when their account has a CRM link (FWMS records the closer as the IMS engineer; anyone
else gets 403). It sends
the concern now (reusing its FWMS row or making one), also after 400/422 or a Skipped send, since the person fixed the
cause first (for example the CRM link on the user form), and for concerns closed before `FwmsTtp` was set. When FWMS
does not record it, the dialog says why (Domain `FwmsTtpRules.RefusalMessage`): 409 for not an IMS engineer, sender
not found, a field or no CRM link; 503 for no answer, 5xx or a wrong key. Audited `Support.FwmsTtpRequested`.

| Endpoint | Who | Purpose |
|---|---|---|
| `GET /api/support/contact` | anyone (sign-in page) | Office phone and hours; empty while Contact IMS is off |
| `GET /api/support/options` | signed in | On/off, office line, whether the caller answers concerns, daily limit and how many sent |
| `POST /api/support/concerns` | signed in | Send a concern: JSON, or `multipart/form-data` with up to 3 `screenshots` (emailed, not stored) (503 `support_disabled` while off, 400 past the daily limit or on a bad screenshot) |
| `GET /api/support/concerns?view=Mine\|Open\|Closed` | signed in; Open/Closed for recipients and the System Administrator (view only) | List, paged |
| `GET /api/support/concerns/{id}` | the sender, or who answers its category | The concern with its replies (and, for IMS, the messages sent) |
| `POST /api/support/concerns/{id}/replies` | the sender, or who answers | Add to the thread; 409 once closed |
| `POST /api/support/concerns/{id}/close` | who answers | Close with an optional note (then sent to FWMS when `FwmsTtp` is set); 409 when already closed |
| `POST /api/support/concerns/{id}/fwms-ttp` | who closed it | **Record in FWMS**: send a closed concern without a TTP no. now; 409 while open, already recorded or refused (with the reason), 503 when `FwmsTtp` is not set (`fwms_not_configured`) or FWMS does not answer (`fwms_unavailable`) |

## Deleting setup entries

The System Administrator can delete Scope, Rates and Master data entries in any `App:Mode` (Production
included). Prefer deactivating or ending an entry; delete one created by mistake. `DELETE
/api/admin/entries/{kind}/{id}` (`AdminEntriesController`, `Infrastructure/Administration/AdminEntryService.cs`),
SystemAdministrator only, one transaction and one `Admin.EntryDeleted` audit row (`kind` and `id` only); audit rows
are never deleted. The SPA shows a red **Delete** (`shared/ui/AppAdminDeleteButton.vue`) that asks for `DELETE`
to be typed.

| Kind | Goes with it | Refused (409) while |
| --- | --- | --- |
| `scope-assignments` | its named people | – |
| `rate-profiles` | its lines and assignments | – |
| `rate-profile-lines`, `rate-assignments` | – | – |
| `departments` | its scope and rate assignments and R47 signatory row; users (main and Other departments) and cost centers lose the link | an expense report has it as `department_id` or `charged_department_id` (drafts too) |
| `cost-centers` | its budgets; users lose the link | – |
| `currencies` (id = code) | – | it is the default, or a rate line uses it |
| `sites` | – | – |
| `fare-modes` | – | a fare leg uses it |
| `job-grades` | Grade rate assignments for it; users lose the grade | – |
| `document-types` | – | it is built in, or an uploaded file has it |

Any other foreign key still pointing at the entry is answered 409 as well. Reports keep everything they hold
(user's decision 2026-12-21): deactivate such an entry instead.

## Test mode (test-only deletes)

For cleaning up records made while testing. Two switches, both off by default:

- **API:** `"App": { "Mode": "Test" }` in the server's `appsettings.json`. Without it, or with `Production`,
  `DELETE /api/test-data/...` answers 403 and nothing can be deleted. In `Test` mode every SMS and email goes to
  the account named by `"TestRecipient": "<username>"` in the same section (its mobile number and email, message
  marked `[TEST]`); without it, or when that account has no number or email, nothing is sent at all.
- **SPA:** `VITE_APP_MODE=test` at build time. Without it the Delete buttons and the TEST chip are not shown.

`DELETE /api/test-data/{kind}/{id}` is for the System Administrator only (`TestDataController`,
`Infrastructure/Testing/TestDataService.cs`). Kinds: `reports` (GUID), `expense-lines`, `cash-advances`,
`attachments`, `verifications`, `users`, `cost-center-budgets` (`{costCenterId}-{year}`), `delegations`,
`audit-entries`, `role-grants` (`{userId}-{role}`, e.g.
`17-Finance`; on your own account only a revoked grant). Each delete runs in one transaction and writes a
`TestData.Deleted` audit row (`kind` and `id` only).

- A **report** goes with everything under it, the same tables as `Database/maintenance/reset_reports.sql`,
  including its `workflow_audit` rows (`SET LOCAL erfweb.allow_audit_purge = 'on'` for that transaction only).
  Its reference number is not reused. `record_history` rows stay.
- A **user** goes with their roles, rates, routes, scope assignments they hold or are named on, rate assignments,
  delegations and SMS/email delivery rows. A user who still has reports, or who acted on someone else's report or
  granted a role, is refused (409): delete those reports first. You cannot delete your own account.
- A **delegation** goes after the approval steps signed under it lose the link. Scope, Rates and Master data
  entries are deleted in any mode (see **Deleting setup entries**).

The SPA shows the button on Master data rows, the user page header, rate profiles (list, header, lines,
assignments), scope assignments, delegations, cost center budgets, Audit log entries and the report editor and
review headers, and role grants on the user page. An audit entry is removed on its own (the same purge opt-in as a report); the `TestData.Deleted`
row that records it stays. Expense
lines, cash advances, attachments and verifications have no button of their own: they go with their report (the
API kinds are there for direct calls).

**Never set `App:Mode` to `Test` on a server whose data must stay.** On the shared `erms_db` it deletes real rows.

## Deployment guide

Step-by-step instructions for putting a change live. Read **How it is set up** once; after that, find your kind
of change in **Which steps do I follow?** and do only those steps.

### How it is set up

| Part | Where it runs | How it is updated |
| --- | --- | --- |
| **Frontend** (Vue SPA) | Render static site **https://erf.mdmpi.com.ph** (custom domain; the old **https://ersystemthreepointzero.onrender.com** still works until phase 4 of [Move the frontend to a mdmpi.com.ph address](#move-the-frontend-to-a-mdmpicomph-address-fixes-sign-in-on-iphone)) | Render builds it from the `master` branch of GitHub |
| **Backend** (ERFWeb API) | Windows server, folder `C:\inetpub\wwwroot\erf_web-app`, Windows Service **ERFWeb.Api** | `Publish-ErfWeb.cmd` on your PC, then `Deploy-ErfWeb.cmd` on the server |
| **Public API address** | nginx at **https://sr.mdmpi.com.ph/erf** → the service at `http://192.168.4.206:5080/5081` | nginx forwards `/erf/*` to the API's `/api/*`, so the health check is `/erf/health` |
| **Database** | PostgreSQL `erms_db` | SQL scripts in `ERFWeb/Database/`, run by hand |
| **Server settings** | `C:\inetpub\wwwroot\erf_web-app\appsettings.json` on the server only | Edited by hand on the server; never in git, never in a release |

The backend and the frontend are deployed separately, and Render deploys as soon as `master` changes. Always put
the **backend live first**, so the new screens never call an API that does not exist yet.

### Which steps do I follow?

| What you changed | Steps |
| --- | --- |
| Backend code (`ERFWeb/Backend/...`) | [A](#a-before-you-start) → [C](#c-build-the-backend-release-on-your-pc) → [D](#d-deploy-the-backend-on-the-server) → [F](#f-check-that-it-works) |
| Frontend code (`ERFWeb/Frontend/...`) | [A](#a-before-you-start) → [E](#e-deploy-the-frontend-render) → [F](#f-check-that-it-works) |
| Backend and frontend | [A](#a-before-you-start) → [C](#c-build-the-backend-release-on-your-pc) → [D](#d-deploy-the-backend-on-the-server) → [E](#e-deploy-the-frontend-render) → [F](#f-check-that-it-works) |
| A new database script (`ERFWeb/Database/NNN_*.sql`) | [A](#a-before-you-start) → [B](#b-update-the-database-only-when-there-is-a-new-script) → then the backend steps |
| Server settings only (`appsettings.json` on the server) | [Change a server setting](#change-a-server-setting) |
| Nightly backup and health monitor (once per server, or to change its settings) | [Backups and monitoring](#backups-and-monitoring-plan-phase-86) |

### A. Before you start

1. **Verify on your PC.** From `ERFWeb/Backend`: `dotnet build ERFWeb.sln`, `dotnet test ERFWeb.sln`,
   `dotnet format ERFWeb.sln --verify-no-changes`. From `ERFWeb/Frontend/erfweb-client`: `npm run lint`,
   `npm run build`.
2. **Commit your changes.** The release name, `/erf/health` and the page footer all show the last commit, so an
   uncommitted change cannot be identified once it is live.
3. **For a real release, raise the version** in both places, keeping them equal:
   `<Version>` in `ERFWeb/Backend/Directory.Build.props` and `"version"` in
   `ERFWeb/Frontend/erfweb-client/package.json`.
4. **New setting?** If `appsettings.Example.json` gained a key, add it to the server's `appsettings.json` before
   deploying (see [Change a server setting](#change-a-server-setting)). A missing required key stops the API.

### B. Update the database (only when there is a new script)

1. **Back up first** (pgAdmin → right-click `erms_db` → Backup, or `pg_dump`).
2. Run each new script in `ERFWeb/Database/` **in number order**, once, against `erms_db` (pgAdmin Query Tool, or
   `psql -d erms_db -f Database/NNN_name.sql`). Scripts are safe to re-run.
3. Each script ends with a commented **Rollback** block; keep it at hand.
4. Never run `dotnet ef database update` against this database.
5. **Run the script before deploying the backend that needs it.** Since script `015`, each script records itself in
   `schema_versions`, and the API refuses to report healthy (`"database":"schema_outdated"`) while the database is
   older than it needs, so a backend deployed too early is rolled back by `Deploy-ErfWeb.cmd` instead of failing for
   users.

**Writing a new script:** number it after the last one, make it idempotent, end it with a commented Rollback block, and
before `COMMIT;` record it:
`INSERT INTO schema_versions (version, name) VALUES (16, '016_name') ON CONFLICT (version) DO NOTHING;`
When the backend code depends on it, raise `SchemaVersion.Required` in
`Backend/src/ERFWeb.Infrastructure/Persistence/SchemaVersion.cs` to that number in the same change. A script the code
does not depend on (such as `021`, the append-only audit trail) leaves it as it is, so it can be run before or after
a deploy. A script that must delete `workflow_audit` rows needs `SET LOCAL erfweb.allow_audit_purge = 'on';` right
after `BEGIN;` (see the maintenance scripts).

### C. Build the backend release on your PC

1. Double-click **`ERFWeb\Backend\tools\Publish-ErfWeb.cmd`**.
2. When it finishes it prints the folder it made, for example:
   ```
   ERFWeb\releases\ERFWeb-Api-0.1.0-b1b0da4
       ERFWeb-Api.zip              every file of the API (no appsettings.json)
       release.txt                 the version it contains, e.g. 0.1.0+b1b0da4
       Deploy-ErfWeb.cmd           double-click this on the server to update it
       Install-ErfWebService.cmd   first install on a new server only
       appsettings.Example.json    template for the server's appsettings.json
       HOW-TO-DEPLOY.txt           these steps in short, for whoever is at the server
       *.ps1                       the scripts the .cmd files run
   ```
   The folder holds everything the server needs; nothing has to be copied from the repo by hand.
3. A warning about uncommitted changes means step A2 was skipped; commit and run it again.

### D. Deploy the backend on the server

1. **Copy the whole release folder** from step C to the server, anywhere (for example `C:\inetpub\erf-releases\`).
2. Open it and **double-click `Deploy-ErfWeb.cmd`**. Click **Yes** on the administrator prompt.
3. Watch the window. It:
   1. stops the ERFWeb.Api service (ERFWeb is unavailable for about half a minute);
   2. backs up the current version to `C:\inetpub\wwwroot\erf_web-app-backups\<date-time>` (last 3 kept);
   3. extracts the new version over the app folder, keeping the server's `appsettings.json`;
   4. starts the service and waits for `/api/health` to report the new version with database `ok`.
4. The last line tells you the result:
   * **Green "Deployed: version …"**: done. Go to step F.
   * **Yellow "Rolled back to version …"**: the new version did not start, so the previous one was put back and
     ERFWeb keeps working. Look at the newest file in `C:\inetpub\wwwroot\erf_web-app\logs\` to see why (see
     [Find an error](#find-an-error)).
   * **Red**: even the previous version is not healthy. See [Troubleshooting](#troubleshooting) now.

Never copy single DLLs by hand: a missed file stops the API (`Could not load file or assembly ...`).

### E. Deploy the frontend (Render)

1. Merge your branch into `master` on GitHub.
2. Render builds and publishes the site automatically. If it does not, open the Render dashboard → the
   `ersystemthreepointzero` static site → **Manual Deploy → Deploy latest commit**.
3. Only when you changed a Render **environment variable**, use **Manual Deploy → Clear build cache & deploy**:
   Vite bakes `VITE_*` values in at build time.

Render settings for reference: root directory `ERFWeb/Frontend/erfweb-client`, build command
`npm ci && npm run build`, publish directory `dist`, rewrite `/*` → `/index.html`, environment variable
`VITE_API_BASE_URL=https://sr.mdmpi.com.ph/erf`.

### F. Check that it works

1. **https://sr.mdmpi.com.ph/erf/health** shows
   `{"status":"ok","service":"ERFWeb.Api","version":"<new version>","database":"ok"}`.
2. **https://ersystemthreepointzero.onrender.com**: the footer at the bottom of the sign-in page shows the new
   version (`ERFWeb v0.1.0 · <commit>`). Press **Ctrl+Shift+R** if it still shows the old one.
3. **Sign in** (Chrome or Edge) and try the feature you changed.

### Change a server setting

1. On the server, open `C:\inetpub\wwwroot\erf_web-app\appsettings.json` in Notepad and make the change. Keep the
   commas and quotes valid JSON. `appsettings.Example.json` next to it lists every key.
2. In an administrator PowerShell: `Restart-Service ERFWeb.Api`.
3. Check https://sr.mdmpi.com.ph/erf/health (step F1).

Settings that matter for the live site:

| Setting | Live value / note |
| --- | --- |
| `Cors:AllowedOrigins` | `https://ersystemthreepointzero.onrender.com` (the Render address; no `localhost` on the server) |
| `Authentication:CrossSiteCookies` | `true` while the frontend is on `onrender.com`; `false` once it moves to a `mdmpi.com.ph` address |
| `Kestrel` | the address the service listens on (`http://192.168.4.206:5080/5081`), which nginx forwards to |
| `Smtp`, `Lasius`, `Crm` | email, SMS and the CRM employee and activity lookups; without them those features are skipped, not broken |
| `Reminders` | `Enabled: true` and `RunAt` (e.g. `08:00`) on the server only, for the daily SLA reminders |
| `App` | `Mode: Production` (or no `App` section); `Test` only while test data is being cleaned up (see Test mode) |
| `Logging:File:Directory` | where log files go (default `logs`) |
| `ReverseProxy:KnownProxies` | nginx's IP address as the server sees it (ask IT), e.g. `["192.168.4.x"]`; until it is set, rate limits count all users together |
| `RateLimiting` | `SignInPerMinute` (30) and `ApiPerMinute` (1200); raise them if many users share one address and see 429 |

**For IT (nginx and Render):**

* nginx should pass the client address and scheme to the API:
  `proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;` and `proxy_set_header X-Forwarded-Proto $scheme;`.
  Then put nginx's address in `ReverseProxy:KnownProxies`.
* HSTS belongs on nginx for `sr.mdmpi.com.ph` (`add_header Strict-Transport-Security "max-age=31536000" always;`),
  once every application on that host is HTTPS-only.
* Optional, Render static site → **Headers**: `/*` with `X-Content-Type-Options: nosniff`,
  `Referrer-Policy: strict-origin-when-cross-origin` and `X-Frame-Options: DENY`.

### Move the frontend to a mdmpi.com.ph address (fixes sign-in on iPhone)

**Why:** the frontend (`ersystemthreepointzero.onrender.com`) and the API (`sr.mdmpi.com.ph`) are two different
sites, so the session and antiforgery cookies are third-party cookies. Safari on iPhone, iPad and Mac blocks all
third-party cookies, so sign-in fails there; Chrome and Edge still allow them. Once the frontend has an address
under `mdmpi.com.ph`, both are the same site (`mdmpi.com.ph`) and Safari keeps the cookies. No code change and no
rebuild are needed: `VITE_API_BASE_URL` stays `https://sr.mdmpi.com.ph/erf`.

The steps below keep the old address working until everyone has moved. `erf.mdmpi.com.ph` is a proposed name;
use whatever IT agrees on and replace it everywhere below.

**You need:** the Render dashboard, someone who can add a DNS record for `mdmpi.com.ph` (IT), and administrator
access to the API server.

**Phase 1: give the Render site the new address** (users notice nothing)

1. Render dashboard → static site `ersystemthreepointzero` → **Settings → Custom Domains → Add Custom Domain**,
   enter `erf.mdmpi.com.ph`, save. Render shows the DNS record to add, normally a **CNAME** `erf` →
   `ersystemthreepointzero.onrender.com`.
2. IT adds that CNAME record in the `mdmpi.com.ph` DNS. If the domain has a CAA record, it must allow the
   certificate authority Render uses (Render's page says which).
3. Back on Render, click **Verify** and wait until the domain shows as verified with a certificate (minutes to a
   few hours, depending on DNS).
4. Open **https://erf.mdmpi.com.ph**: the sign-in page and its version footer appear. Signing in does not work yet;
   the API does not know the address.

**Phase 2: let the API accept both addresses**

5. On the server, open `C:\inetpub\wwwroot\erf_web-app\appsettings.json` and list both addresses:
   ```json
   "Cors": { "AllowedOrigins": [ "https://erf.mdmpi.com.ph", "https://ersystemthreepointzero.onrender.com" ] }
   ```
   Leave `Authentication:CrossSiteCookies` at `true` for now, so the old address still signs in on Chrome and Edge.
   The same list also allows the R47 PDF to be framed by the new address (`frame-ancestors`).
6. Administrator PowerShell: `Restart-Service ERFWeb.Api`, then check https://sr.mdmpi.com.ph/erf/health.
7. Test on an **iPhone in Safari** at https://erf.mdmpi.com.ph: sign in, open a report, open the R47, add a receipt
   photo, sign out. Then sign in on a PC in Chrome at both addresses.

**Phase 3: move the links and the users**

8. In the same `appsettings.json` set `Smtp:AppUrl` to `https://erf.mdmpi.com.ph`, then `Restart-Service ERFWeb.Api`.
   New report and concern emails link to the new address; links in older emails still open the old one.
9. Tell everyone the new address. Things the browser keeps per address start over once: saved passwords, the
   light or dark theme, the daily quote, and a home-screen icon (add it again from the new address).

**Phase 4: switch the old address off** (once everyone uses the new one, e.g. after a week)

10. In `appsettings.json` remove `https://ersystemthreepointzero.onrender.com` from `Cors:AllowedOrigins` and set
    `Authentication:CrossSiteCookies` to `false`, then `Restart-Service ERFWeb.Api`. The session cookie becomes
    `SameSite=Lax` and the antiforgery cookie `SameSite=Strict` (still sent, since both addresses are one site),
    which also stops other sites from sending signed-in requests. The old address still shows
    the sign-in page but can no longer sign in.
11. Update the old address in this README (**How it is set up**, **F. Check that it works**, the live settings
    table), in the root `CLAUDE.md`, and in the role guides in `ERFWeb/Document`. Remove the old-address notice
    (`shared/siteAddress.ts`, `shared/ui/AppMovedNotice.vue` and their two uses) unless the old address should
    keep pointing people to the new one.

**Check:** `curl.exe -s -D - -o NUL -H "Origin: https://erf.mdmpi.com.ph" https://sr.mdmpi.com.ph/erf/auth/antiforgery`
shows `Access-Control-Allow-Origin: https://erf.mdmpi.com.ph`, and after step 10 its `ERFWeb.Xsrf` `Set-Cookie`
line says `samesite=strict` instead of `samesite=none`.

**Go back:** at any phase, put the previous `Cors:AllowedOrigins`, `Authentication:CrossSiteCookies` and
`Smtp:AppUrl` values back and `Restart-Service ERFWeb.Api`. The old address works again as long as it is listed and
`CrossSiteCookies` is `true`; removing the custom domain on Render is not needed.

### Go back to the previous version

* **Backend:** a failed deploy rolls back by itself. To go back later, double-click `Deploy-ErfWeb.cmd` in the
  **previous release folder**. (Copies of the last 3 versions are also in `C:\inetpub\wwwroot\erf_web-app-backups\`.)
* **Frontend:** Render dashboard → the static site → **Events** → pick the previous deploy → **Rollback**.
* **Database:** run the commented Rollback block at the end of the script, only after the backend that needs the
  script has been rolled back.

### Backups and monitoring (plan Phase 8.6)

Two Windows scheduled tasks on the API server, set up once with `Install-ErfWebMaintenance.cmd` from a release
folder (fill in the SETTINGS lines at its top first; `Backend/tools/README.txt` has the step-by-step guide) or `Install-ErfWebMaintenance.ps1` for the other options. Both read the
database login and the `Smtp` mailbox from the server's `appsettings.json`, so no password is stored twice, and
email alerts to `-AlertTo` (default jca.mdmpi@marsmandrysdale.com).

| Task | When | What it does |
| --- | --- | --- |
| **ERFWeb Database Backup** (`Backup-ErfWebDatabase.ps1`) | every night at 01:00 | `pg_dump` (custom format) of the database to `<BACKUP FOLDER>\erms_db_yyyyMMdd_HHmm.dump` (`-BackupDir`; script default `D:\ERFWeb-Backups`, live server `C:\ERFWeb-Backups`); checks the file with `pg_restore --list` (whole archive readable, table data present, `workflow_audit` included); copies it to the network share (`-CopyTo`) and checks the copy's size; deletes backups older than 14 days in both places. Log: `<BACKUP FOLDER>\backup-log.txt`. Emails on any failure |
| **ERFWeb Health Check** (`Test-ErfWebHealth.ps1`) | every 5 minutes | Calls `https://sr.mdmpi.com.ph/erf/health` (nginx, API and database together) and emails "ERFWeb is DOWN" after 2 failed checks in a row, then "back up" when it recovers; also emails when the newest backup is older than 26 hours. Log (changes only): `C:\ProgramData\ERFWeb\health-log.txt` |

**Before installing:**

* PostgreSQL runs on another server, so install the **PostgreSQL command line tools** on the API server (the
  PostgreSQL installer's "Command Line Tools" component), the **same major version as the database server or
  newer**. The script finds them in `C:\Program Files\PostgreSQL\<version>\bin`, or pass `-PgBin`.
* Ask IT for the network share, as a `\\server\share` path (the task cannot see mapped drive letters). The tasks
  run as `SYSTEM` unless `-RunAsUser` (or `RUN_AS_USER` in the `.cmd`) names another account. SYSTEM reaches a
  share as the server's computer account: on a domain that account needs write access; on a workgroup server (as
  the live one is) the share refuses it with "Access is denied" right after "Backup OK". Then use a local backup
  account instead: a user on the share's PC with Change on the share and Modify on the folder, and a local
  administrator on the API server that has saved that login with `cmdkey /add:<share PC> /user:<share PC>\<user>
  /pass` while signed in as itself. Step 5 of `Backend/tools/README.txt` has the steps.
* Check that `D:` exists, or pass `-BackupDir` (the live server uses `C:\ERFWeb-Backups`).

**After installing:** run `Start-ScheduledTask -TaskName 'ERFWeb Database Backup'` in an administrator PowerShell,
then read `<BACKUP FOLDER>\backup-log.txt`: the last line should be `Backup OK: …` and the share should hold the
same file. Running the installer again replaces both tasks; `-Uninstall` removes them and keeps the backups.

**Setting the backup task's account by hand.** Instead of `-RunAsUser`, the account can be set in Task Scheduler,
as on the live server, where the backup task runs as an existing administrator account that has the share login
saved:

1. Sign in to the API server as that account and check the share login is saved (`cmdkey /list` lists the share
   PC, or it was saved with "Remember my credentials" in Explorer). Test a write to the share.
2. Task Scheduler → **ERFWeb Database Backup** → **Properties** → **General** → **Change User or Group…**, enter
   the account, **Check Names**, **OK**.
3. Tick **Run whether user is logged on or not** and **Run with highest privileges**. Leave **Do not store
   password** unticked: with it ticked the task cannot reach the share.
4. **OK**, type the account's Windows password, then right-click the task → **Run**. The log should show
   `Backup OK` and then `Copied to \\…`.

Leave **ERFWeb Health Check** on SYSTEM; it only reads the local backup folder. What breaks it:

* The account's Windows password changes: the task fails with a logon failure. Open it, **OK**, type the new
  password.
* The share login changes or is removed: "Access is denied" again. Run `cmdkey` again as that account.
* The account is disabled or removed: backups stop. A dedicated backup account avoids this.
* Running `Install-ErfWebMaintenance.cmd` again resets both tasks to `RUN_AS_USER`, which is `SYSTEM` when empty.
  Set `RUN_AS_USER` to the account first, or set the account here again afterwards.

**Limits:** the monitor runs on the API server, so it cannot report that whole server being off (IT's own
monitoring should). Email goes through `System.Net.Mail`, which supports STARTTLS (`Security: StartTls`, as the
company mail server uses) but not `SslOnConnect`.

**Restoring a backup** (only on purpose; this replaces data). Into a new, empty database first, to look before
replacing anything:

```bash
createdb -h <db-host> -U <user> erms_db_restored
pg_restore -h <db-host> -U <user> -d erms_db_restored --no-owner <BACKUP FOLDER>\erms_db_20261026_0100.dump
```

To put a backup back into `erms_db` itself, stop the API first (`Stop-Service ERFWeb.Api`), take a fresh backup of
the current state, then `pg_restore --clean --if-exists --no-owner -d erms_db <file>`, and start the API again.

### Manage the service

The backend runs as the Windows Service **ERFWeb.Api**: it starts with Windows and restarts itself if it crashes.
Manage it in **Services** (`services.msc`, "ERFWeb API") or in an administrator PowerShell:

```powershell
Get-Service ERFWeb.Api
```
```powershell
Restart-Service ERFWeb.Api
```
```powershell
Stop-Service ERFWeb.Api
```
```powershell
Start-Service ERFWeb.Api
```

**First-time install (once per server; already done on the live server).**

1. Stop any console copy of the API (Ctrl+C in its window).
2. Create `C:\inetpub\wwwroot\erf_web-app\appsettings.json` from the release folder's `appsettings.Example.json`
   with the server's values.
3. Copy a release folder to the server and double-click **`Install-ErfWebService.cmd`** in it (click **Yes**). It
   extracts `ERFWeb-Api.zip` into `C:\inetpub\wwwroot\erf_web-app`, registers and starts the service, and checks
   `/api/health`.

The same from PowerShell: `Install-ErfWebService.ps1 -InstallPath C:\inetpub\wwwroot\erf_web-app -ReleaseZip
<release folder>\ERFWeb-Api.zip`. `Backend/tools/Install-ErfWebService.ps1` runs the service as the virtual account `NT SERVICE\ERFWeb.Api` (read
access to the app folder, write access to `logs\` only), sets restart on failure (5 s, 5 s, 30 s), registers the
event log source, starts the service and checks `/api/health`. `-Uninstall` removes the service.

### Find an error

Every error the website shows has a **correlation id** (in the error response and the `X-Correlation-ID` header).
Every log line written for that request carries the same id.

* Log files: `C:\inetpub\wwwroot\erf_web-app\logs\erfweb-yyyyMMdd.log` (one per day, 30 kept).
* Warnings and errors also appear in **Event Viewer → Windows Logs → Application**, source `ERFWeb.Api`.
* Search the logs for an id:
  ```powershell
  Select-String -Path C:\inetpub\wwwroot\erf_web-app\logs\*.log -Pattern '<correlation id>' -Context 0,20
  ```

### Troubleshooting

| What you see | Cause | Fix |
| --- | --- | --- |
| `Could not load file or assembly '...'` in the log or console | A file of the release is missing (single files were copied) | Deploy the whole release folder again with `Deploy-ErfWeb.cmd` |
| Service will not start (`Cannot start service ERFWeb.Api`) | A missing file, a bad `appsettings.json`, or the port is taken | Run `C:\inetpub\wwwroot\erf_web-app\ERFWeb.Api.exe` in a console to see the error; `netstat -ano \| findstr ":5080 :5081"` shows what holds the port |
| `/erf/health` shows `"database":"schema_outdated"` (503) | The backend needs a `Database/` script that has not been run (`requiredSchemaVersion` says which) | Run the missing script(s) (step B), then deploy again |
| Sign-in answers "Too many failed sign-in attempts" (423) | Five wrong passwords in a row for that username | Wait 15 minutes, or an administrator resets the password (that also unlocks it) |
| "Too many requests" (429) for many users at once | `ReverseProxy:KnownProxies` is not set, so all users share one rate limit | Set nginx's address there (or raise `RateLimiting`), then `Restart-Service ERFWeb.Api` |
| Every page says "Please change your password before continuing" (403) | The account's password was set by an administrator | Change it on the Change password page the app opens |
| `/erf/health` shows `"database":"unreachable"` (503) | The API cannot reach PostgreSQL | Check the PostgreSQL service and the connection string in `appsettings.json` |
| `/erf/health` shows the old version | The deploy rolled back, or the release was not deployed | Read the deploy window's last line and the newest log file |
| Sign-in fails with 400 `antiforgery_validation_failed` | Cross-site cookies are off, or the frontend address is not allowed | `CrossSiteCookies: true` and the Render address in `Cors:AllowedOrigins`, then `Restart-Service ERFWeb.Api` |
| Browser console: CORS error | The frontend's address is missing from `Cors:AllowedOrigins` | Add it exactly (`https://…`, no trailing `/`), then restart |
| Sign-in impossible on iPhone, iPad or Mac Safari | Safari blocks cross-site cookies on `onrender.com` | [Move the frontend to a mdmpi.com.ph address](#move-the-frontend-to-a-mdmpicomph-address-fixes-sign-in-on-iphone). Until then, a user can turn off Safari's **Prevent Cross-Site Tracking** on their device |
| `AntiforgeryOptions.Cookie.SecurePolicy = Always, but the current request is not an SSL request` | The API is older than the cross-site cookie fix | Deploy a current release |
| A new feature answers 404 | The frontend went live before the backend that has the endpoint | Deploy the backend (step D) |
| An image or link loads the website page instead | The frontend builds that address without `VITE_API_BASE_URL` | Use `apiUrl(...)` from `shared/api/client.ts` for every API address |
| Email not sent | `Smtp` settings wrong, or the server cannot reach the mail server | `email_deliveries.status` and `smtp_status_code` in the database, and the log file |
| Backup failure email, or "Database backup is MISSING" | `pg_dump` not installed or older than the database server, share not writable (see **Backups and monitoring → Before installing**), or the task did not run | `<BACKUP FOLDER>\backup-log.txt`, then Task Scheduler → **ERFWeb Database Backup** → History |
| Backup task does not run; Task Scheduler shows a logon failure | The task account's Windows password changed, or the account is disabled | Open the task, **OK**, type the current password; or set another account (**Setting the backup task's account by hand**) |
| No SLA reminders | `Reminders:Enabled` is not `true`, SLA days are 0, or nothing is overdue yet | The log line `SLA reminders are off` or `SLA reminder run: …`, and `reminder_deliveries` |

### Local development against the live API

The SPA on your PC can use the deployed API: `.env` / `.env.local` with
`VITE_API_TARGET=https://sr.mdmpi.com.ph/erf` and `VITE_API_PROXY_STRIP_PREFIX=true`, then `npm run dev`. A new
endpoint answers 404 through that proxy until the backend that has it is deployed. A Render rewrite of `/erf/*` to
the API was tried and is not forwarded (Render serves `index.html`), which is why the frontend calls
`https://sr.mdmpi.com.ph/erf` directly.
