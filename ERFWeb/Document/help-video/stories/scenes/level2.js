// Level 2 story: "The final say". Same made-up report as the other stories: Hospital A, taxi lowered by Level 1 from
// 530 to 350 (Wrong amount entered), lunch 450, gas 1,500; total 2,300. The query side story is a "what if" on the gas
// line. Narration stays generic (it goes to Microsoft's voice service).
const STOPS = ['Your turn', "Level 1's work", 'The final say', 'Stuck at Level 1', 'Queries'];
const road = (at, from) => ({ who: 'level2', stops: STOPS, at, from });
const BLUE = '#9CB8EF', GOLD = '#E2B765', GREEN = '#7FCF9A', AMBER = '#E9BC6C', CORAL = '#EF9C8C', TEAL = '#6FC7C0', RED = '#E57373';

window.SCENES = [
  {
    id: 'cover', kicker: 'ERS STORIES · LEVEL 2', title: 'The final say', tone: GOLD, cover: true,
    cast: [{ who: 'level2', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: ['This is the story of a Level 2 signatory giving the final approval in E R S.']
  },
  {
    id: 'guide', kicker: 'YOUR GUIDE', title: 'You give the final approval', tone: CORAL,
    cast: [{ who: 'guide', x: 520, move: 'explain', plate: 'ERS Guide' }, { who: 'level2', x: 1300, move: 'talk', plate: 'Level 2 approver' }],
    say: [
      'Hi! I am your E R S guide.',
      'This time we follow the Level 2 signatory. After Level 1, they give the final approval, and they decide when something goes wrong.'
    ]
  },
  {
    id: 'road-start', kicker: 'THE ROAD AHEAD', title: 'Five stops to the final say', tone: GOLD, into: 'fadeblack',
    road: road(0, 0), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Here is the road ahead: five stops.']
  },
  {
    id: 'your-turn', kicker: 'STOP 1 · YOUR TURN', title: 'Level 1 approved. Your turn.', tone: GOLD, into: 'fadeblack',
    track: { at: 1, done: true },
    cast: [{ who: 'level1', x: 400, move: 'approve' }, { who: 'level2', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'Level 1 approved', tone: GOLD }],
    arrow: { from: 560, to: 1140, y: 520, color: GOLD },
    sms: { x: 1440, y: 230, text: 'A report is waiting for your final approval in ERS.' },
    say: [
      'Level 1 approves, and the report moves on. The Level 2 signatory gets a text message and an email.',
      'The report is now under To review, on the Approvals page.'
    ]
  },
  {
    id: 'l1-work', kicker: "STOP 2 · LEVEL 1'S WORK", title: 'See what Level 1 already did', tone: GOLD, into: 'smoothleft',
    track: { at: 2, now: true },
    cast: [{ who: 'level2', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Expense lines', tone: GOLD, rows: [
        { t: 'Transportation · taxi', strike: '₱530', v: '₱350' },
        { t: 'Lowered from ₱530.00', pill: 'Wrong amount entered', tone: GOLD },
        { t: 'Meals · lunch', v: '₱450', beat: 1 },
        { t: 'Gas · company van', v: '₱1,500', beat: 1 },
        { t: 'Report total', v: '₱2,300', beat: 1 }
      ]
    },
    say: [
      'Level 2 sees everything Level 1 did. The taxi line was lowered from 530 to 350 pesos, with the reason.',
      'Then check the report the same way Level 1 did: each line beside its receipt, and the Field calendar.'
    ]
  },
  {
    id: 'road-decide', kicker: 'THE ROAD AHEAD', title: 'Next stop: The final say', tone: GOLD, into: 'fadeblack',
    road: road(2), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, the decision that only you can make.']
  },
  {
    id: 'choices', kicker: 'STOP 3 · THE FINAL SAY', title: 'Approve, return or reject', tone: CORAL, into: 'fadeblack',
    track: { at: 2, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Your choices', tone: GOLD, rows: [
        { t: 'Approve', pill: 'Fully approved, on to Finance', tone: GREEN },
        { t: 'Return', pill: 'Fixed and filed again, from Level 1', tone: AMBER, beat: 1 },
        { t: 'Reject', pill: 'Final, with a reason', tone: RED, beat: 2 }
      ]
    },
    say: [
      'You have three choices. Approve, and the report is fully approved and goes to Finance.',
      'Return, with what to fix. The employee fixes it and files again, and approval starts again from Level 1.',
      'Reject only when the report must not be paid at all. It needs a reason, and it is final.'
    ]
  },
  {
    id: 'approve', kicker: 'STOP 3 · THE FINAL SAY', title: 'Fully approved, on to Finance', tone: GREEN,
    track: { at: 2, done: true },
    cast: [{ who: 'level2', x: 400, move: 'approve' }, { who: 'finance', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'Approved', tone: GREEN }],
    arrow: { from: 560, to: 1140, y: 520, color: GREEN },
    say: [
      'Our report checks out. Level 2 selects Approve.',
      'The report is fully approved, and Finance is told right away.'
    ]
  },
  {
    id: 'auto-verify', kicker: 'STOP 3 · THE FINAL SAY', title: 'A gas line opens a verification', tone: TEAL,
    track: { at: 3, now: true },
    cast: [{ who: 'level2', x: 400, move: 'approve' }, { who: 'verifier', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'Gas line', tone: TEAL }],
    arrow: { from: 560, to: 1140, y: 520, color: TEAL },
    sms: { x: 1440, y: 230, text: 'A verification request is waiting for you in ERS.' },
    say: [
      'Because the report has a gas line, your final approval also opens a verification request, by itself.',
      'The Expense Verifier is told. Finance cannot clear the report until the request is closed.'
    ]
  },
  {
    id: 'road-stuck', kicker: 'THE ROAD AHEAD', title: 'Next stop: Stuck at Level 1', tone: GOLD, into: 'fadeblack',
    road: road(3), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['But what if a report never reaches you?']
  },
  {
    id: 'override', kicker: 'STOP 4 · STUCK AT LEVEL 1', title: 'Move a stuck report, with a reason', tone: GOLD, into: 'fadeblack',
    track: { at: 1, now: true },
    cast: [{ who: 'level2', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Approve without the Level 1?', tone: GOLD, rows: [
        { t: 'Level 1', pill: 'Reminders while it waits', tone: AMBER },
        { t: 'You', pill: 'Told when it waits longer still', tone: GOLD },
        { t: 'Why are you approving without the Level 1?', v: 'Level 1 is on leave', beat: 1 },
        { button: 'Override and approve', tone: GOLD, beat: 1 }
      ]
    },
    say: [
      'Sometimes a report sits with Level 1 too long. Level 1 gets reminders, and if it waits longer still, you are told.',
      'If it must move, select Override, say why you are approving without the Level 1, and select Override and approve.'
    ]
  },
  {
    id: 'road-queries', kicker: 'THE ROAD AHEAD', title: 'Last stop: Queries', tone: GOLD, into: 'fadeblack',
    road: road(4), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Last stop: when a verification does not check out.']
  },
  {
    id: 'query', kicker: 'STOP 5 · QUERIES', title: 'What if the gas line does not check out?', tone: TEAL, into: 'fadeblack',
    track: { at: 3, alert: 'Query' },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Verification request · Gas', tone: TEAL, rows: [
        { t: 'Finding', pill: 'Not verified', tone: RED },
        { t: 'Finance', pill: 'Refers it to Level 2', tone: GREEN, beat: 1 },
        { t: 'Status', pill: 'With Level 2 for a decision', tone: RED, beat: 1 },
        { t: 'Where you find it', pill: 'Approvals · Queries', tone: GOLD, beat: 2 }
      ]
    },
    say: [
      'Now a what if. Suppose the verifier cannot confirm the gas line, for example the plate number does not match. The finding is Not verified.',
      'Finance refers it to Level 2. The request now reads: With Level 2 for a decision.',
      'You find it under Queries, on the Approvals page.'
    ]
  },
  {
    id: 'decide', kicker: 'STOP 5 · QUERIES', title: 'Your decision on the query', tone: GOLD,
    track: { at: 3, alert: 'Query' },
    cast: [{ who: 'level2', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Your decision', tone: GOLD, rows: [
        { t: 'Let it through', pill: 'Finance carries on and can clear', tone: GREEN },
        { t: 'Return for correction', pill: 'The employee corrects and re-files', tone: AMBER, beat: 1 },
        { t: 'Reject the report', pill: 'Final', tone: RED, beat: 2 }
      ]
    },
    say: [
      'You decide. Let it through, and Finance carries on and can clear the report.',
      'Return for correction, and the employee corrects and re-files. Approval starts again.',
      'Or reject the report. That is final.'
    ]
  },
  {
    id: 'road-done', kicker: 'THE ROAD BEHIND', title: 'Five stops, all done', tone: GREEN, into: 'fadeblack',
    road: road(5, 4), cast: [{ who: 'guide', x: 200, move: 'wave' }],
    say: ['Five stops, all done.']
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Check, decide, keep it moving', tone: GOLD, cover: true, into: 'fadeblack',
    cast: [{ who: 'level2', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: [
      'Check what Level 1 did, decide with a clear reason, and keep stuck reports moving.',
      'Thank you for watching.'
    ]
  }
];
