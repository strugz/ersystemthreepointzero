// Draws one moment of a slide: show(id, beat, p, ending). Beat 0 brings in the heading, beat n the slide's n-th
// item (its .rise elements other than the heading); p (0..1) is how far that entrance has run. Earlier items dim
// so the spoken one stands out; ending brings them all back to full. Run by frames.mjs, frame by frame.
const ICONS = {
  Globe: '<circle cx="12" cy="12" r="10"/><path d="M2 12h20"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/>',
  Cloud: '<path d="M17.5 19H9a7 7 0 1 1 6.71-9h1.79a4.5 4.5 0 1 1 0 9Z"/>',
  Database: '<ellipse cx="12" cy="5" rx="9" ry="3"/><path d="M3 5V19A9 3 0 0 0 21 19V5"/><path d="M3 12A9 3 0 0 0 21 12"/>',
  CheckCircle: '<circle cx="12" cy="12" r="10"/><path d="m9 12 2 2 4-4"/>',
  Chat: '<path d="M7.9 20A9 9 0 1 0 4 16.1L2 22Z"/>',
  Book: '<path d="M4 19.5v-15A2.5 2.5 0 0 1 6.5 2H20v20H6.5a2.5 2.5 0 0 1 0-5H20"/>',
};
const NO_DIM = new Set(['cover', 'close']);
const DIM = 0.42;
const S = {};

for (const icon of document.querySelectorAll('x-icon')) {
  icon.innerHTML = `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" width="100%" height="100%">${ICONS[icon.getAttribute('name')] || ''}</svg>`;
}
document.querySelectorAll('.by').forEach((e) => e.remove());

document.querySelectorAll('section:not(#intro)').forEach((sec, idx) => {
  const units = [...sec.querySelectorAll('.rise')].filter((e) => !e.matches('.eyebrow, h1, h2, .title'));
  const header = [...sec.children].filter(
    (c) => c.tagName !== 'ASIDE' && c.tagName !== 'X-SHAPE' && !c.matches('.corner-logo, .cover-logo') && !units.includes(c) && !units.some((u) => c.contains(u)),
  );
  // A journey arrow arrives with the stage after it.
  const arrows = [...sec.querySelectorAll('x-shape')].map((a) => ({ a, stage: a.nextElementSibling }));
  sec.style.counterReset = `page ${idx}`;
  S[sec.id] = { sec, units, header, arrows };
});

const ease = (t) => 1 - Math.pow(1 - Math.min(1, Math.max(0, t)), 3);
const lerp = (a, b, t) => a + (b - a) * t;

window.unitCount = (id) => S[id].units.length;

// The logo glides between its places instead of fading: the opening ends with it on the cover's logo spot, and the
// cover ends with it in the corner spot every later slide shows it in.
const CORNER = { x: 1780 + 38, y: 56 + 38, w: 76 };
const coverLogo = document.querySelector('#cover .cover-logo');
const COVER = (() => {
  const cover = document.getElementById('cover');
  cover.classList.add('on');
  const r = coverLogo.getBoundingClientRect();
  cover.classList.remove('on');
  return { x: r.left + r.width / 2, y: r.top + r.height / 2, w: r.width };
})();
// Moves `el` (no transform of its own at rect r) toward target, a share f of the way, scaling to target.w.
const glide = (el, r, target, f, unit = 1) => {
  const dx = (target.x - (r.left + r.width / 2)) / unit;
  const dy = (target.y - (r.top + r.height / 2)) / unit;
  return `translate(${dx * f}px, ${dy * f}px) scale(${lerp(1, target.w / r.width, f)})`;
};

