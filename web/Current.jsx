import React, { useEffect, useRef, useState } from "react";

import { Pause, Play, ArrowDown } from "lucide-react";

// A continuous reflection field. The pointer bends the local surface normal,
// while scrolling changes the scale of the folds and the light source.
const fragment = `
precision highp float;
uniform vec2 size, cursor;
uniform float time, travel, pulse;
vec3 metal(float v) {
  vec3 c = mix(vec3(.006,.021,.095),vec3(.012,.14,.95),smoothstep(.0,.32,v));
  c=mix(c,vec3(.065,.42,1.),smoothstep(.28,.62,v));
  c=mix(c,vec3(.62,.85,1.),smoothstep(.59,.82,v));
  c=mix(c,vec3(1.,.992,.96),smoothstep(.82,.93,v));
  c=mix(c,vec3(.23,.48,1.),smoothstep(.93,.99,v));
  return c;
}
void main() {
  vec2 uv=gl_FragCoord.xy/size;
  vec2 ratio=vec2(size.x/size.y,1.);
  vec2 d=(uv-cursor)*ratio;
  float r=length(d);
  float t=time*.24+travel*2.35;
  vec2 p=(uv-.5)*ratio;
  p+=.045*(cursor-.5);
  p+=d*exp(-r*r*7.)*(.46+.33*sin(24.*r-time*3.));
  p+=.043*sin(44.*r-pulse*16.)*exp(-abs(r-pulse*.52)*12.)*(1.-pulse)*d/max(.01,r);
  p*=1.24-travel*.22;
  float u=p.x*.91-p.y*.36;
  float v=p.y+.33*sin(2.6*u+t)+.19*cos(u*4.3+p.y*2.-t*.7);
  float f=2.2*v+.53*sin(3.*u+v*3.-t)+.38*cos(3.2*v+t+u);
  float s=sin(f*3.2+u*.85+.36*sin(u*4.+t));
  float g=.48+.31*s+.17*sin(5.2*f-v*3.+t)+.065*cos(7.*u+v*3.);
  vec3 col=metal(clamp(g,0.,1.));
  float edge=smoothstep(.72,.99,cos(f*4.+u*.6+.44*sin(4.*u+t)));
  float bands=.5+.5*cos(f*53.+u*8.+t);
  col=mix(col,vec3(.74,.93,1.),edge*(.16+.42*pow(bands,4.)));
  col+=vec3(.63,.32,.07)*pow(max(0.,sin(f*3.8-.5*u-t*.6)),34.)*.65;
  col+=vec3(.32,.43,.69)*pow(max(0.,cos(f*12.+u*3.)),65.)*.44;
  col+=.03*(fract(sin(dot(gl_FragCoord.xy,vec2(12.9898,78.233)))*43758.54)-.5);
  gl_FragColor=vec4(col,1.);
}`;

