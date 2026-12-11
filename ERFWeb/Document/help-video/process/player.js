// Draws one moment of the process video for frames.mjs: intro(t) for the logo opening, show(idx, t, starts, total)
// for scene idx of scenes.js, t seconds in; starts[k] is when narration piece k begins. Items come in with the piece
// that speaks of them; the characters' CSS animations are paused and set to t so every frame is repeatable.
(function () {
  const clamp = (v) => Math.min(1, Math.max(0, v));
  const ease = (v) => 1 - Math.pow(1 - clamp(v), 3);
  const lerp = (a, b, v) => a + (b - a) * v;
  const back = (v) => { const c = clamp(v) - 1; return 1 + 2.70158 * c * c * c + 1.70158 * c * c; };
  const CORNER = { x: 1780 + 38, y: 56 + 38, w: 76 };
  const COVER = { x: 128 + 55, y: 70 + 55, w: 110 };
  const glide = (r, target, f, unit = 1) => {
    const dx = (target.x - (r.left + r.width / 2)) / unit;
    const dy = (target.y - (r.top + r.height / 2)) / unit;
    return `translate(${dx * f}px, ${dy * f}px) scale(${lerp(1, target.w / r.width, f)})`;
  };
  const introSec = document.getElementById('intro');
  const stage = document.getElementById('stage');
  const seek = (t) => document.getAnimations().forEach((a) => { a.pause(); a.currentTime = t * 1000; });

  // The orientation video's opening (intro.html): the Ledger E builds, moves aside for ERS, then flies to the
  // cover's logo spot.
  window.intro = (t) => {
    introSec.style.display = 'flex';
    stage.style.display = 'none';
    const raw = (a, b) => clamp((t - a) / (b - a));
    const k = (a, b) => ease(raw(a, b));
    const set = (el, o, tf) => { el.style.opacity = o; el.style.transform = tf; };
    const q = (sel) => introSec.querySelector(sel);
    const ws = lerp(0.98, 1.02, Math.min(1, t / 7));
    q('.i-wrap').style.transform = `scale(${ws})`;
    const logo = q('.i-logo');
    const tile = back(raw(0.1, 0.8));
    set(q('.i-logo .tile'), Math.min(1, raw(0.1, 0.4)), `scale(${lerp(0.4, 1, tile)}) rotate(${(1 - tile) * -12}deg)`);
    set(q('.i-logo .v'), raw(0.6, 0.7), `scaleY(${k(0.6, 1.1)})`);
    set(q('.i-logo .top'), raw(0.9, 1.0), `scaleX(${k(0.9, 1.4)})`);
    set(q('.i-logo .bottom'), raw(1.1, 1.2), `scaleX(${k(1.1, 1.6)})`);
    const gold = back(raw(1.6, 2.2));
    set(q('.i-logo .gold'), raw(1.6, 1.8), `translateX(${(1 - gold) * 14}px)`);
    q('.i-logo .shine').setAttribute('x', lerp(-40, 90, raw(2.3, 3.1)));
    const move = k(3.1, 4.1);
    logo.style.transform = '';
    const r = logo.getBoundingClientRect();
    const dx = 960 - (r.left + r.width / 2);
    const dy = 540 - (r.top + r.height / 2);
    const fly = k(7.6, 8.8);
    logo.style.transform = fly > 0
      ? glide(r, COVER, fly, ws)
      : `translate(${dx * (1 - move)}px, ${dy * (1 - move)}px) scale(${lerp(1.5, 1, move)})`;
    const stay = 1 - k(7.1, 7.8);
    introSec.querySelectorAll('.i-mark span').forEach((s, i) => {
      const p = k(3.6 + i * 0.18, 4.4 + i * 0.18);
      set(s, p * stay, `translateX(${(1 - p) * -60}px)`);
    });
    const line = k(4.5, 5.5);
    set(q('.i-line'), line * stay, `scaleX(${line})`);
    const sub = k(5.0, 6.1);
    set(q('.i-sub'), sub * stay, `translateY(${(1 - sub) * 20}px)`);
    q('.i-sub').style.letterSpacing = `${lerp(26, 0, sub)}px`;
    introSec.querySelectorAll('.i-roles i').forEach((el, i) => {
      const p = k(5.8 + i * 0.16, 6.5 + i * 0.16);
      set(el, p * stay, `scaleX(${p})`);
    });
    return 1080;
  };

  let current = -1;
  window.show = (idx, t, starts, total) => {
    introSec.style.display = 'none';
    stage.style.display = 'block';
    const s = window.ERSScenes[idx];
    if (idx !== current) {
      stage.innerHTML = window.ERSStage.renderScene(s);
      current = idx;
    }
    const f = stage.querySelector('.frame');
    const B = (k) => starts[Math.min(k, starts.length - 1)];
    const ap = (el, at, dur = 0.6, dy = 30) => {
      if (!el) return 0;
      const p = ease((t - at) / dur);
      el.style.opacity = p;
      el.style.translate = `0 ${(1 - p) * dy}px`;
      return p;
    };

    ap(f.querySelector('.head'), 0.1, 0.7, 26);
    ap(f.querySelector('.track'), 0.3, 0.6, 20);
    f.querySelectorAll('.actor').forEach((a, i) => {
      ap(a, 0.25 + 0.15 * i, 0.7, 40);
      const c = s.cast[i];
      if (c.move === 'walk') a.style.left = `${c.x - 150 + lerp(-240, 200, t / total)}px`;
    });

    const propEls = [...f.querySelectorAll('.receipt, .report, .money, .r47, .place')];
    let nth = 0;
    (s.props || []).forEach((p, i) => {
      const el = propEls[i];
      const at = p.kind === 'receipt' ? B(1) + 0.3 + 0.5 * nth++ : B(0) + 0.6;
      ap(el, at, 0.5, 20);
      if (s.arrow && (p.kind === 'report' || p.kind === 'money')) {
        const m = ease((t - at) / 1.8);
        el.style.left = `${lerp(s.arrow.from, p.x, m)}px`;
        el.style.top = `${p.y - Math.sin(m * Math.PI) * 50}px`;
      }
    });
    ap(f.querySelector('.arrow'), B(0) + 0.4, 0.6, 0);

    const panel = f.querySelector('.panel');
    if (panel) {
      const at = B(0) + 0.7;
      ap(panel, at, 0.6, 30);
      const rows = panel.querySelectorAll('.row');
      const inBeat = {};
      s.panel.rows.forEach((r, k) => {
        const b = r.beat || 0;
        inBeat[b] = (inBeat[b] || 0) + 1;
        ap(rows[k], Math.max(at + 0.3, B(b) + 0.3) + 0.3 * (inBeat[b] - 1), 0.45, 12);
      });
    }
    ap(f.querySelector('.sms'), B(0) + 1.3, 0.5, -24);

    // The logo glides, never fades: the cover hands it to the corner, the closing scene takes it back.
    const logo = f.querySelector('.cover-logo');
    if (logo) {
      logo.style.transform = '';
      const r = logo.getBoundingClientRect();
      const g = s.id === 'close' ? 1 - ease(t / 1.0) : ease((t - (total - 1.2)) / 1.0);
      logo.style.transform = g > 0 ? glide(r, CORNER, g) : '';
    }
    seek(t);
    return f.scrollHeight;
  };
})();
