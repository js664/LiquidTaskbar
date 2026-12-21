import React, { useEffect, useRef } from "react";

// A pair of glass bead waves opens around the download link.
// Pointer and scroll wake the renderer. At rest it draws no frames.
export default function Tide() {
  const ref = useRef(null);
  useEffect(() => {
    const canvas = ref.current,
      parent = canvas.parentElement;
    const ctx = canvas.getContext("2d");
    const reduced = matchMedia("(prefers-reduced-motion: reduce)");
    let width,
      height,
      raf = 0,
      visible = false,
      phase = 0,
      target = 0,
      x = -500,
      y = -500,
      gx = x,
      gy = y;
    const bead = document.createElement("canvas");
    bead.width = bead.height = 64;
    const c = bead.getContext("2d"),
      gradient = c.createRadialGradient(22, 16, 1, 32, 32, 31);
    for (const [offset, color] of [
      [0, "white"],
      [0.18, "#b2f3ff"],
      [0.52, "#4984ff"],
      [0.87, "#183cd9"],
      [1, "#bdf9ff"],
    ])
      gradient.addColorStop(offset, color);
    c.fillStyle = gradient;
    c.beginPath();
    c.arc(32, 32, 31, 0, Math.PI * 2);
    c.fill();
    function draw() {
      raf = 0;
      if (!visible) return;
      x += (gx - x) * 0.18;
      y += (gy - y) * 0.18;
      phase += (target - phase) * 0.14;
      ctx.clearRect(0, 0, width, height);
      const step = Math.max(15, width / 66);
      for (let j = 0; j < 16; j++) {
        for (let i = -1; i < width / step + 2; i++) {
          const a = i * step + Math.sin(j * 0.23 + phase) * step * 0.6;
          const edge = Math.abs(a / width - 0.5) * 2;
          const angle = phase * 5 + (a / width) * 6.28 + j * 0.15;
          const amp = height * (0.046 + 0.09 * edge);
          for (const sign of [-1, 1]) {
            const b =
              height / 2 +
              sign *
                (height * (0.53 - j * 0.012) +
                  amp * Math.cos(angle + sign * 1.1));
            const dx = a - x,
              dy = b - y,
              force = Math.exp(-(dx * dx + dy * dy) / 10600);
            const radius = step * (0.1 + 0.38 * (1 - j / 16) + 0.42 * force);
            ctx.drawImage(
              bead,
              a + dx * force * 0.65 - radius,
              b + dy * force * 0.65 - radius,
              2 * radius,
              2 * radius,
            );
          }
        }
      }
      if (
        Math.abs(x - gx) + Math.abs(y - gy) + 100 * Math.abs(phase - target) >
        0.1
      )
        schedule();
    }
    function schedule() {
      if (!raf && visible) raf = requestAnimationFrame(draw);
    }
    function update(e) {
      if (!visible) return;
      const b = parent.getBoundingClientRect();
      target = reduced.matches
        ? 0
        : (innerHeight - b.top) / (innerHeight + b.height);
      if (e.type === "pointermove" && !reduced.matches) {
        gx = e.clientX - b.left;
        gy = e.clientY - b.top;
      }
      if (e.type === "pointerleave") gx = gy = -500;
      schedule();
    }
    const io = new IntersectionObserver(([e]) => {
      visible = e.isIntersecting;
      update(e);
    });
    const ro = new ResizeObserver(() => {
      const scale = Math.min(1.5, devicePixelRatio);
      width = parent.clientWidth;
      height = parent.clientHeight;
      canvas.width = width * scale;
      canvas.height = height * scale;
      ctx.setTransform(scale, 0, 0, scale, 0, 0);
      schedule();
    });
    io.observe(parent);
    ro.observe(parent);
    const events = [
      [window, "scroll"],
      [parent, "pointermove"],
      [parent, "pointerleave"],
      [reduced, "change"],
    ];
    events.forEach(([el, event]) =>
      el.addEventListener(event, update, { passive: true }),
    );
    return () => {
      io.disconnect();
      ro.disconnect();
      cancelAnimationFrame(raf);
      events.forEach(([el, event]) => el.removeEventListener(event, update));
    };
  }, []);
  return <canvas aria-hidden="true" ref={ref} className="tide" />;
}
