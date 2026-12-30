// The curved strip: thin upright slices of each picture, placed around the inside of a cylinder.
{
  const PICS = [ // file, width / height
    ['phone-deck', 0.5817], ['t-pcfaders', 0.498], ['t-snip', 0.8], ['phone-pc', 0.5817], ['t-num', 0.8], ['t-pcdeck', 1.0044], ['t-undo', 0.8], ['phone-mouse', 0.5817],
    ['t-faders', 1], ['phone-landscape', 2.164], ['t-lock', 0.8], ['phone-windows', 0.5817], ['t-play', 0.8], ['t-glow', 0.8]];
  const stage = document.getElementById('ribbon'), ring = document.getElementById('ring');
  const still = matchMedia('(prefers-reduced-motion: reduce)');
  const R = 1000, GAP = 0.9, SLICE = 4.5; // radius in px, gap and slice width in degrees
  let turn = 0, speed = 0, drag = null, seen = true, last = 0, eye = 0, lens = 0;

  function build() {
    const w = stage.clientWidth, small = w < 820, high = small ? 780 : 540;
    lens = small ? 95 + w * 0.05 : w * 0.125; eye = small ? R * 0.32 : R * 0.3;
    stage.style.perspective = lens + 'px';
    const wide = PICS.map(p => p[1] * high / R * 180 / Math.PI); // each picture's angle
    let list = PICS.map((p, i) => i), sum = wide.reduce((a, b) => a + b + GAP, 0);
    const n = Math.max(1, Math.round(360 / sum)); while (list.length < PICS.length * n) list = list.concat(PICS.map((p, i) => i));
    const fit = (360 - GAP * list.length) / (sum * n - GAP * list.length);
    let at = 0; const all = document.createDocumentFragment();
    for (const i of list) {
      const a = wide[i] * fit, k = Math.max(1, Math.round(a / SLICE)), part = a / k, px = 2 * R * Math.tan(part * Math.PI / 360);
      for (let s = 0; s < k; s++) {
        const e = document.createElement('i'), deg = at + (s + 0.5) * part, over = s < k - 1 ? 3 : 0; // a small overlap hides the joins
        e.style.cssText = `width:${px + over}px;height:${high}px;left:${-px / 2}px;top:${-high / 2}px;transform-origin:${px / 2}px 50%;background-image:url(img/${PICS[i][0]}.webp);background-size:${px * k}px ${high}px;background-position:${-s * px}px 0;transform:rotateY(${-deg}deg) translateZ(${-R}px)`;
        all.append(e);
      }
      at += a + GAP;
    }
    ring.replaceChildren(all); draw();
  }
  function draw() { ring.style.transform = `translateZ(${lens + eye}px) rotateY(${-turn}deg)`; }

  function frame(t) {
    const dt = Math.min(50, t - last); last = t;
    if (!drag) { const rest = still.matches ? 0 : -0.0032; speed += (rest - speed) * Math.min(1, dt / 500); turn += speed * dt; }
    draw(); if (seen) requestAnimationFrame(frame);
  }
  stage.addEventListener('pointerdown', e => { drag = { x: e.clientX, t: performance.now() }; speed = 0; stage.setPointerCapture(e.pointerId); });
  stage.addEventListener('pointermove', e => {
    if (!drag) return; const now = performance.now(), d = (e.clientX - drag.x) * 46 / stage.clientWidth * (stage.clientWidth < 820 ? 1.5 : 1);
    turn += d; speed = 0.6 * speed + 0.4 * d / Math.max(8, now - drag.t); drag = { x: e.clientX, t: now };
  });
  for (const n of ['pointerup', 'pointercancel']) stage.addEventListener(n, () => { drag = null; });
  stage.addEventListener('keydown', e => { const d = { ArrowLeft: 1, ArrowRight: -1 }[e.key]; if (d) { e.preventDefault(); if (still.matches) { turn += d * 12; draw(); } else speed = d * 0.05; } });
  new IntersectionObserver(([x]) => { const was = seen; seen = x.isIntersecting; if (seen && !was) { last = performance.now(); requestAnimationFrame(frame); } }).observe(stage);
  let width = 0; new ResizeObserver(() => { if (stage.clientWidth !== width) { width = stage.clientWidth; build(); } }).observe(stage);
  requestAnimationFrame(t => { last = t; frame(t); });
}
