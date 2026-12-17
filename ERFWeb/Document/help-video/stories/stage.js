// Draws one scene of scenes.js as a 1920x1080 frame (HTML string). Needs config.js and characters.js.
(function () {
  const V = window.VIDEO;
  const P = V.palette;
  const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;');
  const vars = Object.entries(P).map(([k, v]) => `--${k}:${v}`).join(';');

  function track(t) {
    const stops = V.stops;
    const w = Math.min(1500, 300 * (stops.length - 1)), left = (1920 - w) / 2, step = w / (stops.length - 1);
    const html = stops.map(([label, c], i) => {
      let cls = 'todo', mark = '';
      if (t.skip && t.skip.includes(i)) { cls = 'skip'; label = 'Not needed'; }
      else if (i < t.at || (i === t.at && t.done)) { cls = 'done'; mark = '✓'; }
      else if (i === t.at && t.alert) { cls = 'alert'; mark = '!'; label = t.alert; c = P.warn; }
      else if (i === t.at) { cls = 'now'; }
      return `<div class="stop ${cls}" style="left:${left + i * step}px;--c:${c}"><i>${mark}</i><b>${esc(label)}</b></div>`;
    }).join('');
    const fill = Math.min(t.at, stops.length - 1) * step;
    return `<div class="track"><div class="rail" style="left:${left}px;width:${w}px"></div>
      <div class="rail on" style="left:${left}px;width:${fill}px"></div>${html}</div>`;
  }

  // Prop class names start with "pr-" so they never match a stage class (a prop once took .panel's styles).
  function prop(p) {
    const pos = `left:${p.x}px;top:${p.y}px`;
    switch (p.kind) {
      case 'receipt':
        return `<div class="pr pr-receipt" style="${pos};transform:translate(-50%,-50%) rotate(${p.rot || 0}deg)">
          <small>RECEIPT</small><b>${esc(p.text)}</b><span>${esc(p.amount || '')}</span><em></em><em></em></div>`;
      case 'doc':
        return `<div class="pr pr-doc" style="${pos};--c:${p.tone || P.accent}"><div class="tab"></div>
          <small>${esc(p.label || V.app.docLabel)}</small><em></em><em></em><span>${esc(p.text)}</span></div>`;
      case 'money':
        return `<div class="pr pr-money" style="${pos}"><i>${esc(V.app.currency)}</i><b>${esc(p.text)}</b><small>${esc(p.sub || 'Paid')}</small></div>`;
      case 'paper':
        return `<div class="pr pr-paper" style="${pos}"><b>${esc(p.text)}</b><small>${esc(p.sub || '')}</small><em></em><em></em><em></em>
          <div class="sig"><svg viewBox="0 0 80 24"><path d="M2 18 Q12 2 20 14 T40 10 T60 16 T78 6" stroke="#2B3550" stroke-width="2.5" fill="none"/></svg>
          <svg viewBox="0 0 80 24"><path d="M2 14 Q14 22 24 8 T48 14 T76 8" stroke="#2B3550" stroke-width="2.5" fill="none"/></svg></div></div>`;
      case 'place':
        return `<div class="pr pr-place" style="${pos}"><svg viewBox="0 0 120 110"><rect x="18" y="20" width="84" height="88" rx="4" fill="#24304F"/>
          <rect x="50" y="76" width="20" height="32" fill="#3A4A72"/><rect x="48" y="30" width="24" height="24" rx="3" fill="${p.tone || '#E57373'}"/>
          ${[30, 82].map(x => `<rect x="${x - 6}" y="34" width="14" height="12" rx="2" fill="#9CB8EF" opacity=".6"/><rect x="${x - 6}" y="58" width="14" height="12" rx="2" fill="#9CB8EF" opacity=".6"/>`).join('')}
          </svg><b>${esc(p.text)}</b></div>`;
      default:
        return '';
    }
  }

  function panel(p) {
    const rows = p.rows.map(r => {
      if (r.button) return `<div class="row btn"><span style="--c:${r.tone || P.accent}">${esc(r.button)}</span></div>`;
      const right = [
        r.strike ? `<s>${esc(r.strike)}</s>` : '',
        r.v ? `<b>${esc(r.v)}</b>` : '',
        r.pill ? `<span class="pill" style="--c:${r.tone || P.accent}">${esc(r.pill)}</span>` : ''
      ].join('');
      return `<div class="row"><span>${esc(r.t)}</span><div>${right}</div></div>`;
    }).join('');
    const shot = p.receipt === true ? { name: 'Receipt', amount: '' } : p.receipt;
    const receipt = shot ? `<div class="shot"><small>RECEIPT</small><b>${esc(shot.name)}</b><em></em><em></em><em></em><span>${esc(shot.amount)}</span></div>` : '';
    return `<div class="panel" style="left:${p.x}px;top:${p.y}px;width:${p.w}px;--c:${p.tone || P.accent}">
      <div class="bar"><i></i><i></i><i></i><b>${esc(p.title)}</b></div>
      <div class="body ${shot ? 'split' : ''}">${receipt}<div class="rows">${rows}</div></div></div>`;
  }

  // markerUnits="userSpaceOnUse" keeps the head one size whatever the stroke; the faint guide shows the whole path.
  function arrow(a) {
    const mid = (a.from + a.to) / 2, top = a.y - 90, c = a.color || P.accent;
    return `<svg class="arrow" viewBox="0 0 1920 1080" style="--c:${c}">
      <defs><marker id="ah-${a.from}-${a.to}" markerUnits="userSpaceOnUse" markerWidth="40" markerHeight="36" refX="30" refY="18" orient="auto">
      <path d="M2 2 L38 18 L2 34 L12 18Z" fill="${c}" stroke="${P.bg}" stroke-width="2" stroke-linejoin="round"/></marker></defs>
      <path class="guide" d="M${a.from} ${a.y} Q${mid} ${top} ${a.to} ${a.y}"/>
      <path class="dash" d="M${a.from} ${a.y} Q${mid} ${top} ${a.to} ${a.y}" marker-end="url(#ah-${a.from}-${a.to})"/></svg>`;
  }

  function sms(s) {
    return `<div class="sms" style="left:${s.x}px;top:${s.y}px"><div class="hd"><i>✉</i><b>${esc(s.from || 'Text message · ' + V.app.short)}</b><small>now</small></div>
      <p>${esc(s.text)}</p>${s.also === false ? '' : `<div class="also">${esc(s.also || '+ email')}</div>`}</div>`;
  }

  // Roadmap: one milestone per chapter on a winding road; the story's hero walks from the last stop to `at`.
  function roadPoints(n) {
    return Array.from({ length: n }, (_, i) => ({ x: 480 + i * (1290 / Math.max(1, n - 1)), y: Math.round(690 + 105 * Math.sin(i * 1.35)) }));
  }
  function road(r) {
    const pts = roadPoints(r.stops.length);
    const all = [{ x: 340, y: pts[0].y + 40 }, ...pts, { x: 1880, y: pts[pts.length - 1].y - 30 }];
    let d = `M${all[0].x} ${all[0].y}`;
    for (let i = 0; i < all.length - 1; i++) {
      const p0 = all[Math.max(0, i - 1)], p1 = all[i], p2 = all[i + 1], p3 = all[Math.min(all.length - 1, i + 2)];
      d += ` C${p1.x + (p2.x - p0.x) / 6} ${p1.y + (p2.y - p0.y) / 6} ${p2.x - (p3.x - p1.x) / 6} ${p2.y - (p3.y - p1.y) / 6} ${p2.x} ${p2.y}`;
    }
    const c = window.People.ROLES[r.who].role;
    const miles = r.stops.map((label, i) => {
      const cls = i < r.at ? 'done' : i === r.at ? 'now' : 'todo';
      return `<div class="mile ${cls}" style="left:${pts[i].x}px;top:${pts[i].y}px;--c:${c}"><i>${i < r.at ? '✓' : i + 1}</i><b>${esc(label)}</b></div>`;
    }).join('');
    return `<div class="road"><svg viewBox="0 0 1920 1080"><path d="${d}" class="asphalt"/><path d="${d}" class="lane"/></svg>${miles}
      <div class="walker">${window.People.person(r.who, {})}</div></div>`;
  }

  function logo(cls) {
    return `<div class="${cls}">${V.logo.replace('<svg', '<svg width="100%" height="100%" aria-hidden="true"')}</div>`;
  }

  function renderScene(s) {
    const { person, ROLES } = window.People;
    const cast = (s.cast || []).map((c, i) => `<div class="actor" style="left:${c.x - 150}px">
      ${person(c.who, { cls: c.move && c.move !== 'idle' ? c.move : '', delay: -i * 0.7 })}
      ${s.plates || c.plate ? `<div class="plate" style="--c:${ROLES[c.who].role}"><b>${ROLES[c.who].tag}</b>${esc(c.plate || ROLES[c.who].label)}</div>` : ''}</div>`).join('');
    return `<div class="frame${s.cover ? ' cover' : ''}" style="${vars};--tone:${s.tone || P.accent}">
      <div class="floor"></div>
      ${logo(s.cover ? 'cover-logo' : 'corner-logo')}
      <div class="head"><p class="kicker">${esc(s.kicker)}</p><h1>${esc(s.title)}</h1><div class="rule"></div></div>
      ${s.road ? road(s.road) : ''}
      ${s.arrow ? arrow(s.arrow) : ''}
      ${(s.props || []).map(prop).join('')}
      ${s.panel ? panel(s.panel) : ''}
      ${cast}
      ${s.sms ? sms(s.sms) : ''}
      ${s.track ? track(s.track) : ''}
    </div>`;
  }

  window.Stage = { renderScene, roadPoints };
})();
