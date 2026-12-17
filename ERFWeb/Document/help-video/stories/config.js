// ERS role stories: everything app-specific, shared by every story. Loaded first by every page and by make_video.py.
// One story per role (scenes/<story>.js); `stories` below names each one's video file.
window.VIDEO = {
  app: {
    name: 'Expense Report System',
    short: 'ERS',
    docLabel: 'EXPENSE REPORT',
    currency: '₱'
  },
  spelled: { 'E R S': 'ERS', 'I M S': 'IMS', 'C R M': 'CRM', 'S M S': 'SMS', 'R 47': 'R47', 'C S V': 'CSV', 'P D F': 'PDF', 'O R': 'OR', 'M D M P I': 'MDMPI' },

  palette: {
    bg: '#0B101C', floor: '#111827', card: '#18213A', ink: '#F0F4FF', ink2: '#A3ABBD', muted: '#7C869C',
    line: '#2A3556', accent: '#E2B765', ok: '#7FCF9A', warn: '#E9BC6C'
  },

  // The app's Ledger E (AppErsMark), with tile/part classes for the opening.
  logo: '<svg viewBox="0 0 64 64"><rect class="tile" width="64" height="64" rx="15" fill="#16294a" stroke="#2C4372" stroke-width="0.8"/>' +
    '<g fill="#fff"><rect class="part" x="16" y="15" width="8" height="34" rx="1.5"/><rect class="part" x="16" y="15" width="32" height="8" rx="1.5"/>' +
    '<rect class="part" x="16" y="41" width="32" height="8" rx="1.5"/></g>' +
    '<rect class="part" x="28" y="28" width="16" height="8" rx="1.5" fill="#e2b765"/></svg>',
  logoRadius: 15,

  // The five people of the ERS Process video, unchanged, plus the System Administrator and the Guide who explains.
  roles: {
    employee: {
      label: 'Employee', tag: 'E', note: 'Spends, files, hands in the paper', role: '#9CB8EF',
      shirt: '#9CB8EF', shade: '#7E9BD6', pants: '#2B3550',
      skin: '#C68B59', skinShade: '#AD7447', hair: '#1E1814', hairStyle: 'short',
      top: 'tee', left: 'folder', right: 'phone'
    },
    level1: {
      label: 'Level 1 approver', tag: 'L1', note: 'Checks first', role: '#E2B765',
      shirt: '#E2B765', shade: '#C4973F', pants: '#3A3346',
      skin: '#D9A066', skinShade: '#BF8650', hair: '#2A1F1A', hairStyle: 'ponytail',
      top: 'polo', right: 'tablet'
    },
    level2: {
      label: 'Level 2 approver', tag: 'L2', note: 'Gives the final approval', role: '#E2B765',
      shirt: '#A97B2E', shade: '#8A6222', inner: '#F3E9D2', tie: '#2B3A67', pants: '#262B3A',
      skin: '#B97A4E', skinShade: '#9E6440', hair: '#4A4642', hairStyle: 'sidepart', glasses: true,
      top: 'blazer', right: 'pen', card: 'pocket'
    },
    verifier: {
      label: 'Expense Verifier', tag: 'V', note: 'Checks the facts on some lines', role: '#6FC7C0',
      shirt: '#6FC7C0', shade: '#53AAA3', vest: '#3B8C86', pants: '#26323F',
      skin: '#E0AC7C', skinShade: '#C79264', hair: '#3A2416', hairStyle: 'bob',
      top: 'vest', right: 'magnifier'
    },
    finance: {
      label: 'Finance', tag: 'F', note: 'Credits, follows up, clears', role: '#7FCF9A',
      shirt: '#7FCF9A', shade: '#5FB17D', inner: '#EAF6EE', pants: '#2C3344',
      skin: '#A8693F', skinShade: '#8E5734', hair: '#191512', hairStyle: 'bun', glasses: true,
      top: 'cardigan', right: 'calculator'
    },
    admin: {
      label: 'System Administrator', tag: 'SA', note: 'Sets up users, scope, rates, rules', role: '#B79CF0',
      shirt: '#B79CF0', shade: '#957AD4', pants: '#2A2840',
      skin: '#C98E60', skinShade: '#B07750', hair: '#2B2220', hairStyle: 'short',
      top: 'hoodie', right: 'laptop'
    },
    guide: {
      label: 'ERS Guide', tag: 'G', note: 'Explains every step', role: '#EF9C8C',
      shirt: '#EF9C8C', shade: '#D07E6E', pants: '#2B3550',
      skin: '#D9A57A', skinShade: '#C08A60', hair: '#4A2E1E', hairStyle: 'curly', headset: true,
      top: 'tee', right: 'pointer', card: 'pocket'
    }
  },

  stops: [['Filed', '#9CB8EF'], ['Level 1', '#E2B765'], ['Level 2', '#E2B765'], ['Finance', '#7FCF9A'], ['Cleared', '#7FCF9A']],

  // One video per story; make_video.py --story <key> builds scenes/<key>.js into out/<key> and this file.
  // ready: true puts a finished story in the deck's Story menu and lets #<key> links open it.
  stories: {
    employee: { label: 'Employee', ready: true, title: 'My first report', output: '../../ERS Story - Employee.mp4' },
    level1: { label: 'Level 1', ready: true, title: 'A report is waiting for you', output: '../../ERS Story - Level 1.mp4' },
    level2: { label: 'Level 2', ready: true, title: 'The final say', output: '../../ERS Story - Level 2.mp4' },
    verifier: { label: 'Expense Verifier', ready: true, title: 'Checking the facts', output: '../../ERS Story - Expense Verifier.mp4' },
    finance: { label: 'Finance', ready: true, title: 'From approved to cleared', output: '../../ERS Story - Finance.mp4' },
    admin: { label: 'System Administrator', ready: true, title: 'Setting the rules of the road', output: '../../ERS Story - System Administrator.mp4' }
  },

  video: {
    output: '../../ERS Story.mp4',
    music: '',
    voice: 'en-US-AndrewNeural',
    rate: '-6%',
    intro: 9.6,
    port: 9341
  }
};
