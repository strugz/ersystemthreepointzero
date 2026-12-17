// System Administrator story: "Setting the rules of the road". The made-up new employee is the Employee story's hero.
// Labels are the SPA's (Users, Scope, Rate profiles, Master data, Workflow rules, Concerns, Audit log).
// Narration stays generic (it goes to Microsoft's voice service).
const STOPS = ['Accounts', 'Roles', 'Scope', 'Rates', 'Master data', 'Rules', 'Concerns', 'Audit'];
const road = (at, from) => ({ who: 'admin', stops: STOPS, at, from });
const BLUE = '#9CB8EF', GOLD = '#E2B765', GREEN = '#7FCF9A', AMBER = '#E9BC6C', CORAL = '#EF9C8C', TEAL = '#6FC7C0', PURPLE = '#B79CF0', GREY = '#7C869C';

window.SCENES = [
  {
    id: 'cover', kicker: 'ERS STORIES · SYSTEM ADMINISTRATOR', title: 'Setting the rules of the road', tone: PURPLE, cover: true,
    cast: [{ who: 'admin', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: ['This is the story of the System Administrator, who sets up E R S so everyone else can do their part.']
  },
  {
    id: 'guide', kicker: 'YOUR GUIDE', title: 'Every other story starts here', tone: CORAL,
    cast: [{ who: 'guide', x: 520, move: 'explain', plate: 'ERS Guide' }, { who: 'admin', x: 1300, move: 'talk', plate: 'System Administrator' }],
    say: [
      'Hi! I am your E R S guide.',
      'Accounts, signatories, rates and rules: every other story depends on what the System Administrator sets up.'
    ]
  },
  {
    id: 'road-start', kicker: 'THE ROAD AHEAD', title: 'Eight stops to a working ERS', tone: PURPLE, into: 'fadeblack',
    road: road(0, 0), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Here is the road ahead: eight stops.']
  },
  {
    id: 'accounts', kicker: 'STOP 1 · ACCOUNTS', title: 'A new employee joins', tone: PURPLE, into: 'fadeblack',
    cast: [{ who: 'admin', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 230, w: 1100, title: 'New user', tone: PURPLE, rows: [
        { t: 'Username', v: 'new.employee' },
        { t: 'Temporary password', v: '••••••••' },
        { t: 'Full name', v: 'Dela Cruz, J.' },
        { t: 'Job grade *', v: 'Staff' },
        { t: 'Department', v: 'Department A' },
        { t: 'Mobile no.', pill: 'For SMS reminders', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'A new employee joins. On Users, select New user, and fill in the username, a temporary password, the full name, the job grade and the department.',
      'Add the mobile number and the email too. Without them, no text message or email can reach this person.'
    ]
  },
  {
    id: 'links', kicker: 'STOP 1 · ACCOUNTS', title: 'Links and switches', tone: CORAL,
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'User', tone: PURPLE, rows: [
        { t: 'CRM employee', pill: 'Fills lines in from CRM visits', tone: GREEN },
        { t: 'MDMPI.App username', pill: 'Collection activity on the Field calendar', tone: GREEN, beat: 1 },
        { t: 'Has a fleet card', pill: 'Gas only for the fleet card reasons', tone: AMBER, beat: 2 },
        { t: 'Can file reports for other departments', pill: 'Their approvers sign', tone: AMBER, beat: 2 }
      ]
    },
    say: [
      'Then the links. CRM employee connects the account to the C R M, so expense lines can be filled in from client visits.',
      'For a collector, the M D M P I App username brings their collection activity into the Field calendar.',
      'And switches, like Has a fleet card, or Can file reports for other departments.'
    ]
  },
  {
    id: 'road-roles', kicker: 'THE ROAD AHEAD', title: 'Next stop: Roles', tone: PURPLE, into: 'fadeblack',
    road: road(1), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, who may do what.']
  },
  {
    id: 'roles', kicker: 'STOP 2 · ROLES', title: 'Grant only what is needed', tone: PURPLE, into: 'fadeblack',
    cast: [{ who: 'admin', x: 330, move: 'approve' }],
    panel: {
      x: 620, y: 230, w: 1100, title: 'Roles', tone: PURPLE, rows: [
        { t: 'Employee', pill: 'Every account', tone: BLUE },
        { t: 'Signatory Level 1', pill: 'Grant', tone: GOLD },
        { t: 'Signatory Level 2', pill: 'Grant', tone: GOLD },
        { t: 'Finance · Expense Verifier', pill: 'Grant', tone: GREEN },
        { t: 'System Administrator', pill: 'Grant', tone: PURPLE },
        { t: 'A granted role', pill: 'Applies at once, and is recorded', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'Every account is an Employee. On the user\'s page, grant only the extra roles the person needs: Signatory Level 1 or Level 2, Finance, Expense Verifier, or System Administrator.',
      'A granted role applies at once, and every grant and revoke is recorded.'
    ]
  },
  {
    id: 'road-scope', kicker: 'THE ROAD AHEAD', title: 'Next stop: Scope', tone: PURPLE, into: 'fadeblack',
    road: road(2), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['A signatory role alone signs for nobody. That is what scope is for.']
  },
  {
    id: 'scope', kicker: 'STOP 3 · SCOPE', title: 'Who signs for whom', tone: GOLD, into: 'fadeblack',
    cast: [{ who: 'admin', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 230, w: 1100, title: 'Scope', tone: GOLD, rows: [
        { t: 'Every employee', pill: 'Exactly one Level 1 and one Level 2', tone: GOLD },
        { t: 'Whole department', pill: 'Signs for everyone in the department', tone: GOLD, beat: 1 },
        { t: 'Named people', pill: 'Signs only for the people named', tone: GOLD, beat: 1 },
        { t: 'Department except named people', pill: 'The department minus those named', tone: GOLD, beat: 1 },
        { t: 'Same person at both levels', pill: 'One approval', tone: GREEN, beat: 2 }
      ]
    },
    say: [
      'Scope decides who signs for whom. Every employee needs exactly one Level 1 and one Level 2.',
      'A signatory can cover a whole department, only named people, or a department except named people.',
      'When the same person holds both levels for someone, E R S asks them to approve only once.'
    ]
  },
  {
    id: 'road-rates', kicker: 'THE ROAD AHEAD', title: 'Next stop: Rates', tone: PURPLE, into: 'fadeblack',
    road: road(3), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, how much may be claimed.']
  },
  {
    id: 'rates', kicker: 'STOP 4 · RATES', title: 'Rate profiles and who gets them', tone: CORAL, into: 'fadeblack',
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'Rate profiles', tone: PURPLE, rows: [
        { t: 'Profiles', pill: 'Meal, transport and other rates', tone: GREEN },
        { t: 'Assigned by', pill: 'Person, job grade, department or company', tone: PURPLE, beat: 1 },
        { t: 'Each category', pill: 'From the highest-ranked assignment that has it', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'Rate profiles hold the meal, transport and other rates.',
      'Assign them by person, job grade, department or company. For each category, E R S takes the rate from the highest-ranked assignment that has it, so a grade\'s lodging rate and a department\'s meal rate can both apply.'
    ]
  },
  {
    id: 'road-master', kicker: 'THE ROAD AHEAD', title: 'Next stop: Master data', tone: PURPLE, into: 'fadeblack',
    road: road(4), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, the lists everyone picks from.']
  },
  {
    id: 'master', kicker: 'STOP 5 · MASTER DATA', title: 'The lists behind every form', tone: PURPLE, into: 'fadeblack',
    cast: [{ who: 'admin', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 230, w: 1100, title: 'Master data', tone: PURPLE, rows: [
        { t: 'Departments · Cost centers', pill: 'Tab', tone: PURPLE },
        { t: 'Job grades · Fare modes', pill: 'Tab', tone: PURPLE },
        { t: 'Document types', pill: 'Feeds This file is a', tone: GREEN, beat: 1 },
        { t: 'Expense categories', pill: 'Tab', tone: PURPLE }
      ]
    },
    say: [
      'Master data holds the lists everyone picks from: departments, cost centers, job grades, fare modes, document types and expense categories.',
      'Add a document type, for example, and employees can pick it under This file is a, when they upload.'
    ]
  },
  {
    id: 'road-rules', kicker: 'THE ROAD AHEAD', title: 'Next stop: Rules', tone: PURPLE, into: 'fadeblack',
    road: road(5), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, the rules of the road themselves.']
  },
  {
    id: 'rules', kicker: 'STOP 6 · RULES', title: 'Four tabs of rules', tone: CORAL, into: 'fadeblack',
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Workflow rules', tone: PURPLE, rows: [
        { t: 'Approvals', pill: 'Thresholds and service levels', tone: GOLD },
        { t: 'Filing and Finance', pill: 'Weekly cutoff and Finance rules', tone: GREEN, beat: 1 },
        { t: 'R47', pill: 'Format, signatures, R47 designer', tone: BLUE, beat: 1 },
        { t: 'Notifications and sign-in', pill: 'Reminders, Contact IMS, lockout', tone: AMBER, beat: 1 },
        { t: 'Changes', pill: 'Apply to reports filed from now on', tone: PURPLE, beat: 2 }
      ]
    },
    say: [
      'The Rules page holds the rules of the road, in four tabs: Approvals, Filing and Finance, R 47, and Notifications and sign-in.',
      'Finance\'s requirements live here, like the weekly cutoff and which lines need a verifier. The R 47 tab also opens the R 47 designer.',
      'Changes apply to reports filed from now on.'
    ]
  },
  {
    id: 'road-concerns', kicker: 'THE ROAD AHEAD', title: 'Next stop: Concerns', tone: PURPLE, into: 'fadeblack',
    road: road(6), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, when someone needs help.']
  },
  {
    id: 'concerns', kicker: 'STOP 7 · CONCERNS', title: 'Answer every concern', tone: CORAL, into: 'fadeblack',
    cast: [{ who: 'employee', x: 330, move: 'notify' }, { who: 'admin', x: 1600, move: 'talk' }],
    panel: {
      x: 560, y: 250, w: 880, title: 'Concerns', tone: CORAL, rows: [
        { t: 'Cannot attach a receipt', pill: 'Open', tone: AMBER },
        { t: 'Sent to', pill: 'Recipients on the Rules page', tone: PURPLE },
        { t: 'Reply', pill: 'Text and email to the sender', tone: GREEN, beat: 1 },
        { button: 'Close concern', tone: CORAL, beat: 1 }
      ]
    },
    say: [
      'When someone selects Contact I M S, the concern goes by text and email to the recipients set on the Rules page.',
      'On the Concerns page, reply, and the sender is told by text and email. When it is solved, select Close concern.'
    ]
  },
  {
    id: 'road-audit', kicker: 'THE ROAD AHEAD', title: 'Last stop: Audit', tone: PURPLE, into: 'fadeblack',
    road: road(7), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Last stop: the record of it all.']
  },
  {
    id: 'audit', kicker: 'STOP 8 · AUDIT', title: 'Who did what, and when', tone: PURPLE, into: 'fadeblack',
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Audit log', tone: PURPLE, rows: [
        { t: 'Who did what and when', pill: 'Every action', tone: PURPLE },
        { t: 'Roles, scope, rates, rules', pill: 'Recorded', tone: PURPLE },
        { t: 'Entries', pill: 'Append-only', tone: GREY, beat: 1 }
      ]
    },
    say: [
      'The Audit log shows who did what, and when: approvals, roles, scope, rates and rule changes.',
      'Its entries are append-only. They cannot be changed or deleted in everyday use.'
    ]
  },
  {
    id: 'road-done', kicker: 'THE ROAD BEHIND', title: 'Eight stops, all done', tone: GREEN, into: 'fadeblack',
    road: road(8, 7), cast: [{ who: 'guide', x: 200, move: 'wave' }],
    say: ['Eight stops, all done.']
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Set it up right, keep it fair', tone: PURPLE, cover: true, into: 'fadeblack',
    cast: [{ who: 'admin', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: [
      'Complete accounts, only the roles that are needed, a Level 1 and a Level 2 for everyone, and clear rules.',
      'Thank you for watching.'
    ]
  }
];
