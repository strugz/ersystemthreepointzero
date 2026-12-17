// Expense Verifier story: "Checking the facts". Same made-up report as the other stories (Hospital A; the gas line,
// 1,500, company van, plate ABC 1234). The Finance-asked request is a made-up doubt about the taxi fare.
// Narration stays generic (it goes to Microsoft's voice service).
const STOPS = ['The request', 'Pick up', 'Check the facts', 'Your finding', 'What happens next'];
const road = (at, from) => ({ who: 'verifier', stops: STOPS, at, from });
const GOLD = '#E2B765', GREEN = '#7FCF9A', AMBER = '#E9BC6C', CORAL = '#EF9C8C', TEAL = '#6FC7C0', RED = '#E57373', GREY = '#7C869C';

window.SCENES = [
  {
    id: 'cover', kicker: 'ERS STORIES · EXPENSE VERIFIER', title: 'Checking the facts', tone: TEAL, cover: true,
    cast: [{ who: 'verifier', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: ['This is the story of an Expense Verifier checking the facts in E R S.']
  },
  {
    id: 'guide', kicker: 'YOUR GUIDE', title: 'You check the facts', tone: CORAL,
    cast: [{ who: 'guide', x: 520, move: 'explain', plate: 'ERS Guide' }, { who: 'verifier', x: 1300, move: 'talk', plate: 'Expense Verifier' }],
    say: [
      'Hi! I am your E R S guide.',
      'This time we follow the Expense Verifier, who checks whether certain lines really happened. Verifiers do not approve, and they do not change amounts.'
    ]
  },
  {
    id: 'road-start', kicker: 'THE ROAD AHEAD', title: 'Five stops to a finding', tone: TEAL, into: 'fadeblack',
    road: road(0, 0), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Here is the road ahead: five stops, from a new request to how it ends.']
  },
  {
    id: 'request-auto', kicker: 'STOP 1 · THE REQUEST', title: 'Gas and vehicle lines open one by themselves', tone: TEAL, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'level2', x: 400, move: 'approve' }, { who: 'verifier', x: 1300, move: 'notify' }],
    props: [{ kind: 'doc', x: 760, y: 430, text: 'Gas line', tone: TEAL }],
    arrow: { from: 560, to: 1140, y: 520, color: TEAL },
    sms: { x: 1440, y: 230, text: 'A verification request is waiting for you in ERS.' },
    say: [
      'Requests reach you in two ways. Every Gas line and every Vehicle emergency purchase line opens one by itself, the moment the report is fully approved.',
      'Every verifier gets a text message and an email.'
    ]
  },
  {
    id: 'request-finance', kicker: 'STOP 1 · THE REQUEST', title: 'Or Finance asks about any line', tone: GREEN, into: 'smoothleft',
    track: { at: 3, now: true },
    cast: [{ who: 'finance', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Ask for a line to be verified', tone: GREEN, rows: [
        { t: 'Line', v: 'Transportation · taxi' },
        { t: 'What does Finance doubt?', v: 'The fare looks high for the route', beat: 1 },
        { button: 'Send to verifiers', tone: GREEN, beat: 1 }
      ]
    },
    say: [
      'Or Finance doubts a line, any line, and selects Verify a line.',
      'Finance says what it doubts, and selects Send to verifiers.'
    ]
  },
  {
    id: 'road-pickup', kicker: 'THE ROAD AHEAD', title: 'Next stop: Pick up', tone: TEAL, into: 'fadeblack',
    road: road(1), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Next, taking the request.']
  },
  {
    id: 'pick-up', kicker: 'STOP 2 · PICK UP', title: 'Pick it up, and it is yours', tone: TEAL, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'verifier', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'Verifications', tone: TEAL, rows: [
        { t: 'Open', pill: '1 request', tone: TEAL },
        { t: 'Gas · company van', pill: 'Waiting for a verifier', tone: AMBER },
        { button: 'Pick up', tone: TEAL },
        { t: 'In progress', pill: 'Being verified', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'On the Verifications page, Open lists the requests nobody has picked up yet.',
      'Select Pick up, and the request is yours. It moves to In progress, and reads: Being verified.'
    ]
  },
  {
    id: 'road-check', kicker: 'THE ROAD AHEAD', title: 'Next stop: Check the facts', tone: TEAL, into: 'fadeblack',
    road: road(2), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Now the real work: checking the facts.']
  },
  {
    id: 'check-gas', kicker: 'STOP 3 · CHECK THE FACTS', title: 'A gas line: trip, vehicle, receipt', tone: TEAL, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'verifier', x: 330, move: 'talk' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Verification request · Gas', tone: TEAL, receipt: { name: 'Gas station', amount: '₱1,500.00' }, rows: [
        { t: 'Reason', v: 'Client visit, Hospital A' },
        { t: 'Vehicle', v: 'Company van' },
        { t: 'Plate no.', v: 'ABC 1234' },
        { t: 'Gas receipt', pill: 'Attached', tone: GREEN }
      ]
    },
    say: [
      'For a gas line, check the reason for the trip, the vehicle, its plate number, and the gas receipt.'
    ]
  },
  {
    id: 'check-vehicle', kicker: 'STOP 3 · CHECK THE FACTS', title: 'A vehicle emergency: two documents', tone: CORAL,
    track: { at: 3, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Verification request · Vehicle emergency purchase', tone: TEAL, rows: [
        { t: 'Purchase receipt', pill: 'Attached', tone: GREEN },
        { t: 'Job Order', pill: 'Form R42', tone: GREEN },
        { t: 'Look for', pill: 'A plate, a date or a receipt that does not fit', tone: AMBER, beat: 1 }
      ]
    },
    say: [
      'For a Vehicle emergency purchase, also check the purchase receipt and the Job Order, form R 42.',
      'Look for anything that does not fit: a different plate, a day the vehicle was not out, a receipt for something else.'
    ]
  },
  {
    id: 'not-yours', kicker: 'STOP 3 · CHECK THE FACTS', title: 'What is not your job', tone: CORAL,
    track: { at: 3, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 260, w: 1100, title: 'Not for the verifier', tone: GREY, rows: [
        { t: 'Changing amounts', pill: 'Not possible', tone: GREY },
        { t: 'Approving', pill: 'Not possible', tone: GREY },
        { t: 'Meals and Work With', pill: 'The approvers handle them', tone: GREY, beat: 1 }
      ]
    },
    say: [
      'Keep in mind what is not your job. You cannot change amounts, and you do not approve.',
      'Meals and Work With are not yours either. The approvers handle those.'
    ]
  },
  {
    id: 'road-finding', kicker: 'THE ROAD AHEAD', title: 'Next stop: Your finding', tone: TEAL, into: 'fadeblack',
    road: road(3), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['The facts are checked. Time to say what you found.']
  },
  {
    id: 'finding', kicker: 'STOP 4 · YOUR FINDING', title: 'Verified, with a note, or not', tone: TEAL, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'verifier', x: 330, move: 'approve' }],
    panel: {
      x: 620, y: 240, w: 1100, title: 'Record your finding', tone: TEAL, rows: [
        { t: 'Verified', pill: 'The facts check out', tone: GREEN },
        { t: 'Verified with note', pill: 'Checks out, with something Finance should know', tone: GREEN, beat: 1 },
        { t: 'Not verified', pill: 'Does not check out', tone: RED, beat: 2 },
        { t: 'What did you find?', pill: 'Needed unless Verified', tone: AMBER, beat: 2 },
        { button: 'Record finding', tone: TEAL, beat: 2 }
      ]
    },
    say: [
      'Select Record finding, and pick one. Verified: the facts check out.',
      'Verified with note: it checks out, but Finance should know something.',
      'Or Not verified: it does not check out. Any finding but Verified needs a note, saying what you found.'
    ]
  },
  {
    id: 'road-next', kicker: 'THE ROAD AHEAD', title: 'Last stop: What happens next', tone: TEAL, into: 'fadeblack',
    road: road(4), cast: [{ who: 'guide', x: 200, move: 'explain' }],
    say: ['Last stop: what happens after your finding.']
  },
  {
    id: 'next', kicker: 'STOP 5 · WHAT HAPPENS NEXT', title: 'Finance is told at once', tone: GREEN, into: 'fadeblack',
    track: { at: 3, now: true },
    cast: [{ who: 'guide', x: 300, move: 'explain' }],
    panel: {
      x: 620, y: 250, w: 1100, title: 'After your finding', tone: GREEN, rows: [
        { t: 'Verified, or with note', pill: 'Closed. Finance can clear the report.', tone: GREEN },
        { t: 'Not verified', pill: 'Finance refers it to Level 2', tone: RED, beat: 1 },
        { t: 'Level 2', pill: 'Lets it through, returns or rejects', tone: GOLD, beat: 1 },
        { t: 'My findings', pill: 'Shows how each one ended', tone: TEAL, beat: 2 }
      ]
    },
    say: [
      'Finance is told at once. Verified, with or without a note, closes the request, and Finance can clear the report.',
      'A Not verified finding goes from Finance to Level 2, who lets it through, returns it for correction, or rejects the report.',
      'Under My findings, you can see how each of your requests ended.'
    ]
  },
  {
    id: 'road-done', kicker: 'THE ROAD BEHIND', title: 'Five stops, all done', tone: GREEN, into: 'fadeblack',
    road: road(5, 4), cast: [{ who: 'guide', x: 200, move: 'wave' }],
    say: ['Five stops, all done.']
  },
  {
    id: 'close', kicker: 'THANK YOU', title: 'Check the facts, say what you found', tone: TEAL, cover: true, into: 'fadeblack',
    cast: [{ who: 'verifier', x: 760, move: 'wave' }, { who: 'guide', x: 1160, move: 'wave' }],
    say: [
      'Pick up quickly, check every fact, and record a clear finding.',
      'Thank you for watching.'
    ]
  }
];
