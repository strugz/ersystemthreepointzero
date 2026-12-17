// The animated logo opening (music only), built from config.js: the logo builds alone in the middle (the "tile"
// pops in, each "part" draws in, a shine sweeps across), moves aside for the wordmark, the line draws, the full name
// opens up and the role colours sweep in; then everything but the logo fades and the logo flies to the cover's
// logo spot, so the cover scene takes it over without a fade. intro(t) draws the moment t seconds in.
(function () {
  const V = window.VIDEO;
  const P = V.palette;
  const clamp = (v) => Math.min(1, Math.max(0, v));
  const ease = (v) => 1 - Math.pow(1 - clamp(v), 3);
  const lerp = (a, b, v) => a + (b - a) * v;
  const back = (v) => { const c = clamp(v) - 1; return 1 + 2.70158 * c * c * c + 1.70158 * c * c; };
  const COVER = { x: 128 + 55, y: 70 + 55, w: 110 };   // stage.css .cover-logo centre and width

  const colours = [...new Set(Object.values(V.roles).map((r) => r.role))];
  const letters = [...V.app.short].map((ch) => `<span>${ch}</span>`).join('');
  const rx = V.logoRadius == null ? 15 : V.logoRadius;
  const shine = `<defs><clipPath id="i-clip"><rect width="64" height="64" rx="${rx}"/></clipPath>
    <linearGradient id="i-shine" x1="0" x2="1" y1="0" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/>
    <stop offset="0.5" stop-color="#fff" stop-opacity="0.35"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>
    <g clip-path="url(#i-clip)"><rect class="shine" x="-40" y="-20" width="24" height="104" fill="url(#i-shine)" transform="rotate(20 32 32)"/></g></svg>`;
  const logo = V.logo.replace('<svg', '<svg class="i-logo" aria-hidden="true"').replace(/<\/svg>\s*$/, shine);

  const sec = document.getElementById('intro');
  sec.innerHTML = `<style>
#intro { justify-content: center; align-items: center; padding: 0; background: radial-gradient(ellipse at 50% 45%, ${P.card} 0%, ${P.bg} 65%); }
#intro .i-wrap { display: flex; flex-direction: column; align-items: center; }
#intro .i-lockup { display: flex; align-items: center; gap: 56px; }
#intro .i-logo { display: block; width: 230px; height: 230px; overflow: visible; }
#intro .i-logo * { transform-box: fill-box; transform-origin: 50% 50%; }
#intro .i-mark { display: flex; gap: 6px; font-family: 'Space Grotesk', Arial, sans-serif; font-size: 240px; font-weight: 700; line-height: 1; color: ${P.ink}; }
#intro .i-mark span { display: block; }
#intro .i-mark span:last-child { color: ${P.accent}; }
#intro .i-line { width: 960px; height: 4px; margin-top: 56px; border-radius: 2px; background: linear-gradient(90deg, transparent, ${P.accent} 18%, ${P.accent} 82%, transparent); }
#intro .i-sub { margin: 36px 0 0; font-family: 'Space Grotesk', Arial, sans-serif; font-size: 56px; font-weight: 600; color: ${P.ink}; white-space: nowrap; }
#intro .i-roles { display: flex; gap: 10px; margin-top: 44px; }
#intro .i-roles i { display: block; width: 150px; height: 10px; border-radius: 5px; transform-origin: left center; }
</style>
<div class="i-wrap"><div class="i-lockup">${logo}<div class="i-mark">${letters}</div></div>
<div class="i-line"></div><p class="i-sub">${V.app.name}</p>
<div class="i-roles">${colours.map((c) => `<i style="background:${c}"></i>`).join('')}</div></div>`;

  const q = (sel) => sec.querySelector(sel);
  const parts = [...sec.querySelectorAll('.i-logo .part')];
  const gap = parts.length > 1 ? 1.2 / (parts.length - 1) : 0;

  window.intro = (t) => {
    sec.style.display = 'flex';
    const stage = document.getElementById('stage');
    if (stage) stage.style.display = 'none';
    const raw = (a, b) => clamp((t - a) / (b - a));
    const k = (a, b) => ease(raw(a, b));
    const set = (el, o, tf) => { if (el) { el.style.opacity = o; el.style.transform = tf; } };
    const ws = lerp(0.98, 1.02, Math.min(1, t / 7));
    q('.i-wrap').style.transform = `scale(${ws})`;

    const tile = back(raw(0.1, 0.8));
    set(q('.i-logo .tile'), Math.min(1, raw(0.1, 0.4)), `scale(${lerp(0.4, 1, tile)}) rotate(${(1 - tile) * -12}deg)`);
    parts.forEach((el, i) => {
      const a = 0.6 + i * gap;
      const p = back(raw(a, a + 0.5));
      set(el, raw(a, a + 0.15), `scale(${lerp(0.3, 1, p)})`);
    });
    q('.i-logo .shine').setAttribute('x', lerp(-40, 90, raw(2.3, 3.1)));

    const el = q('.i-logo');
    el.style.transform = '';
    const r = el.getBoundingClientRect();
    const move = k(3.1, 4.1);
    const fly = k(7.6, 8.8);
    if (fly > 0) {
      const dx = (COVER.x - (r.left + r.width / 2)) / ws;
      const dy = (COVER.y - (r.top + r.height / 2)) / ws;
      el.style.transform = `translate(${dx * fly}px, ${dy * fly}px) scale(${lerp(1, COVER.w / r.width, fly)})`;
    } else {
      el.style.transform = `translate(${(960 - (r.left + r.width / 2)) * (1 - move)}px, ${(540 - (r.top + r.height / 2)) * (1 - move)}px) scale(${lerp(1.5, 1, move)})`;
    }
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
    sec.querySelectorAll('.i-roles i').forEach((b, i) => {
      const p = k(5.8 + i * 0.16, 6.5 + i * 0.16);
      set(b, p * stay, `scaleX(${p})`);
    });
    return 1080;
  };
})();