// The opening (intro.html), t seconds in. The logo builds alone in the middle: tile pops in, the E's bars draw,
// the gold ledger line slides in, a shine sweeps across. Then it moves aside for the ERS letters, the line draws,
// the title opens up and the role colours sweep in.
const back = (t) => { const c = Math.min(1, Math.max(0, t)) - 1; return 1 + 2.70158 * c * c * c + 1.70158 * c * c; };
window.intro = (t) => {
  document.querySelectorAll('section').forEach((s) => s.classList.toggle('on', s.id === 'intro'));
  const sec = document.getElementById('intro');
  const raw = (a, b) => Math.min(1, Math.max(0, (t - a) / (b - a)));
  const k = (a, b) => ease(raw(a, b));
  const set = (el, o, tf) => { el.style.opacity = o; el.style.transform = tf; };
  const q = (sel) => sec.querySelector(sel);
  const ws = lerp(0.98, 1.02, Math.min(1, t / 7));
  sec.querySelector('.i-wrap').style.transform = `scale(${ws})`;

  const logo = q('.i-logo');
  const tile = back(raw(0.1, 0.8));
  set(q('.i-logo .tile'), Math.min(1, raw(0.1, 0.4)), `scale(${lerp(0.4, 1, tile)}) rotate(${(1 - tile) * -12}deg)`);
  set(q('.i-logo .v'), raw(0.6, 0.7), `scaleY(${k(0.6, 1.1)})`);
  set(q('.i-logo .top'), raw(0.9, 1.0), `scaleX(${k(0.9, 1.4)})`);
  set(q('.i-logo .bottom'), raw(1.1, 1.2), `scaleX(${k(1.1, 1.6)})`);
  const gold = back(raw(1.6, 2.2));
  set(q('.i-logo .gold'), raw(1.6, 1.8), `translateX(${(1 - gold) * 14}px)`);
  q('.i-logo .shine').setAttribute('x', lerp(-40, 90, raw(2.3, 3.1)));

  // Centre the logo on the screen until it moves aside (3.1 to 4.1 s).
  const move = k(3.1, 4.1);
  logo.style.transform = '';
  const r = logo.getBoundingClientRect();
  const dx = 960 - (r.left + r.width / 2);
  const dy = 540 - (r.top + r.height / 2);
  const fly = k(7.6, 8.8);
  logo.style.transform = fly > 0
    ? glide(logo, r, COVER, fly, ws)
    : `translate(${dx * (1 - move)}px, ${dy * (1 - move)}px) scale(${lerp(1.5, 1, move)})`;
  // Everything but the logo leaves before it flies to the cover.
  const stay = 1 - k(7.1, 7.8);

  sec.querySelectorAll('.i-mark span').forEach((s, i) => {
    const p = k(3.6 + i * 0.18, 4.4 + i * 0.18);
    set(s, p * stay, `translateX(${(1 - p) * -60}px)`);
  });
  const line = k(4.5, 5.5);
  set(q('.i-line'), line * stay, `scaleX(${line})`);
  const sub = k(5.0, 6.1);
  set(q('.i-sub'), sub * stay, `translateY(${(1 - sub) * 20}px)`);
  q('.i-sub').style.letterSpacing = `${lerp(26, 0, sub)}px`;
  sec.querySelectorAll('.i-roles i').forEach((el, i) => {
    const p = k(5.8 + i * 0.16, 6.5 + i * 0.16);
    set(el, p * stay, `scaleX(${p})`);
  });
  return sec.scrollHeight;
};

window.show = (id, beat, p, ending) => {
  document.querySelectorAll('section').forEach((s) => s.classList.toggle('on', s.id === id));
  const { sec, units, header, arrows } = S[id];
  const e = ease(p);
  const dims = !NO_DIM.has(id);
  if (id === 'cover') {
    coverLogo.style.transform = '';
    if (ending) coverLogo.style.transform = glide(coverLogo, coverLogo.getBoundingClientRect(), CORNER, e);
  }
  for (const h of header) {
    const t = beat === 0 && !ending ? e : 1;
    h.style.opacity = t;
    h.style.transform = h.matches('.foot, .pg') ? '' : `translateY(${(1 - t) * 26}px)`;
  }
  const opacity = new Map();
  units.forEach((u, i) => {
    const at = i + 1;
    let o;
    let y = 0;
    let sc = 1;
    if (ending) {
      o = dims && at < units.length ? lerp(DIM, 1, e) : 1;
    } else if (at > beat) {
      o = 0;
    } else if (at === beat) {
      o = e;
      y = (1 - e) * 34;
      sc = 0.97 + 0.03 * e;
    } else {
      o = !dims ? 1 : at === beat - 1 ? lerp(1, DIM, e) : DIM;
    }
    u.style.opacity = o;
    u.style.transform = `translateY(${y}px) scale(${sc})`;
    opacity.set(u, o);
  });
  for (const { a, stage } of arrows) {
    const i = units.indexOf(stage);
    const entering = !ending && i + 1 === beat;
    a.style.opacity = opacity.get(stage) ?? 0;
    a.style.transform = `scaleX(${entering ? e : (opacity.get(stage) ? 1 : 0)})`;
  }
  return sec.scrollHeight;
};
