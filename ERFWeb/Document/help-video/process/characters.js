// ERS process video cast: one flat SVG person per role, animated by CSS classes in characters.css.
// person(role) returns an <svg>; add a class (walk, wave, talk, approve, return, notify, give) to animate it.
(function () {
  const DARK = '#1A1D29';

  const ROLES = {
    employee: {
      label: 'Employee', tag: 'E', role: '#9CB8EF',
      shirt: '#9CB8EF', shade: '#7E9BD6', pants: '#2B3550',
      skin: '#C68B59', skinShade: '#AD7447', hair: '#1E1814', hairStyle: 'short',
      top: 'tee', left: 'folder', right: 'phone'
    },
    level1: {
      label: 'Level 1 approver', tag: 'L1', role: '#E2B765',
      shirt: '#E2B765', shade: '#C4973F', pants: '#3A3346',
      skin: '#D9A066', skinShade: '#BF8650', hair: '#2A1F1A', hairStyle: 'ponytail',
      top: 'polo', right: 'tablet'
    },
    level2: {
      label: 'Level 2 approver', tag: 'L2', role: '#E2B765',
      shirt: '#A97B2E', shade: '#8A6222', inner: '#F3E9D2', tie: '#2B3A67', pants: '#262B3A',
      skin: '#B97A4E', skinShade: '#9E6440', hair: '#4A4642', hairStyle: 'sidepart', glasses: true,
      top: 'blazer', right: 'pen', card: 'pocket'
    },
    verifier: {
      label: 'Expense Verifier', tag: 'V', role: '#6FC7C0',
      shirt: '#6FC7C0', shade: '#53AAA3', vest: '#3B8C86', pants: '#26323F',
      skin: '#E0AC7C', skinShade: '#C79264', hair: '#3A2416', hairStyle: 'bob',
      top: 'vest', right: 'magnifier'
    },
    finance: {
      label: 'Finance', tag: 'F', role: '#7FCF9A',
      shirt: '#7FCF9A', shade: '#5FB17D', inner: '#EAF6EE', pants: '#2C3344',
      skin: '#A8693F', skinShade: '#8E5734', hair: '#191512', hairStyle: 'bun', glasses: true,
      top: 'cardigan', right: 'calculator'
    }
  };

  const HAIR_BACK = {
    ponytail: c => `<g transform="rotate(-14 136 104)"><ellipse cx="136" cy="108" rx="12" ry="28" fill="${c}"/></g>
      <rect x="128" y="78" width="10" height="8" rx="3" fill="#C0504D" transform="rotate(-14 133 82)"/>`,
    bob: c => `<path d="M60 92 Q58 46 100 46 Q142 46 140 92 L140 120 Q130 126 122 118 L78 118 Q70 126 60 120Z" fill="${c}"/>`,
    bun: c => `<circle cx="100" cy="46" r="15" fill="${c}"/>`
  };

  const HAIR_FRONT = {
    short: c => `<path d="M64 92 Q60 50 100 49 Q140 50 136 92 Q132 74 120 70 L117 61 L108 69 L99 59 L90 69 L80 62 L77 73 Q68 79 64 92Z" fill="${c}"/>`,
    ponytail: c => `<path d="M65 92 Q61 51 100 51 Q139 51 135 92 Q127 68 100 66 Q79 66 65 92Z" fill="${c}"/>`,
    sidepart: c => `<path d="M64 90 Q61 49 102 49 Q139 51 136 88 Q131 66 111 63 Q93 72 76 70 Q68 77 64 90Z" fill="${c}"/>
      <path d="M111 63 Q118 58 128 62" stroke="#6A655F" stroke-width="2" fill="none" stroke-linecap="round"/>`,
    bob: c => `<path d="M64 88 Q64 52 100 52 Q136 52 136 88 Q122 70 104 72 Q83 63 64 88Z" fill="${c}"/>`,
    bun: c => `<path d="M65 90 Q63 53 100 53 Q137 53 135 90 Q124 68 100 68 Q76 68 65 90Z" fill="${c}"/>`
  };

  function torso(r) {
    const base = 'M60 156 Q60 138 80 136 L120 136 Q140 138 140 156 L136 240 L64 240 Z';
    switch (r.top) {
      case 'polo':
        return `<path d="${base}" fill="${r.shirt}"/>
          <path d="M86 136 L100 146 L91 155Z M114 136 L100 146 L109 155Z" fill="${r.shade}"/>
          <path d="M100 146 L100 172" stroke="${r.shade}" stroke-width="2"/>
          <circle cx="100" cy="156" r="2" fill="${r.shade}"/><circle cx="100" cy="166" r="2" fill="${r.shade}"/>`;
      case 'blazer':
        return `<path d="${base}" fill="${r.shirt}"/>
          <path d="M88 136 L100 178 L112 136Z" fill="${r.inner}"/>
          <path d="M97 140 L103 140 L105 170 L100 178 L95 170Z" fill="${r.tie}"/>
          <path d="M86 136 L100 180 L82 162Z M114 136 L100 180 L118 162Z" fill="${r.shade}"/>
          <circle cx="100" cy="198" r="2.6" fill="${r.shade}"/><circle cx="100" cy="216" r="2.6" fill="${r.shade}"/>`;
      case 'vest':
        return `<path d="${base}" fill="${r.shirt}"/>
          <path d="M90 136 L100 150 L110 136Z" fill="${r.skinShade}"/>
          <path d="M61 152 Q63 139 82 137 L96 176 L96 240 L64 240Z M139 152 Q137 139 118 137 L104 176 L104 240 L136 240Z" fill="${r.vest}"/>
          <rect x="70" y="200" width="18" height="12" rx="2" fill="none" stroke="#2C6B66" stroke-width="2"/>
          <rect x="112" y="200" width="18" height="12" rx="2" fill="none" stroke="#2C6B66" stroke-width="2"/>`;
      case 'cardigan':
        return `<path d="${base}" fill="${r.inner}"/>
          <path d="M88 136 Q100 146 112 136" stroke="#C9DED0" stroke-width="2" fill="none"/>
          <path d="M60 156 Q60 138 80 136 L90 136 L97 240 L64 240Z M140 156 Q140 138 120 136 L110 136 L103 240 L136 240Z" fill="${r.shirt}"/>
          <circle cx="93" cy="180" r="2.4" fill="${r.shade}"/><circle cx="94" cy="200" r="2.4" fill="${r.shade}"/><circle cx="95" cy="220" r="2.4" fill="${r.shade}"/>`;
      default:
        return `<path d="${base}" fill="${r.shirt}"/>
          <path d="M87 136 Q100 150 113 136" stroke="${r.shade}" stroke-width="3" fill="${r.skinShade}"/>`;
    }
  }

  function idCard(r) {
    if (r.card === 'pocket') {
      return `<g class="idcard"><rect x="112" y="184" width="20" height="25" rx="3" fill="#F7F8FC"/>
        <rect x="112" y="184" width="20" height="7" rx="2" fill="${r.role}"/>
        <text x="122" y="203" font-size="9" font-weight="700" text-anchor="middle" fill="${DARK}" font-family="Arial">${r.tag}</text></g>`;
    }
    return `<g class="idcard"><path d="M89 138 L102 186 M111 138 L108 186" stroke="#2B3550" stroke-width="2" fill="none"/>
      <rect x="93" y="184" width="24" height="30" rx="3" fill="#F7F8FC"/>
      <rect x="93" y="184" width="24" height="8" rx="2" fill="${r.role}"/>
      <text x="105" y="207" font-size="10" font-weight="700" text-anchor="middle" fill="${DARK}" font-family="Arial">${r.tag}</text></g>`;
  }

  const PROPS = {
    folder: () => `<g class="prop folder"><rect x="30" y="212" width="28" height="34" rx="2" fill="#F0D48A"/>
      <rect x="30" y="208" width="12" height="6" rx="1" fill="#F0D48A"/>
      <path d="M35 222 L53 222 M35 229 L53 229 M35 236 L47 236" stroke="#B89A4E" stroke-width="2"/></g>`,
    phone: () => `<g class="prop"><rect x="136" y="212" width="15" height="26" rx="3" fill="${DARK}"/>
      <rect x="138" y="215" width="11" height="18" rx="1" fill="#9CB8EF"/></g>`,
    tablet: () => `<g class="prop" transform="rotate(8 155 220)"><rect x="140" y="198" width="30" height="40" rx="4" fill="${DARK}"/>
      <rect x="143" y="202" width="24" height="31" rx="1" fill="#F3E3C0"/>
      <path d="M147 209 L163 209 M147 215 L163 215 M147 221 L157 221" stroke="#C4973F" stroke-width="2"/></g>`,
    pen: () => `<g class="prop"><path d="M143 234 L152 208" stroke="${DARK}" stroke-width="4" stroke-linecap="round"/>
      <path d="M151 211 L153 205" stroke="#E2B765" stroke-width="4" stroke-linecap="round"/></g>`,
    magnifier: () => `<g class="prop"><path d="M143 234 L152 216" stroke="#3B3F4F" stroke-width="5" stroke-linecap="round"/>
      <circle cx="158" cy="204" r="13" fill="rgba(255,255,255,.35)" stroke="#2B3550" stroke-width="4"/></g>`,
    calculator: () => `<g class="prop"><rect x="135" y="206" width="24" height="32" rx="3" fill="#2B3550"/>
      <rect x="138" y="209" width="18" height="7" rx="1" fill="#BFE8CC"/>
      ${[0, 1, 2].map(row => [0, 1, 2].map(col => `<rect x="${139 + col * 6}" y="${220 + row * 5.5}" width="4" height="3.5" rx="1" fill="#9AA3B8"/>`).join('')).join('')}</g>`
  };

  const BUBBLES = `
    <g class="bubble b-ok"><circle cx="148" cy="12" r="20" fill="#7FCF9A"/><path d="M134 26 L128 38 L142 30Z" fill="#7FCF9A"/>
      <path d="M139 12 L146 19 L158 5" stroke="#fff" stroke-width="4.5" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>
    <g class="bubble b-back"><circle cx="148" cy="12" r="20" fill="#E9BC6C"/><path d="M134 26 L128 38 L142 30Z" fill="#E9BC6C"/>
      <path d="M157 18 Q157 4 144 5 L139 5 M144 -1 L138 5 L144 11" stroke="${DARK}" stroke-width="3.5" fill="none" stroke-linecap="round" stroke-linejoin="round"/></g>
    <g class="bubble b-msg"><circle cx="148" cy="12" r="20" fill="#9CB8EF"/><path d="M134 26 L128 38 L142 30Z" fill="#9CB8EF"/>
      <rect x="137" y="4" width="22" height="16" rx="2" fill="#fff"/><path d="M137 5 L148 14 L159 5" stroke="#7E9BD6" stroke-width="2" fill="none"/></g>`;

  function person(key, opts) {
    const r = ROLES[key];
    const o = opts || {};
    const back = HAIR_BACK[r.hairStyle] ? HAIR_BACK[r.hairStyle](r.hair) : '';
    const glasses = r.glasses ? `<g fill="rgba(255,255,255,.08)" stroke="${DARK}" stroke-width="2.5">
        <rect x="77" y="82" width="21" height="16" rx="6"/><rect x="102" y="82" width="21" height="16" rx="6"/></g>
        <path d="M98 89 L102 89" stroke="${DARK}" stroke-width="2.5"/>` : '';
    return `<svg class="p ${o.cls || ''}" data-role="${key}" viewBox="0 -40 200 400" style="--d:${o.delay || 0}s" role="img" aria-label="${r.label}">
  <ellipse class="shadow" cx="100" cy="342" rx="46" ry="7" fill="#000" opacity=".3"/>
  <g class="body">
    <g class="leg leg-l"><rect x="70" y="230" width="26" height="106" rx="10" fill="${r.pants}"/><ellipse cx="81" cy="338" rx="16" ry="8" fill="${DARK}"/></g>
    <g class="leg leg-r"><rect x="104" y="230" width="26" height="106" rx="10" fill="${r.pants}"/><ellipse cx="119" cy="338" rx="16" ry="8" fill="${DARK}"/></g>
    <g class="arm arm-l"><rect x="48" y="142" width="18" height="88" rx="9" fill="${r.shirt}"/>
      ${r.left ? PROPS[r.left]() : ''}<circle cx="57" cy="234" r="9.5" fill="${r.skin}"/></g>
    <rect x="91" y="116" width="18" height="24" fill="${r.skinShade}"/>
    ${torso(r)}
    ${idCard(r)}
    <g class="arm arm-r"><rect x="134" y="142" width="18" height="88" rx="9" fill="${r.shirt}"/>
      ${r.right ? PROPS[r.right]() : ''}<circle cx="143" cy="234" r="9.5" fill="${r.skin}"/></g>
    <g class="head">
      ${back}
      <circle cx="66" cy="94" r="7" fill="${r.skinShade}"/><circle cx="134" cy="94" r="7" fill="${r.skinShade}"/>
      <circle cx="100" cy="88" r="34" fill="${r.skin}"/>
      ${HAIR_FRONT[r.hairStyle](r.hair)}
      <path d="M82 77 Q88 73 94 77 M106 77 Q112 73 118 77" stroke="${r.hair}" stroke-width="3" fill="none" stroke-linecap="round"/>
      <g class="eyes"><ellipse cx="88" cy="90" rx="3.6" ry="4.4" fill="${DARK}"/><ellipse cx="112" cy="90" rx="3.6" ry="4.4" fill="${DARK}"/>
        <circle cx="89.2" cy="88.6" r="1.1" fill="#fff"/><circle cx="113.2" cy="88.6" r="1.1" fill="#fff"/></g>
      ${glasses}
      <path d="M100 94 Q96.5 100 101 101" stroke="${r.skinShade}" stroke-width="2.4" fill="none" stroke-linecap="round"/>
      <ellipse cx="80" cy="102" rx="6" ry="3.5" fill="#E8806B" opacity=".25"/><ellipse cx="120" cy="102" rx="6" ry="3.5" fill="#E8806B" opacity=".25"/>
      <path class="m-smile" d="M90 106 Q100 114 110 106" stroke="#5A2A24" stroke-width="3" fill="none" stroke-linecap="round"/>
      <ellipse class="m-open" cx="100" cy="108" rx="6" ry="4.5" fill="#5A2A24"/>
    </g>
  </g>
  ${BUBBLES}
</svg>`;
  }

  window.ERSPeople = { ROLES, person, ACTIONS: ['idle', 'walk', 'wave', 'talk', 'approve', 'return', 'notify', 'give'] };
})();
