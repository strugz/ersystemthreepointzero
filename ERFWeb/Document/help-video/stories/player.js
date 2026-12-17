// Draws one moment of a scene for frames.mjs: show(idx, t, starts, total) draws scene idx of scenes.js t seconds in;
// starts[k] is when narration piece k begins. Items come in with the piece that speaks of them (panel rows with
// their `beat`). The characters keep moving, so every CSS animation is paused and set to t: each frame is drawn
// fresh and the same t always gives the same picture.
(function () {
  const clamp = (v) => Math.min(1, Math.max(0, v));
  const ease = (v) => 1 - Math.pow(1 - clamp(v), 3);
  const lerp = (a, b, v) => a + (b - a) * v;
  const CORNER = { x: 1780 + 38, y: 56 + 38, w: 76 };   // stage.css .corner-logo centre and width
  const glide = (r, target, f) => {
    const dx = target.x - (r.left + r.width / 2);
    const dy = target.y - (r.top + r.height / 2);
    return `translate(${dx * f}px, ${dy * f}px) scale(${lerp(1, target.w / r.width, f)})`;
  };
  const stage = document.getElementById('stage');
  const seek = (t) => document.getAnimations().forEach((a) => { a.pause(); a.currentTime = t * 1000; });

  let current = -1;
  window.show = (idx, t, starts, total) => {
    const intro = document.getElementById('intro');
    if (intro) intro.style.display = 'none';
    stage.style.display = 'block';
    const scenes = window.SCENES;
    const s = scenes[idx];
    if (idx !== current) {
      stage.innerHTML = window.Stage.renderScene(s);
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

    // Receipts drop in one by one with piece 1; a doc or money prop travels along the hand-over arrow.
    const propEls = [...f.querySelectorAll('.pr')];
    let nth = 0;
    (s.props || []).forEach((p, i) => {
      const el = propEls[i];
      const at = p.beat != null ? B(p.beat) + 0.3 : p.kind === 'receipt' ? B(1) + 0.3 + 0.5 * nth++ : B(0) + 0.6;
      ap(el, at, 0.5, 20);
      if (s.arrow && (p.kind === 'doc' || p.kind === 'money')) {
        const m = ease((t - at) / 1.8);
        el.style.left = `${lerp(s.arrow.from, p.x, m)}px`;
        el.style.top = `${p.y - Math.sin(m * Math.PI) * 50}px`;
      }
    });
    ap(f.querySelector('.arrow'), B(0) + 0.4, 0.6, 0);

    // Roadmap: the hero walks from the previous milestone to the current one, then waves.
    const walker = f.querySelector('.walker');
    if (walker) {
      const pts = window.Stage.roadPoints(s.road.stops.length);
      const last = pts.length - 1;
      const a = pts[Math.min(last, Math.max(0, s.road.from ?? s.road.at - 1))], b = pts[Math.min(last, s.road.at)];
      const m = ease((t - (B(0) + 0.4)) / 2.4);
      walker.style.left = `${lerp(a.x, b.x, m) - 34}px`;
      walker.style.top = `${lerp(a.y, b.y, m) - 34}px`;
      walker.querySelector('svg').setAttribute('class', `p ${m < 1 && a !== b ? 'walk' : 'wave'}`);
    }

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
    ap(f.querySelector('.sms'), B(s.sms && s.sms.beat || 0) + 1.3, 0.5, -24);

    // The logo glides, never fades: the first (cover) scene hands it to the corner in its last 1.2 s, and a cover
    // scene at the end takes it back from the corner in its first second.
    const logo = f.querySelector('.cover-logo');
    if (logo) {
      logo.style.transform = '';
      const r = logo.getBoundingClientRect();
      const last = idx === scenes.length - 1;
      const g = last ? 1 - ease(t / 1.0) : idx === 0 ? ease((t - (total - 1.2)) / 1.0) : 0;
      logo.style.transform = g > 0 ? glide(r, CORNER, g) : '';
    }
    seek(t);
    return f.scrollHeight;
  };
})();
