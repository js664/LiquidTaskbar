import React, { useEffect, useRef } from "react";

// Only sample the artwork drawn here. A fixed source lets the lens redraw
// just its bounding box as it crosses the letters.
function artwork(canvas, w, h) {
  canvas.width = w;
  canvas.height = h;
  const ctx = canvas.getContext("2d", { willReadFrequently: true });
  const bg = ctx.createLinearGradient(0, 0, w, h);
  bg.addColorStop(0, "#123253");
  bg.addColorStop(0.51, "#020e1d");
  bg.addColorStop(1, "#135589");
  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, w, h);
  ctx.save();
  ctx.translate(w * 0.89, h * 1.35);
  ctx.scale(w, h);
  for (let i = 0; i < 24; i++) {
    ctx.save();
    ctx.rotate(-1.22 + i * 0.099);
    const sheen = ctx.createLinearGradient(-0.088, -0.83, 0.106, -0.85);
    for (const [x, c] of [
      [0, "#020c19"],
      [0.24, "#02101d"],
      [0.54, "#075477"],
      [0.73, "#5bdaf0"],
      [0.84, "#cdfaff"],
      [0.92, "#4bb7d5"],
      [1, "#063851"],
    ])
      sheen.addColorStop(x, c);
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.bezierCurveTo(0.006, -0.49, -0.27, -1.34, 0.16, -1.85);
    ctx.bezierCurveTo(0.013, -1.24, 0.19, -0.87, 0, 0);
    ctx.fillStyle = sheen;
    ctx.fill();
    ctx.restore();
  }
  ctx.restore();
  const shade = ctx.createLinearGradient(0, 0, 0, h);
  shade.addColorStop(0, "#02102144");
  shade.addColorStop(0.52, "#001226ab");
  shade.addColorStop(1, "#04111a05");
  ctx.fillStyle = shade;
  ctx.fillRect(0, 0, w, h);
  ctx.textAlign = "center";
  ctx.textBaseline = "middle";
  ctx.font =
    "560 " + Math.min(w * 0.182, h * 0.44) + 'px "Instrument Sans",system-ui';
  ctx.letterSpacing = -w * 0.009 + "px";
  ctx.fillStyle = "#effeff";
  ctx.fillText("Refraction", w / 2, h * 0.492, w * 0.89);
  return ctx.getImageData(0, 0, w, h).data;
}

