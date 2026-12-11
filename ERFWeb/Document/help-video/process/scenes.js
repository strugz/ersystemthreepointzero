// Storyboard of the ERS process video: one entry per scene, drawn by stage.js.
// say: narration pieces (spelled "E R S" for the voice; generic only, it goes to Microsoft's voice service).
// Panel rows come in with narration piece `beat` (default 0).
// cast x is the centre of each person on a 1920 px wide stage. track: 0 Filed, 1 Level 1, 2 Level 2, 3 Finance, 4 Cleared.
// Amounts, places and messages are made up for the video.
window.ERSScenes = [
  {
    id: 'cover', kicker: 'ERS PROCESS', title: 'How a report moves in ERS', tone: '#E2B765', cover: true,
    cast: [
      { who: 'employee', x: 360, move: 'wave' }, { who: 'level1', x: 660, move: 'wave' },
      { who: 'level2', x: 960, move: 'wave' }, { who: 'verifier', x: 1260, move: 'wave' }, { who: 'finance', x: 1560, move: 'wave' }
    ],
    say: [
      'This is how an expense report moves through E R S, from the day it is filed to the day Finance clears it.',
      'Five people handle it along the way.'
    ]
  },
  {
    id: 'cast', kicker: 'THE PEOPLE', title: 'Who handles your report', tone: '#9CB8EF', plates: true,
    cast: [
      { who: 'employee', x: 360, move: 'talk' }, { who: 'level1', x: 660 }, { who: 'level2', x: 960 },
      { who: 'verifier', x: 1260 }, { who: 'finance', x: 1560 }
    ],
    say: [
      'Meet the people who handle your report.',
      'The employee spends the money and files the report.',
      'The Level 1 signatory checks it first.',
      'When the report needs it, the Level 2 signatory gives the final approval.',
      'The Expense Verifier checks the facts on certain lines.',
      'And Finance credits the reimbursement and keeps track of the paper.'
    ]
  },
  {
    id: 'trip', kicker: 'EMPLOYEE', title: 'It starts with a client visit', tone: '#9CB8EF',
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
      'They keep every receipt.'
    ]
  },
  {
    id: 'file', kicker: 'EMPLOYEE', title: 'Filing the report', tone: '#9CB8EF', track: { at: 0, now: true },
    cast: [{ who: 'employee', x: 480, move: 'notify' }],
    panel: {
      x: 880, y: 250, w: 760, title: 'New report · Reimbursement', tone: '#9CB8EF', rows: [
        { t: 'Taxi to Hospital A', v: '₱530', beat: 1 },
        { t: 'Lunch', v: '₱450', beat: 1 },
        { t: 'Gas, company vehicle', v: '₱1,500', beat: 1 },
        { t: '3 receipts attached', pill: 'Photos', tone: '#9CB8EF', beat: 2 },
        { t: 'Before you file', pill: 'Nothing missing', tone: '#7FCF9A', beat: 3 },
        { button: 'File report', tone: '#9CB8EF', beat: 3 }
      ]
    },
    say: [
      'Back at the office, or right on the phone, the employee creates a new report.',
      'Each expense goes on its own line: the date, the category and the amount. A client visit can be filled in from CRM.',
      'Each receipt is photographed and attached.',
      'The Before you file checklist shows nothing is missing, so the employee files the report.'
    ]
  },
  {
    id: 'notify-l1', kicker: 'NOTIFICATION', title: 'Level 1 is told right away', tone: '#E2B765', track: { at: 0 },
    cast: [{ who: 'employee', x: 400, move: 'give' }, { who: 'level1', x: 1300, move: 'notify' }],
    props: [{ kind: 'report', x: 760, y: 430, text: 'Filed' }],
    arrow: { from: 560, to: 1140, y: 520, color: '#E2B765' },
    sms: { x: 1440, y: 230, text: 'A report is waiting for your approval in ERS.' },
    say: [
      'The moment the report is filed, the Level 1 signatory gets a text message and an email.',
      'The report now waits on their Approvals page.'
    ]
  },
  {
    id: 'check', kicker: 'LEVEL 1', title: 'Checking each line beside its receipt', tone: '#E2B765', track: { at: 1, now: true },
    cast: [{ who: 'level1', x: 400, move: 'talk' }],
    panel: {
      x: 720, y: 250, w: 1000, title: 'Check receipts side by side', tone: '#E2B765', receipt: true, rows: [
        { t: 'Taxi to Hospital A', v: '₱530' },
        { t: 'Lunch', v: '₱450', pill: 'OK', tone: '#7FCF9A' },
        { t: 'Gas, company vehicle', v: '₱1,500', pill: 'No receipt no.', tone: '#E9BC6C', beat: 1 }
      ]
    },
    say: [
      'Level 1 opens the report and checks each line beside its receipt: the date, the receipt number and the amount.',
      'Here, the gas line is missing its receipt number.'
    ]
  },
  {
    id: 'return', kicker: 'SIDE STORY · RETURN', title: 'Returned, with what to fix', tone: '#E9BC6C', track: { at: 1, alert: 'Returned' },
    cast: [{ who: 'employee', x: 400, move: 'notify' }, { who: 'level1', x: 1300, move: 'return' }],
    props: [{ kind: 'report', x: 860, y: 430, text: 'Returned', tone: '#E9BC6C' }],
    arrow: { from: 1140, to: 560, y: 520, color: '#E9BC6C' },
    sms: { x: 120, y: 230, text: 'Your report was returned: add the receipt number on the Gas line.' },
    say: [
      'So Level 1 returns the report, saying exactly what must be fixed.',
      'The employee gets a text and an email, fixes the line, and files the report again.',
      'Level 1 is told once more.'
    ]
  },
  {
    id: 'lower', kicker: 'SIDE STORY · LOWER AN AMOUNT', title: 'A lower amount, with a reason', tone: '#E2B765', track: { at: 1, now: true },
    cast: [{ who: 'level1', x: 330, move: 'talk' }, { who: 'employee', x: 1640, move: 'idle' }],
    panel: {
      x: 560, y: 250, w: 920, title: 'Lower this amount · Taxi', tone: '#E2B765',
      receipt: { name: 'Taxi', amount: '₱350.00' }, rows: [
        { t: 'Typed by the employee', v: '₱530' },
        { t: 'Receipt shows', v: '₱350', beat: 1 },
        { t: 'New amount', v: '₱350', beat: 2 },
        { t: 'Reason', pill: 'Wrong amount entered', tone: '#E2B765', beat: 2 },
        { button: 'Save', tone: '#E2B765', beat: 3 }
      ]
    },
    say: [
      'On the second look, Level 1 compares the taxi line with its receipt.',
      'The employee typed 530 pesos, but the receipt shows 350. A simple typing mistake.',
      'Instead of returning the whole report, Level 1 lowers that one line to the receipt amount and gives the reason: wrong amount entered.',
      'The employee sees the new amount and the reason on the report.'
    ]
  },
  {
    id: 'to-l2', kicker: 'LEVEL 1', title: 'Approved, and on to Level 2', tone: '#E2B765', track: { at: 1, done: true },
    cast: [{ who: 'level1', x: 400, move: 'approve' }, { who: 'level2', x: 1300, move: 'notify' }],
    props: [{ kind: 'report', x: 760, y: 430, text: 'Level 1 approved', tone: '#E2B765' }],
    arrow: { from: 560, to: 1140, y: 520, color: '#E2B765' },
    sms: { x: 1440, y: 230, text: 'A report is waiting for your final approval in ERS.' },
    say: [
      'Then Level 1 approves.',
      'When the report needs a second signature, the Level 2 signatory is told by text and email.'
    ]
  },
  {
    id: 'final', kicker: 'LEVEL 2', title: 'The final approval', tone: '#E2B765', track: { at: 2, done: true },
    cast: [{ who: 'level2', x: 400, move: 'approve' }, { who: 'finance', x: 1560, move: 'notify' }],
    panel: {
      x: 680, y: 290, w: 680, title: 'Approvals', tone: '#E2B765', rows: [
        { t: '3 lines checked', pill: 'Taxi lowered', tone: '#E2B765' },
        { t: 'Report total', v: '₱2,300' },
        { button: 'Approve', tone: '#7FCF9A' }
      ]
    },
    say: [
      'Level 2 reviews the report the same way, and gives the final approval.',
      'The report is now fully approved, and it goes straight to Finance.'
    ]
  },
  {
    id: 'credit', kicker: 'FINANCE', title: 'Credited without delay', tone: '#7FCF9A', track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 1400, move: 'give' }, { who: 'employee', x: 420, move: 'wave' }],
    props: [{ kind: 'money', x: 900, y: 420, text: '₱2,300' }],
    arrow: { from: 1240, to: 580, y: 540, color: '#7FCF9A' },
    say: [
      'Once the report is fully approved, Finance credits the reimbursement without delay.',
      'It does not wait for the paper.'
    ]
  },
  {
    id: 'verify-which', kicker: 'SIDE STORY · ONLY FOR GAS OR VEHICLE EMERGENCY', title: 'Only for Gas or Vehicle emergency purchase',
    tone: '#6FC7C0', track: { at: 3, now: true },
    cast: [{ who: 'verifier', x: 400, move: 'talk' }],
    panel: {
      x: 680, y: 260, w: 920, title: 'Lines of this report', tone: '#6FC7C0', rows: [
        { t: 'Gas, company vehicle', pill: 'Verifier checks', tone: '#6FC7C0' },
        { t: 'Vehicle emergency purchase', pill: 'Verifier checks', tone: '#6FC7C0' },
        { t: 'Any line Finance doubts', pill: 'When Finance asks', tone: '#7FCF9A', beat: 2 },
        { t: 'Taxi to Hospital A', pill: 'Not checked', tone: '#7C869C', beat: 3 },
        { t: 'Lunch', pill: 'Not checked', tone: '#7C869C', beat: 3 }
      ]
    },
    say: [
      'The next step happens only when the report has a Gas line or a Vehicle emergency purchase line.',
      'Those lines are for the company vehicle, so the Expense Verifier checks every one of them. A report without them skips this step.',
      'Any other line is checked only when Finance doubts it and asks for a verification.',
      'This report has a gas line, so it goes to the verifier. The taxi and the lunch are not checked.'
    ]
  },
  {
    id: 'verify-open', kicker: 'SIDE STORY · ONLY FOR GAS OR VEHICLE EMERGENCY', title: 'A request opens by itself', tone: '#6FC7C0', track: { at: 3, now: true },
    cast: [{ who: 'level2', x: 400, move: 'approve' }, { who: 'verifier', x: 1300, move: 'notify' }],
    props: [{ kind: 'report', x: 760, y: 430, text: 'Gas line', tone: '#6FC7C0' }],
    arrow: { from: 560, to: 1140, y: 520, color: '#6FC7C0' },
    sms: { x: 1440, y: 230, text: 'A verification request is waiting for you in ERS.' },
    say: [
      'Because of the gas line, when Level 2 gives the final approval, E R S opens a verification request by itself.',
      'Nobody has to ask for it. The Expense Verifier gets a text and an email.'
    ]
  },
  {
    id: 'verify-check', kicker: 'SIDE STORY · ONLY FOR GAS OR VEHICLE EMERGENCY', title: 'Checking the facts', tone: '#6FC7C0', track: { at: 3, now: true },
    cast: [{ who: 'verifier', x: 400, move: 'approve' }],
    panel: {
      x: 680, y: 250, w: 900, title: 'Verification request · Gas', tone: '#6FC7C0', receipt: true, rows: [
        { t: 'Reason', v: 'Client visit' },
        { t: 'Vehicle', v: 'Company van' },
        { t: 'Plate no.', v: 'ABC 1234' },
        { t: 'Gas receipt', pill: 'Attached', tone: '#7FCF9A' },
        { button: 'Pick up', tone: '#6FC7C0' }
      ]
    },
    say: [
      'The verifier picks up the request and checks the facts: the reason for the trip, the vehicle and its plate number, and the gas receipt.',
      'For a Vehicle emergency purchase, the verifier also checks the purchase receipt and the Job Order.'
    ]
  },
  {
    id: 'verify-finding', kicker: 'SIDE STORY · ONLY FOR GAS OR VEHICLE EMERGENCY', title: 'The finding goes to Finance', tone: '#6FC7C0', track: { at: 3, now: true },
    cast: [{ who: 'verifier', x: 400, move: 'give' }, { who: 'finance', x: 1560, move: 'notify' }],
    panel: {
      x: 680, y: 280, w: 700, title: 'Finding', tone: '#6FC7C0', rows: [
        { t: 'Verified', pill: 'This report', tone: '#7FCF9A' },
        { t: 'Verified with note', pill: 'Possible', tone: '#7C869C', beat: 0 },
        { t: 'Not verified', pill: 'Possible', tone: '#7C869C' }
      ]
    },
    say: [
      'Then the verifier records the finding: Verified, Verified with note, or Not verified.',
      'Finance is told at once. The report cannot be cleared until the verification is closed.'
    ]
  },
  {
    id: 'follow', kicker: 'SIDE STORY · FOLLOW UP', title: 'Finance follows up on the paper', tone: '#7FCF9A', track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 1400, move: 'talk' }, { who: 'employee', x: 420, move: 'notify' }],
    sms: { x: 640, y: 250, text: 'Finance is waiting for the signed R47 and original receipts of your report.' },
    arrow: { from: 1240, to: 580, y: 560, color: '#7FCF9A' },
    say: [
      'A few days later, Finance still has not received the paper for this report.',
      'Finance selects Follow up, and the employee and the signatories get a text reminder.'
    ]
  },
  {
    id: 'what-if', kicker: 'WHAT IF', title: 'What if the paper never comes?', tone: '#E9BC6C', track: { at: 3, now: true },
    cast: [{ who: 'employee', x: 330, move: 'idle' }, { who: 'finance', x: 1640, move: 'talk' }],
    panel: {
      x: 600, y: 260, w: 820, title: 'Finance queue', tone: '#7FCF9A', rows: [
        { t: 'Report status', pill: 'Pending', tone: '#E9BC6C', beat: 1 },
        { t: 'Signed R47 and original receipts', pill: 'Not received', tone: '#E9BC6C', beat: 1 },
        { t: 'Clear for payment', pill: 'Not possible yet', tone: '#7C869C', beat: 2 }
      ]
    },
    say: [
      'But what if the employee never hands in the signed R47 and the original receipts?',
      'Then the report stays open in the Finance queue, waiting for the paper.',
      'Finance cannot clear it until the paper arrives.'
    ]
  },
  {
    id: 'finance-can', kicker: 'WHAT IF', title: 'What Finance can do', tone: '#7FCF9A', track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 330, move: 'talk' }],
    panel: {
      x: 600, y: 240, w: 1100, title: 'Report still waiting for paper', tone: '#7FCF9A', rows: [
        { t: 'Follow up', pill: 'Text to employee, Level 1 and Level 2', tone: '#7FCF9A' },
        { t: 'Follow-ups sent', v: '3' },
        { t: 'Aging report', pill: 'Waiting 16 to 30 days', tone: '#E9BC6C', beat: 1 },
        { t: 'Only part of the paper', pill: 'Receipts incomplete, with what is missing', tone: '#E9BC6C', beat: 2 },
        { t: 'Clear for payment', pill: 'Only when the paper is complete', tone: '#7FCF9A', beat: 3 }
      ]
    },
    say: [
      'Finance can follow up as many times as needed. Each follow up texts the employee and both signatories, so the manager knows too, and E R S counts every one.',
      'The aging report lists every open report by how long it has waited since final approval, so late paper stands out.',
      'If only part of the paper arrives, Finance records the receipts as incomplete and writes down what is still missing.',
      'And the report is cleared only when the paper is complete.'
    ]
  },
  {
    id: 'paper', kicker: 'PAPER', title: 'The paper still goes to Finance', tone: '#7FCF9A', track: { at: 4, now: true },
    cast: [{ who: 'employee', x: 360, move: 'give' }, { who: 'level1', x: 760, move: 'approve' }, { who: 'finance', x: 1500, move: 'approve' }],
    props: [
      { kind: 'r47', x: 1020, y: 400 },
      { kind: 'receipt', x: 1160, y: 470, rot: 8, text: 'Originals', amount: '3' }
    ],
    arrow: { from: 520, to: 1340, y: 560, color: '#7FCF9A' },
    say: [
      'So here is the right way. The employee prints the R47, signs it, and has their manager sign it too.',
      'Then hands it to Finance with all the original receipts.',
      'With the verification closed and the paper complete, Finance marks the receipts received and clears the report.',
      'Finance strictly monitors this step, for every report.'
    ]
  },
  {
    id: 'along', kicker: 'ALONG THE WAY', title: 'Nobody has to chase a report', tone: '#9CB8EF',
    cast: [
      { who: 'employee', x: 360, move: 'notify' }, { who: 'level1', x: 660, move: 'notify' },
      { who: 'level2', x: 960, move: 'notify' }, { who: 'verifier', x: 1260, move: 'notify' }, { who: 'finance', x: 1560, move: 'notify' }
    ],
    say: [
      'At every step, the next person is told by text message and email.',
      'When a report waits too long, the signatory who has it gets a daily reminder.',
      'And if anything is unclear, open Help and select Contact IMS.'
    ]
  },
  {
    id: 'one-step', kicker: 'YOUR DEPARTMENT', title: 'Sometimes one signature is enough', tone: '#E2B765',
    track: { at: 3, now: true, skip: [2] },
    cast: [
      { who: 'employee', x: 330, move: 'idle' }, { who: 'level1', x: 800, move: 'approve', plate: 'Level 1 and Level 2' },
      { who: 'finance', x: 1560, move: 'notify' }
    ],
    props: [{ kind: 'report', x: 1180, y: 430, text: 'Approved', tone: '#7FCF9A' }],
    arrow: { from: 960, to: 1400, y: 520, color: '#E2B765' },
    say: [
      'Not every report needs two signatures.',
      'In some departments, one person signs at both Level 1 and Level 2. They approve once, and the report goes straight to Finance.'
    ]
  },
  {
    id: 'scope', kicker: 'YOUR DEPARTMENT', title: 'Set to match your department', tone: '#E2B765',
    cast: [{ who: 'level1', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 240, w: 1060, title: 'Scope · who signs for whom', tone: '#E2B765', rows: [
        { t: 'Department A', pill: 'Level 1 and Level 2: two people', tone: '#E2B765' },
        { t: 'Department B', pill: 'Level 1 and Level 2: same person', tone: '#E2B765' },
        { t: 'Department B reports', pill: 'One approval', tone: '#7FCF9A', beat: 1 },
        { t: 'Same route as your paper expense report', pill: 'Your department', tone: '#7FCF9A', beat: 2 }
      ]
    },
    say: [
      'The System Administrator sets this on the Scope page: who signs for each department, at Level 1 and at Level 2.',
      'When the same person holds both levels, E R S asks them only once.',
      'So E R S follows the same route your department\'s expense report took on paper. It only moves faster, online.'
    ]
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Filed, approved, credited, cleared', tone: '#E2B765', cover: true,
    cast: [
      { who: 'employee', x: 360, move: 'wave' }, { who: 'level1', x: 660, move: 'wave' },
      { who: 'level2', x: 960, move: 'wave' }, { who: 'verifier', x: 1260, move: 'wave' }, { who: 'finance', x: 1560, move: 'wave' }
    ],
    say: [
      'That is the whole journey: filed, checked, approved, credited, and cleared.',
      'File on time, keep your receipts, and hand them to Finance.',
      'Thank you for watching.'
    ]
  }
];
