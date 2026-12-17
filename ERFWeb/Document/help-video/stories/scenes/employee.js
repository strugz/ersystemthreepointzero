// Employee story: "My first report". Fields as in the kit (make_video.py and stage.js); road: { who, stops, at, from }.
// The same made-up report as the ERS Process video: Hospital A, taxi typed as 530 (receipt 350, lowered by Level 1),
// lunch 450, gas 1,500 for the company vehicle; total after the lowering 2,300. Narration spells "E R S", "I M S",
// "C R M", "R 47" for the voice and stays generic (it goes to Microsoft's voice service).
const STOPS = ['The visit', 'New report', 'Receipts', 'File', 'Fix and re-file', 'Credited', 'Hand in paper', 'Get help'];
const road = (at, from) => ({ who: 'employee', stops: STOPS, at, from });
const BLUE = '#9CB8EF', GOLD = '#E2B765', GREEN = '#7FCF9A', AMBER = '#E9BC6C', CORAL = '#EF9C8C', GREY = '#7C869C';

window.SCENES = [
  {
    id: 'cover', kicker: 'ERS STORIES · EMPLOYEE', title: 'My first report', tone: BLUE, cover: true,
    cast: [{ who: 'employee', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: ['This is the story of an employee filing their first expense report in E R S.']
  },
  {
    id: 'guide', kicker: 'YOUR GUIDE', title: 'Hi, I will walk you through it', tone: CORAL,
    cast: [{ who: 'guide', x: 520, move: 'explain', plate: 'ERS Guide' }, { who: 'employee', x: 1300, move: 'talk', plate: 'Employee' }],
    say: [
      'Hi! I am your E R S guide.',
      'Today we follow our employee, from a client visit all the way to the day Finance clears the report.'
    ]
  },
  {
    id: 'road-start', kicker: 'THE ROAD AHEAD', title: 'Eight stops to a cleared report', tone: BLUE, into: 'fadeblack',
    road: road(0, 0), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Here is the road ahead: eight stops.', 'We start at the client visit.']
  },
  {
    id: 'visit', kicker: 'STOP 1 · THE VISIT', title: 'It starts with a client visit', tone: BLUE, into: 'fadeblack',
    cast: [{ who: 'employee', x: 560, move: 'walk' }],
    props: [
      { kind: 'place', x: 1180, y: 380, text: 'Hospital A' },
      { kind: 'receipt', x: 820, y: 330, rot: -8, text: 'Taxi', amount: '₱350' },
      { kind: 'receipt', x: 960, y: 470, rot: 6, text: 'Lunch', amount: '₱450' },
      { kind: 'receipt', x: 1500, y: 360, rot: -4, text: 'Gas', amount: '₱1,500' }
    ],
    say: [
      'Our employee visits a client, Hospital A.',
      'On the way, they pay for a taxi, a lunch, and gas for the company vehicle.',
      'And they keep every receipt. Finance will need the originals later.'
    ]
  },
  {
    id: 'new-report', kicker: 'STOP 2 · NEW REPORT', title: 'A new report, in a minute', tone: BLUE, into: 'smoothleft',
    cast: [{ who: 'employee', x: 420, move: 'notify' }],
    panel: {
      x: 760, y: 250, w: 900, title: 'New report', tone: BLUE, rows: [
        { t: 'Report type', v: 'Reimbursement' },
        { t: 'Report period', pill: 'This week', tone: BLUE, beat: 1 },
        { t: 'Purpose', v: 'Client visit, Hospital A', beat: 2 },
        { button: 'Create report', tone: BLUE, beat: 2 }
      ]
    },
    say: [
      'Back at the office, or right on the phone, the employee selects New report.',
      'They set the report period. This week is one tap away.',
      'They type the purpose, and select Create report.'
    ]
  },
  {
    id: 'lines', kicker: 'STOP 2 · NEW REPORT', title: 'One line for each expense', tone: BLUE,
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Expense lines', tone: BLUE, rows: [
        { t: 'Transportation · taxi to Hospital A', v: '₱530' },
        { t: 'Meals · lunch', v: '₱450', beat: 1 },
        { t: 'Gas · client visit - company van - ABC 1234', v: '₱1,500', beat: 2 },
        { t: 'Add line, then', pill: 'Same visit, other expense', tone: CORAL, beat: 3 }
      ]
    },
    say: [
      'Each expense is one line. The taxi goes under Transportation, with where from, where to, and the fare. A visit logged in C R M can fill the line in, with From C R M.',
      'The lunch goes under Meals.',
      'Gas for the company vehicle needs the reason, the vehicle model, and the plate number.',
      'A tip: after Add line, select Same visit, other expense, and the next line keeps the date and the place.'
    ]
  },
  {
    id: 'receipts', kicker: 'STOP 3 · RECEIPTS', title: 'Every receipt, attached', tone: BLUE, into: 'smoothleft',
    cast: [{ who: 'employee', x: 420, move: 'notify' }],
    panel: {
      x: 760, y: 250, w: 900, title: 'Receipts', tone: BLUE, rows: [
        { t: 'This file is a', pill: 'Receipt', tone: BLUE, beat: 1 },
        { t: 'Taxi receipt', pill: 'Attached', tone: GREEN, beat: 1 },
        { t: 'Lunch receipt', pill: 'Attached', tone: GREEN, beat: 1 },
        { t: 'This file is a', pill: 'Gas receipt', tone: GOLD, beat: 2 },
        { button: 'Take photo', tone: BLUE }
      ]
    },
    say: [
      'Next, the receipts. Take photo opens the camera right inside E R S.',
      'Before each upload, This file is a tells E R S what the file is.',
      'The gas line needs a file marked Gas receipt, or the report cannot be filed.'
    ]
  },
  {
    id: 'road-file', kicker: 'THE ROAD AHEAD', title: 'Next stop: File', tone: BLUE, into: 'fadeblack',
    road: road(3), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Three stops done. Next, we file the report.']
  },
  {
    id: 'file', kicker: 'STOP 4 · FILE', title: 'Before you file', tone: BLUE, into: 'fadeblack', track: { at: 0, now: true },
    cast: [{ who: 'employee', x: 420, move: 'talk' }],
    panel: {
      x: 760, y: 220, w: 1000, title: 'Before you file', tone: BLUE, rows: [
        { t: '3 expense lines added', pill: 'Ready', tone: GREEN },
        { t: 'Purpose and period set', pill: 'Ready', tone: GREEN },
        { t: 'No signature on file', pill: 'Optional', tone: GREY, beat: 1 },
        { t: 'Approval route: 2 approvers', pill: 'Ready', tone: GREEN, beat: 2 },
        { button: 'File report', tone: BLUE, beat: 3 }
      ]
    },
    say: [
      'Before you file shows what is still missing. Green means ready.',
      'A signature is optional. You can sign the printed R 47 instead.',
      'The approval route shows who will check the report.',
      'Then select File report.'
    ]
  },
  {
    id: 'cutoff', kicker: 'STOP 4 · FILE', title: 'Mind the weekly cutoff', tone: CORAL, track: { at: 0, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'File this expense report?', tone: BLUE, rows: [
        { t: 'Filed before Wednesday 12:00', pill: 'Processed this Friday', tone: GREEN, beat: 1 },
        { t: 'Filed after the cutoff', pill: 'Processed next Friday', tone: AMBER, beat: 2 },
        { button: 'File report', tone: BLUE, beat: 2 }
      ]
    },
    say: [
      'One thing to watch: the weekly cutoff.',
      'File before Wednesday noon, and the report is processed that Friday.',
      'File later, and it waits for the next Friday. E R S tells you before you confirm.'
    ]
  },
  {
    id: 'notify-l1', kicker: 'STOP 4 · FILE', title: 'Level 1 is told right away', tone: GOLD, track: { at: 0 },
    cast: [{ who: 'employee', x: 400, move: 'give' }, { who: 'level1', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'For Approval', tone: GOLD }],
    arrow: { from: 560, to: 1140, y: 520, color: GOLD },
    sms: { x: 1440, y: 230, text: 'A report is waiting for your approval in ERS.' },
    say: [
      'The moment it is filed, the Level 1 signatory gets a text message and an email.',
      'The report now shows For Approval.'
    ]
  },
  {
    id: 'returned', kicker: 'STOP 5 · FIX AND RE-FILE', title: 'Returned, with the reason', tone: AMBER, into: 'smoothleft',
    track: { at: 1, alert: 'Returned' },
    cast: [{ who: 'employee', x: 400, move: 'notify' }],
    sms: { x: 120, y: 230, text: 'Your report was returned: add the receipt number on the Gas line.' },
    panel: {
      x: 760, y: 250, w: 960, title: 'Returned by your approver', tone: AMBER, rows: [
        { t: 'Gas · client visit - company van', pill: 'No receipt no.', tone: AMBER, beat: 1 },
        { t: 'Invoice / OR no.', v: '0012345', beat: 2 },
        { button: 'Re-file report', tone: BLUE, beat: 2 }
      ]
    },
    say: [
      'A text arrives: the report was returned.',
      'On the report, Returned by your approver gives the reason: the gas line has no receipt number.',
      'The employee opens the line, types the Invoice or O R number, and selects Re-file report.',
      'Approval starts again from Level 1.'
    ]
  },
  {
    id: 'lowered', kicker: 'STOP 5 · FIX AND RE-FILE', title: 'A lower amount, with a reason', tone: GOLD,
    track: { at: 1, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'Expense lines', tone: GOLD, receipt: { name: 'Taxi', amount: '₱350.00' }, rows: [
        { t: 'Transportation · taxi', strike: '₱530', v: '₱350', beat: 1 },
        { t: 'Lowered from ₱530.00', pill: 'Wrong amount entered', tone: GOLD, beat: 2 },
        { t: 'Report total', v: '₱2,300', beat: 2 }
      ]
    },
    say: [
      'On the second look, Level 1 spots a typing mistake. The taxi receipt shows 350 pesos, not 530.',
      'Instead of returning the report again, Level 1 lowers that one line.',
      'The employee sees it on the line: lowered from 530 pesos, wrong amount entered.'
    ]
  },
  {
    id: 'road-credited', kicker: 'THE ROAD AHEAD', title: 'Next stop: Credited', tone: BLUE, into: 'fadeblack',
    road: road(5), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Fixed and re-filed. Level 2 gives the final approval, and the report reaches Finance.']
  },
  {
    id: 'credited', kicker: 'STOP 6 · CREDITED', title: 'Credited without delay', tone: GREEN, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 1400, move: 'give' }, { who: 'employee', x: 420, move: 'wave' }],
    props: [{ kind: 'money', x: 900, y: 420, text: '2,300', sub: 'Credited' }],
    arrow: { from: 1240, to: 580, y: 540, color: GREEN },
    say: [
      'Once the report is fully approved, Finance credits the reimbursement without delay.',
      'It does not wait for the paper. But the paper still matters.'
    ]
  },
  {
    id: 'paper', kicker: 'STOP 7 · HAND IN PAPER', title: 'The paper still goes to Finance', tone: GREEN, into: 'smoothleft',
    track: { at: 4, now: true },
    cast: [{ who: 'employee', x: 360, move: 'give' }, { who: 'level1', x: 760, move: 'approve' }, { who: 'finance', x: 1500, move: 'approve' }],
    props: [
      { kind: 'paper', x: 1020, y: 400, text: 'R47', sub: 'Expense report' },
      { kind: 'receipt', x: 1160, y: 470, rot: 8, text: 'Originals', amount: '3', beat: 1 }
    ],
    arrow: { from: 520, to: 1340, y: 560, color: GREEN },
    say: [
      'The employee opens R 47 P D F, prints it, signs it, and has their manager sign it too.',
      'Then hands it to Finance with all the original receipts.',
      'Finance marks the receipts received and clears the report.'
    ]
  },
  {
    id: 'follow-up', kicker: 'STOP 7 · HAND IN PAPER', title: 'Forget the paper, get a reminder', tone: AMBER,
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 1400, move: 'talk' }, { who: 'employee', x: 420, move: 'notify' }],
    sms: { x: 640, y: 250, text: 'Finance is waiting for the signed R47 and original receipts of your report.' },
    arrow: { from: 1240, to: 580, y: 560, color: GREEN },
    say: [
      'Forget the paper, and Finance sends a follow up, to you and to both signatories.',
      'Until the paper arrives, the report cannot be cleared.'
    ]
  },
  {
    id: 'road-help', kicker: 'THE ROAD AHEAD', title: 'Last stop: Get help', tone: BLUE, into: 'fadeblack',
    road: road(7), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['One stop left: where to get help.']
  },
  {
    id: 'help', kicker: 'STOP 8 · GET HELP', title: 'Help is one tap away', tone: CORAL, into: 'fadeblack',
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'Contact IMS', tone: CORAL, rows: [
        { t: 'Report a problem', pill: 'Captures this page', tone: CORAL },
        { t: 'Help', pill: 'Contact IMS', tone: CORAL, beat: 1 },
        { t: 'Answers', pill: 'Text, email and Concerns', tone: GREEN, beat: 2 },
        { button: 'Send to IMS', tone: CORAL, beat: 1 }
      ]
    },
    say: [
      'Stuck on a screen? Select Report a problem at the top. E R S takes a picture of the page and opens the form with it.',
      'Or open Help and select Contact I M S.',
      'The answer comes by text and email, and you can follow it on the Concerns page.'
    ]
  },
  {
    id: 'road-done', kicker: 'THE ROAD BEHIND', title: 'Eight stops, all done', tone: GREEN, into: 'fadeblack',
    road: road(8, 7), cast: [{ who: 'guide', x: 200, move: 'wave' }],
    say: ['Eight stops, all done.']
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Filed, credited, cleared', tone: BLUE, cover: true, into: 'fadeblack',
    cast: [{ who: 'employee', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: [
      'Keep every receipt, file before the cutoff, and hand in the paper.',
      'That is your first report, done right. Thank you for watching.'
    ]
  }
];