export default function Lens() {
  const box = useRef(null),
    base = useRef(null),
    glass = useRef(null);
  useEffect(() => {
    let w,
      h,
      pixels,
      raf = 0,
      alive = true,
      goal = 0.5,
      x = 0.5,
      aspect = 0,
      morph = 0,
      manual = false,
      drag = false;
    const reduced = matchMedia("(prefers-reduced-motion: reduce)");
    const el = box.current,
      c = glass.current,
      ctx = c.getContext("2d");
    const clamp = (n, lo, hi) => Math.min(hi, Math.max(lo, n));
    function paint() {
      raf = 0;
      if (!pixels || !alive) return;
      x += (goal - x) * (reduced.matches ? 1 : 0.19);
      aspect += (morph - aspect) * (reduced.matches ? 1 : 0.17);
      const r = Math.round(Math.min(w * 0.133, h * 0.27) * (1 - aspect * 0.22));
      const extra = Math.round(aspect * Math.min(w * 0.135, h * 0.31));
      const half = extra + r,
        cx = Math.round(half + 2 + (w - 2 * half - 4) * x),
        cy = Math.round(h * 0.5);
      if (c.width !== half * 2 || c.height !== r * 2) {
        c.width = 2 * half;
        c.height = 2 * r;
      }
      c.style.width = (c.width / w) * 100 + "%";
      c.style.height = (c.height / h) * 100 + "%";
      c.style.left = (cx / w) * 100 + "%";
      const frame = ctx.createImageData(2 * half, 2 * r),
        out = frame.data;
      for (let j = -r; j < r; j++)
        for (let i = -half; i < half; i++) {
          const dx = i - clamp(i, -extra, extra),
            d = Math.hypot(dx, j);
          if (d > r) continue;
          const depth = 1 - d / r,
            bend = 0.46 * (1 - Math.sqrt(depth * (2 - depth)));
          const u = cx + i * 0.81 - dx * bend,
            v = cy + j * 0.81 - j * bend;
          const edge = Math.max(0, 1 - (depth * r) / 2.5);
          const glint =
            (155 * edge * Math.abs(dx + j)) / r + 18 * Math.pow(d / r, 5);
          let at = ((j + r) * 2 * half + i + half) * 4;
          for (let k = 0; k < 3; k++) {
            const split = (k - 1) * bend * 0.115;
            const sx = u + dx * split,
              sy = v + j * split;
            const a = Math.floor(sx),
              b = Math.floor(sy),
              fx = sx - a,
              fy = sy - b;
            const t = (b * w + a) * 4 + k,
              bottom = t + w * 4;
            const top = pixels[t] + fx * (pixels[t + 4] - pixels[t]);
            const low =
              pixels[bottom] + fx * (pixels[bottom + 4] - pixels[bottom]);
            out[at + k] = (top + (low - top) * fy) * 0.94 + glint + 4 * k;
          }
          out[at + 3] = 255;
        }
      ctx.putImageData(frame, 0, 0);
      if (Math.abs(x - goal) > 0.0005 || Math.abs(aspect - morph) > 0.0005)
        schedule();
    }
    function schedule() {
      if (!raf && alive) raf = requestAnimationFrame(paint);
    }
    function set(n) {
      goal = clamp(n, 0, 1);
      el.setAttribute("aria-valuenow", Math.round(goal * 100));
      schedule();
    }
    function scroll() {
      if (manual || drag || reduced.matches) return;
      const rect = el.getBoundingClientRect();
      if (rect.bottom < 0 || rect.top > innerHeight) return;
      const t = clamp(
        (innerHeight - rect.top) / (innerHeight + rect.height),
        0,
        1,
      );
      morph = clamp((t - 0.3) * 2.1, 0, 1);
      set(0.2 + 0.6 * t);
    }
    function resize() {
      if (!alive || !el.clientWidth || !el.clientHeight) return;
      const d = Math.min(1.6, devicePixelRatio, 1680 / el.clientWidth);
      w = Math.round(el.clientWidth * d);
      h = Math.round(el.clientHeight * d);
      pixels = artwork(base.current, w, h);
      scroll();
      schedule();
    }
    function pointer(e) {
      if (!drag && e.pointerType !== "mouse") return;
      const rect = el.getBoundingClientRect();
      manual = true;
      morph = drag ? 1 : 0.15;
      set((e.clientX - rect.x) / rect.width);
    }
    function start(e) {
      drag = true;
      el.setPointerCapture(e.pointerId);
      pointer(e);
    }
    function release() {
      drag = false;
      morph = 0.1;
      schedule();
    }
    function key(e) {
      if (!["ArrowLeft", "ArrowRight", "Home", "End"].includes(e.key)) return;
      e.preventDefault();
      manual = true;
      morph = 0.2;
      set(
        e.key === "Home"
          ? 0
          : e.key === "End"
            ? 1
            : goal + (e.key === "ArrowRight" ? 0.05 : -0.05),
      );
    }
    const obs = new ResizeObserver(resize);
    obs.observe(el);
    document.fonts.ready.then(resize);
    const events = {
      pointerdown: start,
      pointermove: pointer,
      pointerup: release,
      pointercancel: release,
      keydown: key,
    };
    for (const [event, fn] of Object.entries(events))
      el.addEventListener(event, fn);
    window.addEventListener("scroll", scroll, { passive: true });
    return () => {
      alive = false;
      cancelAnimationFrame(raf);
      obs.disconnect();
      window.removeEventListener("scroll", scroll);
      for (const [event, fn] of Object.entries(events))
        el.removeEventListener(event, fn);
    };
  }, []);
  return (
    <section className="optical">
      <div className="wrap">
        <div className="pair">
          <h2>Bend the light.</h2>
          <p>
            Drag the lens across the letters. On Windows, the effect is subtler
            so your icons stay easy to read.
          </p>
        </div>
        <div
          ref={box}
          className="art"
          role="slider"
          aria-label="Move the refraction lens"
          tabIndex={0}
          aria-valuemin={0}
          aria-valuemax={100}
          aria-valuenow={50}
        >
          <canvas ref={base} />
          <canvas ref={glass} />
        </div>
      </div>
    </section>
  );
}
