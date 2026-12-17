// Level 1 story: "A report is waiting for you". Same made-up report as the Employee story and ERS Process: Hospital A,
// taxi typed 530 (receipt 350, lowered here), lunch 450, gas 1,500 with no receipt number (returned here); 2,480 as
// filed, 2,300 after the lowering. Narration stays generic (it goes to Microsoft's voice service).
const STOPS = ['The text', 'To review', 'Side by side', 'Field calendar', 'Return or lower', 'Approve', 'Stay on time'];
const road = (at, from) => ({ who: 'level1', stops: STOPS, at, from });
const BLUE = '#9CB8EF', GOLD = '#E2B765', GREEN = '#7FCF9A', AMBER = '#E9BC6C', CORAL = '#EF9C8C', GREY = '#7C869C';

window.SCENES = [
  {
    id: 'cover', kicker: 'ERS STORIES · LEVEL 1', title: 'A report is waiting for you', tone: GOLD, cover: true,
    cast: [{ who: 'level1', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: ['This is the story of a Level 1 signatory checking a report in E R S.']
  },
  {
    id: 'guide', kicker: 'YOUR GUIDE', title: 'You give the first check', tone: CORAL,
    cast: [{ who: 'guide', x: 520, move: 'explain', plate: 'ERS Guide' }, { who: 'level1', x: 1300, move: 'talk', plate: 'Level 1 approver' }],
    say: [
      'Hi again! I am your E R S guide.',
      'This time we follow the Level 1 signatory, the first person to check a report after it is filed.'
    ]
  },
  {
    id: 'road-start', kicker: 'THE ROAD AHEAD', title: 'Seven stops to an approved report', tone: GOLD, into: 'fadeblack',
    road: road(0, 0), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Here is the road ahead: seven stops, from the first text message to a report that moves on time.']
  },
  {
    id: 'text', kicker: 'STOP 1 · THE TEXT', title: 'A report is waiting for you', tone: GOLD, into: 'fadeblack', track: { at: 0 },
    cast: [{ who: 'employee', x: 400, move: 'give' }, { who: 'level1', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'For Approval', tone: GOLD }],
    arrow: { from: 560, to: 1140, y: 520, color: GOLD },
    sms: { x: 1440, y: 230, text: 'A report is waiting for your approval in ERS.' },
    say: [
      'An employee files a report. The Level 1 signatory gets a text message and an email right away.',
      'The email has a link that opens the report directly.'
    ]
  },
  {
    id: 'to-review', kicker: 'STOP 2 · TO REVIEW', title: 'Everything waiting for you, in one list', tone: GOLD, into: 'smoothleft',
    track: { at: 1, now: true },
    cast: [{ who: 'level1', x: 400, move: 'talk' }],
    panel: {
      x: 740, y: 250, w: 980, title: 'Approvals', tone: GOLD, rows: [
        { t: 'To review', pill: '1 report', tone: GOLD },
        { t: 'Employee · Client visit, Hospital A', v: '₱2,480' },
        { t: 'Waiting for', pill: 'You', tone: GOLD },
        { t: 'Search', v: 'Employee, purpose or reference no.', beat: 1 }
      ]
    },
    say: [
      'On the Approvals page, To review lists every report waiting for you, with how long it has waited.',
      'Search by employee, purpose or reference number, then open the report.'
    ]
  },
  {
    id: 'road-check', kicker: 'THE ROAD AHEAD', title: 'Next stop: Side by side', tone: GOLD, into: 'fadeblack',
    road: road(2), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next comes the most important part: checking the receipts.']
  },
  {
    id: 'side-by-side', kicker: 'STOP 3 · SIDE BY SIDE', title: 'Every line beside its receipt', tone: GOLD, into: 'fadeblack',
    track: { at: 1, now: true },
    cast: [{ who: 'level1', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Check receipts side by side', tone: GOLD, receipt: { name: 'Gas', amount: '₱1,500.00' }, rows: [
        { t: 'Transportation · taxi', v: '₱530' },
        { t: 'Meals · lunch', v: '₱450', pill: 'OK', tone: GREEN },
        { t: 'Gas · company van', v: '₱1,500', pill: 'No receipt no.', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'Check receipts side by side shows each line next to its receipt. Check the date, the receipt number, and the amount.',
      'Here, the gas line has no receipt number.'
    ]
  },
  {
    id: 'calendar', kicker: 'STOP 4 · FIELD CALENDAR', title: 'What happened on each day', tone: CORAL, into: 'smoothleft',
    track: { at: 1, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'Field calendar', tone: GOLD, rows: [
        { t: 'Monday', pill: 'Client visit, Hospital A · CRM', tone: GREEN },
        { t: 'Tuesday', pill: 'Collection visit', tone: GREEN },
        { t: 'Wednesday', pill: 'Expense lines on a leave or holiday day', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'The Field calendar shows what the employee did each day of the report: client visits from C R M, and collection visits.',
      'If an expense line falls on a leave or holiday day, E R S warns you.',
      'It helps you check. The decision is still yours.'
    ]
  },
  {
    id: 'road-decide', kicker: 'THE ROAD AHEAD', title: 'Next stop: Return or lower', tone: GOLD, into: 'fadeblack',
    road: road(4), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Now, the decision. Return the report, or lower one line.']
  },
  {
    id: 'return', kicker: 'STOP 5 · RETURN OR LOWER', title: 'Return it, with what to fix', tone: AMBER, into: 'fadeblack',
    track: { at: 1, alert: 'Returned' },
    cast: [{ who: 'level1', x: 330, move: 'return' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Return this report?', tone: AMBER, rows: [
        { t: 'What should the employee fix?', v: 'Add the receipt no. on the Gas line' },
        { button: 'Return', tone: AMBER },
        { t: 'Employee', pill: 'Text and email', tone: BLUE, beat: 1 },
        { t: 'After the fix', pill: 'Back to you', tone: GOLD, beat: 1 }
      ]
    },
    say: [
      'When something must be fixed, select Return, and say exactly what the employee should fix.',
      'The employee gets a text and an email, fixes the line, and files again. The report comes back to you.'
    ]
  },
  {
    id: 'lower', kicker: 'STOP 5 · RETURN OR LOWER', title: 'Or lower one line', tone: GOLD,
    track: { at: 1, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Lower this amount · Taxi', tone: GOLD, receipt: { name: 'Taxi', amount: '₱350.00' }, rows: [
        { t: 'On the line', v: '₱530' },
        { t: 'Receipt shows', v: '₱350' },
        { t: 'New amount', v: '₱350', beat: 1 },
        { t: 'Reason', pill: 'Wrong amount entered', tone: GOLD, beat: 1 },
        { t: 'Raise an amount?', pill: 'Not possible', tone: GREY, beat: 2 }
      ]
    },
    say: [
      'On the second look, the taxi receipt shows 350 pesos, but the line says 530.',
      'There is no need to return the whole report. Select Lower this amount on that line, enter the receipt amount, and pick a reason, like Wrong amount entered.',
      'You can only lower an amount, never raise it. The employee sees the reason on the line.'
    ]
  },
  {
    id: 'work-with', kicker: 'STOP 5 · RETURN OR LOWER', title: 'Watch for Work With warnings', tone: AMBER,
    track: { at: 1, now: true },
    cast: [{ who: 'level1', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Expense lines', tone: GOLD, rows: [
        { t: 'Meals · lunch', v: '₱450' },
        { t: 'A colleague paid for this lunch as Work With', pill: 'Warning', tone: AMBER, beat: 1 },
        { t: 'Your choice', pill: 'Lower it, or return it', tone: GOLD, beat: 1 }
      ]
    },
    say: [
      'One more thing to watch: Work With warnings.',
      'If a colleague already paid for this meal and tagged the employee as Work With, the line says so. Lower it, or return it.'
    ]
  },
  {
    id: 'road-approve', kicker: 'THE ROAD AHEAD', title: 'Next stop: Approve', tone: GOLD, into: 'fadeblack',
    road: road(5), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['The fix is in, and every line checks out. Time to approve.']
  },
  {
    id: 'approve', kicker: 'STOP 6 · APPROVE', title: 'Approved, and on to Level 2', tone: GOLD, into: 'fadeblack',
    track: { at: 1, done: true },
    cast: [{ who: 'level1', x: 400, move: 'approve' }, { who: 'level2', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'Level 1 approved', tone: GOLD }],
    arrow: { from: 560, to: 1140, y: 520, color: GOLD },
    sms: { x: 1440, y: 230, text: 'A report is waiting for your final approval in ERS.' },
    say: [
      'Select Approve. A note is optional.',
      'When the report needs a second signature, the Level 2 signatory is told right away by text and email.'
    ]
  },
  {
    id: 'one-step', kicker: 'STOP 6 · APPROVE', title: 'Sometimes one signature is enough', tone: GOLD,
    track: { at: 3, now: true, skip: [2] },
    cast: [{ who: 'level1', x: 600, move: 'approve', plate: 'Level 1 and Level 2' }, { who: 'finance', x: 1500, move: 'notify' }],
    props: [{ kind: 'doc', x: 1050, y: 430, text: 'Approved', tone: GREEN }],
    arrow: { from: 760, to: 1340, y: 520, color: GREEN },
    say: [
      'In some departments, you hold both Level 1 and Level 2.',
      'Then you approve once, and the report goes straight to Finance.'
    ]
  },
  {
    id: 'road-time', kicker: 'THE ROAD AHEAD', title: 'Last stop: Stay on time', tone: GOLD, into: 'fadeblack',
    road: road(6), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Last stop: keeping reports moving.']
  },
  {
    id: 'on-time', kicker: 'STOP 7 · STAY ON TIME', title: 'Act before the reminders start', tone: CORAL, into: 'fadeblack',
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'When a report waits too long', tone: GOLD, rows: [
        { t: 'You', pill: 'A reminder every two working days', tone: AMBER },
        { t: 'Level 2', pill: 'Told when it waits longer still', tone: GOLD, beat: 1 },
        { t: 'Level 2', pill: 'May approve without you, with a reason', tone: GOLD, beat: 1 },
        { t: 'The employee', pill: 'Waits for the reimbursement', tone: BLUE, beat: 2 }
      ]
    },
    say: [
      'When a report waits too long, you get a reminder, and another every two working days until you act.',
      'If it waits longer still, your Level 2 is told. A Level 2 may also approve without the Level 1, but must give a reason.',
      'And behind every report is a colleague waiting to be reimbursed. So act quickly.'
    ]
  },
  {
    id: 'road-done', kicker: 'THE ROAD BEHIND', title: 'Seven stops, all done', tone: GREEN, into: 'fadeblack',
    road: road(7, 6), cast: [{ who: 'guide', x: 200, move: 'wave' }],
    say: ['Seven stops, all done.']
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Check, decide, move it on', tone: GOLD, cover: true, into: 'fadeblack',
    cast: [{ who: 'level1', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: [
      'Check every line beside its receipt, return or lower with a clear reason, and approve on time.',
      'Thank you for watching.'
    ]
  }
];
