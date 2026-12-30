// Tiny sliders in two arcs beside the headline. They move like a sound meter and rise near the pointer.
{
  const box = document.getElementById('hero'), c = document.getElementById('field'), g = c.getContext('2d');
  const still = matchMedia('(prefers-reduced-motion: reduce)'), GX = 17, GY = 23, H = 15;
  const STOPS = [[0, 84, 118, 255], [0.42, 255, 112, 146], [0.78, 255, 178, 72], [1, 255, 206, 120]];
  let w, h, dots = [], mouse = null, seen = true, last = 0;
  const rnd = (x, y) => { const n = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return n - Math.floor(n); };
  function tint(t) {
    let i = 1; while (i < 3 && t > STOPS[i][0]) i++;
    const a = STOPS[i - 1], b = STOPS[i], k = (t - a[0]) / (b[0] - a[0]);
    return [1, 2, 3].map(n => Math.round(a[n] + (b[n] - a[n]) * k)).join();
  }
  function build() {
    w = box.clientWidth; h = box.clientHeight; const d = Math.min(2, devicePixelRatio || 1), small = w < 820;
    c.width = w * d; c.height = h * d; g.setTransform(d, 0, 0, d, 0, 0); dots = [];
    for (let y = GY / 2, r = 0; y < h; y += GY, r++) for (let x = (w % GX) / 2 + GX / 2, q = 0; x < w; x += GX, q++) {
      const v = y / h, off = (small ? 0.36 : 0.25) + 0.16 * Math.sin(Math.PI * (v * 0.8 + 0.08)), away = Math.abs(Math.abs(x / w - 0.5) - off) * w;
      const near = Math.exp(-Math.pow(away / (small ? 26 : 74), 2)), power = near * (0.45 + 0.75 * rnd(q, r)) * Math.max(0, Math.min(1, (y - 70) / 70)); // clear of the menu
      if (power > 0.05) dots.push({ x, y, power: Math.min(1, power), phase: rnd(r, q) * 1.4, color: tint(1 - v) });
    }
    draw(last);
  }
  function draw(t) {
    g.clearRect(0, 0, w, h);
    for (const p of dots) {
      let level = 0.5 + 0.42 * Math.sin(t / 900 + p.y / 85 + p.phase) * p.power;
      if (mouse) level += 0.6 * Math.exp(-(Math.pow(p.x - mouse.x, 2) + Math.pow(p.y - mouse.y, 2)) / 9000);
      level = Math.max(0.2, Math.min(1, level));
      g.fillStyle = `rgba(8,9,11,${0.1 * p.power})`; g.fillRect(p.x - 2, p.y - H / 2, 4, H);
      g.fillStyle = `rgba(${p.color},${p.power})`; g.fillRect(p.x - 2, p.y + H / 2 - H * level, 4, H * level);
    }
  }
  function frame(t) { if (!seen || still.matches) return; if (t - last > 32) { last = t; draw(t); } requestAnimationFrame(frame); }
  box.addEventListener('pointermove', e => { const r = c.getBoundingClientRect(); mouse = { x: e.clientX - r.left, y: e.clientY - r.top }; });
  box.addEventListener('pointerleave', () => { mouse = null; });
  new IntersectionObserver(([e]) => { const was = seen; seen = e.isIntersecting; if (seen && !was) requestAnimationFrame(frame); }).observe(box);
  new ResizeObserver(build).observe(box); build(); requestAnimationFrame(frame);
}
