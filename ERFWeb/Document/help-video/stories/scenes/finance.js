// Finance story: "From approved to cleared". Same made-up report as the other stories: Hospital A, total 2,300 after
// Level 1 lowered the taxi; the gas line opened a verification at final approval. The query is the Level 2 story's
// "what if". Narration stays generic (it goes to Microsoft's voice service).
const STOPS = ['Approved', 'Credit', 'Doubts', 'The paper', 'Follow up', 'Clear'];
const road = (at, from) => ({ who: 'finance', stops: STOPS, at, from });
const BLUE = '#9CB8EF', GOLD = '#E2B765', GREEN = '#7FCF9A', AMBER = '#E9BC6C', CORAL = '#EF9C8C', TEAL = '#6FC7C0', RED = '#E57373', GREY = '#7C869C';

window.SCENES = [
  {
    id: 'cover', kicker: 'ERS STORIES · FINANCE', title: 'From approved to cleared', tone: GREEN, cover: true,
    cast: [{ who: 'finance', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: ['This is the story of Finance taking a report from approved to cleared in E R S.']
  },
  {
    id: 'guide', kicker: 'YOUR GUIDE', title: 'You close the loop', tone: CORAL,
    cast: [{ who: 'guide', x: 520, move: 'explain', plate: 'ERS Guide' }, { who: 'finance', x: 1300, move: 'talk', plate: 'Finance' }],
    say: [
      'Hi! I am your E R S guide.',
      'This time we follow Finance, who credits the reimbursement, watches the paper, and clears the report.'
    ]
  },
  {
    id: 'road-start', kicker: 'THE ROAD AHEAD', title: 'Six stops to a cleared report', tone: GREEN, into: 'fadeblack',
    road: road(0, 0), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Here is the road ahead: six stops.']
  },
  {
    id: 'approved', kicker: 'STOP 1 · APPROVED', title: 'A fully approved report arrives', tone: GREEN, into: 'fadeblack',
    track: { at: 2, done: true },
    cast: [{ who: 'level2', x: 400, move: 'approve' }, { who: 'finance', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'Approved', tone: GREEN }],
    arrow: { from: 560, to: 1140, y: 520, color: GREEN },
    say: ['Level 2 gives the final approval, and Finance is told right away.']
  },
  {
    id: 'queue', kicker: 'STOP 1 · APPROVED', title: 'The Finance queue', tone: GREEN, into: 'smoothleft',
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Finance queue', tone: GREEN, rows: [
        { t: 'Employee · Client visit, Hospital A', v: '₱2,300' },
        { t: 'Receipts', pill: 'Receipts not yet received', tone: AMBER },
        { t: 'Filed after the weekly cutoff', pill: 'Late', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'Every fully approved report lands in the Finance queue: approved reports waiting for their original receipts.',
      'When the cutoff rule flags late reports, a report filed after the weekly cutoff shows Late, so you know which Friday it belongs to.'
    ]
  },
  {
    id: 'road-credit', kicker: 'THE ROAD AHEAD', title: 'Next stop: Credit', tone: GREEN, into: 'fadeblack',
    road: road(1), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, the part the employee waits for.']
  },
  {
    id: 'credit', kicker: 'STOP 2 · CREDIT', title: 'Credited without delay', tone: GREEN, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 1400, move: 'give' }, { who: 'employee', x: 420, move: 'wave' }],
    props: [{ kind: 'money', x: 900, y: 420, text: '2,300', sub: 'Credited' }],
    arrow: { from: 1240, to: 580, y: 540, color: GREEN },
    say: [
      'Finance credits the reimbursement without delay. It does not wait for the paper.',
      'The paper is tracked on its own, and it decides when the report is cleared.'
    ]
  },
  {
    id: 'road-doubts', kicker: 'THE ROAD AHEAD', title: 'Next stop: Doubts', tone: GREEN, into: 'fadeblack',
    road: road(2), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, what to do when a line needs a closer look.']
  },
  {
    id: 'doubts', kicker: 'STOP 3 · DOUBTS', title: 'Verifications come first', tone: CORAL, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Verifications on this report', tone: TEAL, rows: [
        { t: 'Gas · company van', pill: 'Being verified', tone: AMBER },
        { t: 'Clear for payment', pill: 'After the verification is resolved', tone: GREY },
        { t: 'Any line you doubt', pill: 'Verify a line', tone: TEAL, beat: 1 }
      ]
    },
    say: [
      'Because of the gas line, a verification request opened by itself at final approval. Until it is closed, the report cannot be cleared.',
      'If you doubt any other line, select Verify a line, say what you doubt, and send it to the verifiers.'
    ]
  },
  {
    id: 'query', kicker: 'STOP 3 · DOUBTS', title: 'Not verified? Level 2 decides', tone: GOLD,
    track: { at: 3, alert: 'Query' },
    cast: [{ who: 'finance', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Query the Level 2 Signatory', tone: GOLD, rows: [
        { t: 'Finding', pill: 'Not verified', tone: RED },
        { t: 'What should Level 2 decide?', v: 'The plate no. does not match' },
        { button: 'Send query', tone: GOLD },
        { t: 'Level 2', pill: 'Lets it through, returns or rejects', tone: GOLD, beat: 1 },
        { t: 'Verified, or with note', pill: 'Closes by itself', tone: GREEN, beat: 1 }
      ]
    },
    say: [
      'When a verifier finds a line Not verified, you send it to Level 2 with Query the Level 2 Signatory.',
      'Level 2 lets it through, returns it for correction, or rejects the report. A Verified finding needs nothing from you: it closes by itself.'
    ]
  },
  {
    id: 'road-paper', kicker: 'THE ROAD AHEAD', title: 'Next stop: The paper', tone: GREEN, into: 'fadeblack',
    road: road(3), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, the paper.']
  },
  {
    id: 'paper', kicker: 'STOP 4 · THE PAPER', title: 'The R47 and the original receipts', tone: GREEN, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'employee', x: 360, move: 'give' }, { who: 'finance', x: 1500, move: 'approve' }],
    props: [
      { kind: 'paper', x: 900, y: 400, text: 'R47', sub: 'Expense report' },
      { kind: 'receipt', x: 1060, y: 470, rot: 8, text: 'Originals', amount: '3' }
    ],
    arrow: { from: 520, to: 1340, y: 560, color: GREEN },
    say: [
      'The employee brings the R 47, signed by them and their manager, with all the original receipts.',
      'Finance selects Receipts, and records what arrived.'
    ]
  },
  {
    id: 'receipts', kicker: 'STOP 4 · THE PAPER', title: 'Record what really arrived', tone: CORAL,
    track: { at: 3, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Record receipts', tone: GREEN, rows: [
        { t: 'Receipts received', pill: 'Once, and cannot be undone', tone: GREEN },
        { t: 'Receipts incomplete', pill: 'Which receipts are missing?', tone: AMBER, beat: 1 },
        { t: 'Receipts not yet received', pill: 'Still waiting', tone: GREY, beat: 1 }
      ]
    },
    say: [
      'Receipts received is recorded once, and cannot be undone. So check the paper first.',
      'If only part of it arrived, choose Receipts incomplete, and write which receipts are missing.'
    ]
  },
  {
    id: 'road-follow', kicker: 'THE ROAD AHEAD', title: 'Next stop: Follow up', tone: GREEN, into: 'fadeblack',
    road: road(4), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['But what if the paper is late?']
  },
  {
    id: 'follow-up', kicker: 'STOP 5 · FOLLOW UP', title: 'Late paper? Follow up.', tone: AMBER, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 1400, move: 'talk' }, { who: 'employee', x: 420, move: 'notify' }],
    sms: { x: 640, y: 250, text: 'Finance is waiting for the signed R47 and original receipts of your report.' },
    arrow: { from: 1240, to: 580, y: 560, color: GREEN },
    say: [
      'Select Follow up. The employee and both signatories get a text message, so the manager knows too, and E R S counts every follow up.'
    ]
  },
  {
    id: 'aging', kicker: 'STOP 5 · FOLLOW UP', title: 'Aging shows what waits too long', tone: GREEN,
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Aging', tone: GREEN, rows: [
        { t: 'Open reports', pill: 'By days since final approval', tone: GREEN },
        { t: 'Follow-ups sent', v: '3' },
        { t: 'Export aging', pill: 'CSV or PDF', tone: GREEN, beat: 1 }
      ]
    },
    say: [
      'The Aging card at the top of the queue sorts open reports by days since final approval, so late paper stands out.',
      'You can export it as C S V or P D F.'
    ]
  },
  {
    id: 'road-clear', kicker: 'THE ROAD AHEAD', title: 'Last stop: Clear', tone: GREEN, into: 'fadeblack',
    road: road(5), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Last stop: clearing the report.']
  },
  {
    id: 'clear', kicker: 'STOP 6 · CLEAR', title: 'Clear for payment', tone: GREEN, into: 'fadeblack',
    track: { at: 4, now: true },
    cast: [{ who: 'finance', x: 330, move: 'approve' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Clear this report for payment?', tone: GREEN, rows: [
        { t: 'Receipts', pill: 'Receipts received', tone: GREEN },
        { t: 'Verification', pill: 'Closed', tone: GREEN },
        { t: 'Remarks (optional)', v: '' },
        { button: 'Clear for payment', tone: GREEN, beat: 1 }
      ]
    },
    say: [
      'With the receipts received and every verification closed, Clear for payment appears.',
      'Select it, and the report is cleared. The journey is complete.'
    ]
  },
  {
    id: 'desk', kicker: 'ALSO ON YOUR DESK', title: 'Three more Finance pages', tone: CORAL,
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Finance pages', tone: GREEN, rows: [
        { t: 'Meal claims', pill: 'Who claimed which meal, each day', tone: GREEN },
        { t: 'Signatures', pill: 'Approve the R47 signature images', tone: GREEN, beat: 1 },
        { t: 'Budgets', pill: 'Spending against each cost center', tone: GREEN, beat: 2 }
      ]
    },
    say: [
      'Finance has three more pages. Meal claims shows who claimed which meal, day by day.',
      'Signatures is where Finance approves the signature images that print on the R 47. Nobody approves their own.',
      'And Budgets shows each department\'s spending against its yearly budget. It is for monitoring only, and never blocks a report.'
    ]
  },
  {
    id: 'road-done', kicker: 'THE ROAD BEHIND', title: 'Six stops, all done', tone: GREEN, into: 'fadeblack',
    road: road(6, 5), cast: [{ who: 'guide', x: 200, move: 'wave' }],
    say: ['Six stops, all done.']
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Credit fast, watch the paper, clear', tone: GREEN, cover: true, into: 'fadeblack',
    cast: [{ who: 'finance', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: [
      'Credit without delay, follow up on late paper, and clear only when the paper is complete.',
      'Thank you for watching.'
    ]
  }
];