export default function Current() {
  const ref = useRef(null),
    paused = useRef(false),
    resume = useRef(null);
  const [still, setStill] = useState(false);
  useEffect(() => {
    const canvas = ref.current,
      hero = canvas.closest("header"),
      track = hero.parentElement;
    const reduce = matchMedia(
      "(prefers-reduced-motion: reduce), (max-height:590px)",
    );
    const gl = canvas.getContext("webgl", {
      alpha: false,
      antialias: false,
      powerPreference: "low-power",
    });
    let draw;
    if (gl) {
      const program = gl.createProgram();
      for (const [type, src] of [
        [
          gl.VERTEX_SHADER,
          "attribute vec2 p;void main(){gl_Position=vec4(p,0.,1.);}",
        ],
        [gl.FRAGMENT_SHADER, fragment],
      ]) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader, src);
        gl.compileShader(shader);
        gl.attachShader(program, shader);
        gl.deleteShader(shader);
      }
      gl.linkProgram(program);
      if (gl.getProgramParameter(program, gl.LINK_STATUS)) {
        gl.useProgram(program);
        gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
        gl.bufferData(
          gl.ARRAY_BUFFER,
          new Float32Array([-1, -1, 3, -1, -1, 3]),
          gl.STATIC_DRAW,
        );
        const p = gl.getAttribLocation(program, "p");
        gl.enableVertexAttribArray(p);
        gl.vertexAttribPointer(p, 2, gl.FLOAT, false, 0, 0);
        const [size, cursor, time, travel, pulse] = [
          "size",
          "cursor",
          "time",
          "travel",
          "pulse",
        ].map((k) => gl.getUniformLocation(program, k));
        draw = (x, y, t, progress, wave) => {
          gl.uniform2f(size, canvas.width, canvas.height);
          gl.uniform2f(cursor, x, y);
          gl.uniform1f(time, t);
          gl.uniform1f(travel, progress);
          gl.uniform1f(pulse, wave);
          gl.drawArrays(gl.TRIANGLES, 0, 3);
        };
        canvas.style.opacity = 1;
      }
    }
    let frame = 0,
      prev = -100,
      t = 0,
      x = 0.6,
      y = 0.56,
      tx = x,
      ty = y,
      progress = 0,
      pressed = -2000,
      visible = true;
    const clamp = (v) => Math.min(1, Math.max(0, v));
    function paint(now) {
      frame = 0;
      if (!visible || document.hidden || !draw) return;
      const dt = now - prev;
      if (
        dt >= (Math.abs(tx - x) + Math.abs(ty - y) > 0.01 ? 14 : 31) ||
        reduce.matches
      ) {
        prev = now;
        if (!reduce.matches && !paused.current) t += Math.min(dt, 60) * 0.001;
        x += (tx - x) * 0.14;
        y += (ty - y) * 0.14;
        draw(x, y, t, progress, clamp((now - pressed) / 1100));
      }
      if (!reduce.matches && !paused.current) wake();
    }
    resume.current = wake;
    function wake() {
      if (!frame) frame = requestAnimationFrame(paint);
    }
    const nav = hero.querySelector("nav"),
      headline = hero.querySelector(".headline"),
      dive = hero.querySelector(".dive");
    const onScroll = () => {
      const b = track.getBoundingClientRect();
      progress = reduce.matches
        ? 0
        : clamp(-b.top / Math.max(1, b.height - hero.offsetHeight));
      nav.inert = headline.inert = progress > 0.17;
      dive.inert = progress < 0.75;
      const expand = clamp(progress * 3.6),
        merge =
          clamp((progress - 0.2) * 4.3) * (1 - clamp((progress - 0.62) * 4.5));
      const values = {
        expand,
        merge,
        leave: clamp(progress * 5),
        first:
          clamp((progress - 0.21) * 6) * (1 - clamp((progress - 0.53) * 8)),
        second: clamp((progress - 0.65) * 6),
      };
      for (const [key, val] of Object.entries(values))
        hero.style.setProperty("--" + key, val.toFixed(4));
    };
    const resize = () => {
      const dpr = Math.min(devicePixelRatio, 1.45, 1600 / hero.clientWidth);
      prev = -100;
      canvas.width = Math.round(hero.clientWidth * dpr);
      canvas.height = Math.round(hero.clientHeight * dpr);
      gl?.viewport(0, 0, canvas.width, canvas.height);
      onScroll();
      wake();
    };
    function move(e) {
      if (reduce.matches || paused.current) return;
      const box = hero.getBoundingClientRect();
      tx = clamp((e.clientX - box.x) / box.width);
      ty = 1 - clamp((e.clientY - box.y) / box.height);
      if (e.type === "pointerdown") pressed = performance.now();
    }
    const io = new IntersectionObserver(([e]) => {
      visible = e.isIntersecting;
      if (visible) wake();
    });
    io.observe(hero);
    const ro = new ResizeObserver(resize);
    ro.observe(hero);
    const events = [
      [window, "scroll", onScroll],
      [document, "visibilitychange", wake],
      [reduce, "change", resize],
      [hero, "pointermove", move],
      [hero, "pointerdown", move],
    ];
    events.forEach(([el, k, f]) =>
      el.addEventListener(k, f, { passive: true }),
    );
    if (!draw) hero.classList.add("fallback");
    resize();
    return () => {
      io.disconnect();
      ro.disconnect();
      cancelAnimationFrame(frame);
      events.forEach(([el, k, f]) => el.removeEventListener(k, f));
    };
  }, []);
  return (
    <>
      <canvas className="current-art" ref={ref} aria-hidden="true" />
      <span className="scroll-cue" aria-hidden="true">
        <ArrowDown size={17} />
        Scroll to explore
      </span>
      <button
        className="pause-art"
        aria-label={still ? "Play background" : "Pause background"}
        onClick={() => {
          paused.current = !paused.current;
          setStill(paused.current);
          if (!paused.current) resume.current();
        }}
      >
        {still ? (
          <Play size={16} fill="currentColor" />
        ) : (
          <Pause size={16} fill="currentColor" />
        )}
      </button>
    </>
  );
}
