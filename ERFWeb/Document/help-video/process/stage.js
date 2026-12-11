// Draws one scene of scenes.js as a 1920x1080 frame (HTML string). Needs characters.js.
(function () {
  const LOGO = '<svg viewBox="0 0 64 64" width="100%" height="100%" aria-hidden="true"><rect width="64" height="64" rx="15" fill="#16294a" stroke="#2C4372" stroke-width="0.8"/><g fill="#fff"><rect x="16" y="15" width="8" height="34" rx="1.5"/><rect x="16" y="15" width="32" height="8" rx="1.5"/><rect x="16" y="41" width="32" height="8" rx="1.5"/></g><rect x="28" y="28" width="16" height="8" rx="1.5" fill="#e2b765"/></svg>';
  const STOPS = [
    ['Filed', '#9CB8EF'], ['Level 1', '#E2B765'], ['Level 2', '#E2B765'], ['Finance', '#7FCF9A'], ['Cleared', '#7FCF9A']
  ];
  const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;');

  function track(t) {
    const w = 1200, left = (1920 - w) / 2, step = w / (STOPS.length - 1);
    const stops = STOPS.map(([label, c], i) => {
      let cls = 'todo', mark = '';
      if (t.skip && t.skip.includes(i)) { cls = 'skip'; label = 'Not needed'; }
      else if (i < t.at || (i === t.at && t.done)) { cls = 'done'; mark = '✓'; }
      else if (i === t.at && t.alert) { cls = 'alert'; mark = '!'; label = t.alert; c = '#E9BC6C'; }
      else if (i === t.at) { cls = 'now'; }
      return `<div class="stop ${cls}" style="left:${left + i * step}px;--c:${c}"><i>${mark}</i><b>${esc(label)}</b></div>`;
    }).join('');
    const fill = Math.min(t.at, STOPS.length - 1) * step;
    return `<div class="track"><div class="rail" style="left:${left}px;width:${w}px"></div>
      <div class="rail on" style="left:${left}px;width:${fill}px"></div>${stops}</div>`;
  }

  function prop(p) {
    const pos = `left:${p.x}px;top:${p.y}px`;
    switch (p.kind) {
      case 'receipt':
        return `<div class="receipt" style="${pos};transform:translate(-50%,-50%) rotate(${p.rot || 0}deg)">
          <small>RECEIPT</small><b>${esc(p.text)}</b><span>${esc(p.amount)}</span><em></em><em></em></div>`;
      case 'report':
        return `<div class="report" style="${pos};--c:${p.tone || '#9CB8EF'}"><div class="tab"></div>
          <small>EXPENSE REPORT</small><em></em><em></em><span>${esc(p.text)}</span></div>`;
      case 'money':
        return `<div class="money" style="${pos}"><i>₱</i><b>${esc(p.text)}</b><small>Credited</small></div>`;
      case 'r47':
        return `<div class="r47" style="${pos}"><b>R47</b><small>Expense report</small><em></em><em></em><em></em>
          <div class="sig"><svg viewBox="0 0 80 24"><path d="M2 18 Q12 2 20 14 T40 10 T60 16 T78 6" stroke="#2B3550" stroke-width="2.5" fill="none"/></svg>
          <svg viewBox="0 0 80 24"><path d="M2 14 Q14 22 24 8 T48 14 T76 8" stroke="#2B3550" stroke-width="2.5" fill="none"/></svg></div></div>`;
      case 'place':
        return `<div class="place" style="${pos}"><svg viewBox="0 0 120 110"><rect x="18" y="20" width="84" height="88" rx="4" fill="#24304F"/>
          <rect x="50" y="76" width="20" height="32" fill="#3A4A72"/><rect x="48" y="30" width="24" height="24" rx="3" fill="#E57373"/>
          <path d="M60 34 L60 50 M52 42 L68 42" stroke="#fff" stroke-width="5"/>
          ${[30, 82].map(x => `<rect x="${x - 6}" y="34" width="14" height="12" rx="2" fill="#9CB8EF" opacity=".6"/><rect x="${x - 6}" y="58" width="14" height="12" rx="2" fill="#9CB8EF" opacity=".6"/>`).join('')}
          </svg><b>${esc(p.text)}</b></div>`;
      default:
        return '';
    }
  }

  function panel(p) {
    const rows = p.rows.map(r => {
      if (r.button) return `<div class="row btn"><span style="--c:${r.tone}">${esc(r.button)}</span></div>`;
      const right = [
        r.strike ? `<s>${esc(r.strike)}</s>` : '',
        r.v ? `<b>${esc(r.v)}</b>` : '',
        r.pill ? `<span class="pill" style="--c:${r.tone}">${esc(r.pill)}</span>` : ''
      ].join('');
      return `<div class="row"><span>${esc(r.t)}</span><div>${right}</div></div>`;
    }).join('');
    const shot = p.receipt === true ? { name: 'Gas station', amount: '₱1,500.00' } : p.receipt;
    const receipt = shot ? `<div class="shot"><small>RECEIPT</small><b>${esc(shot.name)}</b><em></em><em></em><em></em><span>${esc(shot.amount)}</span></div>` : '';
    return `<div class="panel" style="left:${p.x}px;top:${p.y}px;width:${p.w}px;--c:${p.tone}">
      <div class="bar"><i></i><i></i><i></i><b>${esc(p.title)}</b></div>
      <div class="body ${p.receipt ? 'split' : ''}">${receipt}<div class="rows">${rows}</div></div></div>`;
  }

  function arrow(a) {
    const mid = (a.from + a.to) / 2, top = a.y - 90;
    return `<svg class="arrow" viewBox="0 0 1920 1080" style="--c:${a.color}">
      <defs><marker id="ah-${a.from}-${a.to}" markerUnits="userSpaceOnUse" markerWidth="40" markerHeight="36" refX="30" refY="18" orient="auto">
      <path d="M2 2 L38 18 L2 34 L12 18Z" fill="${a.color}" stroke="#0B101C" stroke-width="2" stroke-linejoin="round"/></marker></defs>
      <path class="guide" d="M${a.from} ${a.y} Q${mid} ${top} ${a.to} ${a.y}"/>
      <path d="M${a.from} ${a.y} Q${mid} ${top} ${a.to} ${a.y}" marker-end="url(#ah-${a.from}-${a.to})"/></svg>`;
  }

  function sms(s) {
    return `<div class="sms" style="left:${s.x}px;top:${s.y}px"><div class="hd"><i>✉</i><b>Text message · ERS</b><small>now</small></div>
      <p>${esc(s.text)}</p><div class="also">+ email</div></div>`;
  }

  function renderScene(s) {
    const { person, ROLES } = window.ERSPeople;
    const cast = (s.cast || []).map((c, i) => `<div class="actor" style="left:${c.x - 150}px">
      ${person(c.who, { cls: c.move && c.move !== 'idle' ? c.move : '', delay: -i * 0.7 })}
      ${s.plates || c.plate ? `<div class="plate" style="--c:${ROLES[c.who].role}"><b>${ROLES[c.who].tag}</b>${esc(c.plate || ROLES[c.who].label)}</div>` : ''}</div>`).join('');
    return `<div class="frame${s.cover ? ' cover' : ''}" style="--tone:${s.tone}">
      <div class="floor"></div>
      ${s.cover ? `<div class="cover-logo">${LOGO}</div>` : `<div class="corner-logo">${LOGO}</div>`}
      <div class="head"><p class="kicker">${esc(s.kicker)}</p><h1>${esc(s.title)}</h1><div class="rule"></div></div>
      ${s.arrow ? arrow(s.arrow) : ''}
      ${(s.props || []).map(prop).join('')}
      ${s.panel ? panel(s.panel) : ''}
      ${cast}
      ${s.sms ? sms(s.sms) : ''}
      ${s.track ? track(s.track) : ''}
    </div>`;
  }

  window.ERSStage = { renderScene };
})();
