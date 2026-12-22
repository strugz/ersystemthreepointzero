// The "What's new" tour after sign-in. Add one release per SPA version that changes something users can see, in the
// same PR as the version bump; leave out fixes nobody notices. A slide without roles is for everyone, one with roles
// only for users who hold at least one of them (role names as the API sends them, e.g. 'Finance').

export interface WhatsNewSlide {
  title: string;
  text: string;
  icon: string;
  roles?: readonly string[];
}

export interface WhatsNewRelease {
  version: string;
  date: string;
  slides: WhatsNewSlide[];
}

/** Newest first. */
export const releases: WhatsNewRelease[] = [
  {
    version: '0.49.0',
    date: '2026-12-22',
    slides: [
      {
        icon: 'mdi-email-fast-outline',
        title: 'You choose who gets the VISMIN copy',
        text: 'If you may send a copy, Report details shows VISMIN report. Turn it on and pick one or more people under Send the R47 copy to: they get an SMS and an email with the R47 when your report is fully approved. If you do not see the switch, it is not set up for you.',
      },
      {
        icon: 'mdi-toggle-switch-outline',
        title: 'VISMIN copy: on or off, and for whom',
        text: 'On Rules, Notifications and sign-in, VISMIN copy now lists the employees who can send a copy (pick a Department to shorten the list); they pick the recipients on each report. While it is off, no one sees the VISMIN report switch and no copy is sent.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.48.0',
    date: '2026-12-22',
    slides: [
      {
        icon: 'mdi-calendar-clock',
        title: 'When Finance credits your ER',
        text: 'Your Dashboard has a Next Finance credit card: an ER fully approved by the cutoff it shows is credited that week\'s credit day; approved later, the next week\'s. In a holiday week Finance may set an earlier cutoff, shown on the card. See schedule lists the next weeks. File early so your approvers have time.',
      },
      {
        icon: 'mdi-calendar-edit',
        title: 'Credit schedule',
        text: 'Finance now owns the weekly credit schedule: open Credit schedule to set the credit day, the approval cutoff day and time, and holiday weeks with an earlier last approval date and a note for employees. Fully approved ERs show their credit day in the Finance queue.',
        roles: ['Finance'],
      },
    ],
  },
  {
    version: '0.47.1',
    date: '2026-12-22',
    slides: [
      {
        icon: 'mdi-car-wrench',
        title: 'Job Order for a Vehicle emergency purchase',
        text: 'When you upload a Job Order under Receipts, make sure the admin has been notified about the JO. The Expense Verifier will not verify a Vehicle emergency purchase line otherwise.',
      },
    ],
  },
  {
    version: '0.47.0',
    date: '2026-12-22',
    slides: [
      {
        icon: 'mdi-file-certificate-outline',
        title: 'Upload approved forms only',
        text: 'When you upload an Activity Request Form, ISO attendance sheet, Job Order or PR Form under Receipts, upload the approved form only, already signed by the approver.',
      },
    ],
  },
  {
    version: '0.46.0',
    date: '2026-12-21',
    slides: [
      {
        icon: 'mdi-highway',
        title: 'Toll legs',
        text: 'A Toll line now needs its Location and has Toll legs: one leg per toll trip, and Add leg for each other trip that day. Pick the Expressway first; Entry lists its toll gates, and Exit lists them first, then the gates of connecting expressways (for NLEX into SCTEX the leg reads NLEX → SCTEX). You can still type any name. Each trip has its own Toll and Invoice / OR no. (then leave the Invoice / OR no. of the line empty); Swap turns a trip around and Return trip adds the way back. On a route in the toll matrix the Toll is filled in for you (with a red notice), and the Amount adds up the tolls; if your SOA shows a different toll, enter the SOA amount. When they add up, each trip prints as its own TOLL row on the R47 with its own invoice.',
      },
      {
        icon: 'mdi-highway',
        title: 'Toll gates',
        text: 'Master data has a new Toll gates tab: the expressway toll gates suggested as Entry and Exit on Toll legs. Add a new gate, rename one or switch it off; saved lines keep the name they were given.',
        roles: ['SystemAdministrator'],
      },
      {
        icon: 'mdi-cash-multiple',
        title: 'Toll rates',
        text: 'Master data also has Toll rates: the Class 1 toll matrix that fills in the Toll of a leg on a listed route (either direction). For a rate increase, add a new row with a later Effective from. The first rows come from an unchecked list: check them against the operators\' published matrices.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.45.0',
    date: '2026-12-21',
    slides: [
      {
        icon: 'mdi-map-marker-outline',
        title: 'VISMIN reports',
        text: 'Report details has a new VISMIN report switch. Turn it on for a report from the Visayas or Mindanao area: when it is fully approved, the VISMIN contact gets a copy by SMS and email with the R47. Approvals work as before.',
      },
      {
        icon: 'mdi-email-fast-outline',
        title: 'Who gets the VISMIN copy',
        text: 'On Rules, Notifications and sign-in, the new VISMIN copy card sets who gets a copy of each fully approved VISMIN report (SMS, and email with the R47 attached, no link). Switch it on and pick the accounts.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.44.0',
    date: '2026-12-21',
    slides: [
      {
        icon: 'mdi-delete-forever-outline',
        title: 'Delete setup entries',
        text: 'Scope assignments, rate profiles, rate lines and rate assignments, and every Master data row now have a red Delete. Type DELETE to confirm. An entry a report still uses cannot be deleted: deactivate it instead.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.43.0',
    date: '2026-12-17',
    slides: [
      {
        icon: 'mdi-eye-outline',
        title: 'Concerns are view only for you',
        text: 'On Concerns you still see every concern sent to IMS, with its messages and FWMS record, but you can no longer reply to or close them. The IMS recipients on Rules, Notifications and sign-in, Contact IMS answer them. To answer, add yourself as a recipient there.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.41.0',
    date: '2026-12-17',
    slides: [
      {
        icon: 'mdi-account-arrow-right-outline',
        title: 'Named people for one department',
        text: 'On Scope, a Named people assignment has a new Only for reports charged to box. Pick a department and the signatory signs only those people\'s reports charged to it, for someone who files for more than one department. Leave it blank and nothing changes.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.40.0',
    date: '2026-12-16',
    slides: [
      {
        icon: 'mdi-cash-check',
        title: 'Fully approved reports reach you',
        text: 'When a report is fully approved you now get an SMS and an email (with the R47) saying it is in the Finance queue, waiting for the original receipts.',
        roles: ['Finance'],
      },
      {
        icon: 'mdi-send-outline',
        title: 'Notify Finance of approved reports',
        text: 'Rules, Notifications and sign-in has a Notify Finance button. It sends Finance one SMS and one email listing every fully approved report whose receipts are not received yet, for reports approved before Finance got its own notice.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
  {
    version: '0.39.0',
    date: '2026-12-11',
    slides: [
      {
        icon: 'mdi-help-circle-outline',
        title: "What's new on Help",
        text: "Missed something? Open Help and press See what's new to go through these updates again.",
      },
    ],
  },
  {
    version: '0.38.0',
    date: '2026-12-11',
    slides: [
      {
        icon: 'mdi-bullhorn-outline',
        title: 'Updates now show here',
        text: 'After a new version of ERS, this window shows what changed the next time you sign in. Press Next to go through it.',
      },
      {
        icon: 'mdi-calendar-range',
        title: 'Report period',
        text: 'Date from and Date to are now one Report period box above Purpose, with This week, Last week, This month and Last month. Both dates are needed before you can create or save the report, and an older draft without them cannot be filed until you add them.',
      },
      {
        icon: 'mdi-file-document-multiple-outline',
        title: 'This file is a',
        text: 'Adding a receipt or form starts with This file is a, at the top of the upload card. Tap it to pick the type: each one says which expense lines it is for, and PR Form (Purchase Request) is now in the list. Then take a photo or choose the file.',
      },
      {
        icon: 'mdi-cellphone',
        title: 'Dates on phones',
        text: 'On the Summary page, the From and To dates now fit side by side on a phone, with the calendar icon at the edge.',
      },
      {
        icon: 'mdi-silverware-fork-knife',
        title: 'Meal claims dates on phones',
        text: 'On the Meal claims page, the From and To dates also fit side by side on a phone.',
        roles: ['Finance'],
      },
      {
        icon: 'mdi-database-cog-outline',
        title: 'Document types',
        text: 'Master data → Document types adds and edits the types in the This file is a list (code, name, hint and order). The built-in types the Finance rules check keep their code and stay active; types you add are labels only.',
        roles: ['SystemAdministrator'],
      },
    ],
  },
];

export interface WhatsNewItem extends WhatsNewSlide {
  version: string;
}

/** Compares "x.y.z" versions by their numbers. */
export function compareVersions(a: string, b: string): number {
  const pa = a.split('.').map(Number);
  const pb = b.split('.').map(Number);
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    const diff = (pa[i] || 0) - (pb[i] || 0);
    if (diff !== 0) return diff;
  }
  return 0;
}

/**
 * The slides to show: every release after the last one seen in this browser, up to the running version; a browser
 * that has seen none gets only the newest release, not the whole history.
 */
export function slidesFor(lastSeen: string | null, current: string, roles: readonly string[]): WhatsNewItem[] {
  const upToCurrent = releases.filter((r) => compareVersions(r.version, current) <= 0);
  const unseen = lastSeen === null ? upToCurrent.slice(0, 1) : upToCurrent.filter((r) => compareVersions(r.version, lastSeen) > 0);
  return forRoles(unseen, roles);
}

/** Every release up to the running version, for Help → See what's new. */
export function allSlidesFor(current: string, roles: readonly string[]): WhatsNewItem[] {
  return forRoles(
    releases.filter((r) => compareVersions(r.version, current) <= 0),
    roles,
  );
}

function forRoles(list: WhatsNewRelease[], roles: readonly string[]): WhatsNewItem[] {
  return list.flatMap((r) =>
    r.slides.filter((s) => !s.roles || s.roles.some((role) => roles.includes(role))).map((s) => ({ ...s, version: r.version })),
  );
}
