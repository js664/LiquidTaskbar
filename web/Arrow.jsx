import React, { useEffect, useRef } from "react";

// A rounded, extruded arrow. Reflect long studio lights across the bevel
// in object space so the highlights travel as the viewer turns it.
const fragment = `
precision highp float;
uniform vec2 rotation;
varying vec2 uv;
mat2 turn(float a){float c=cos(a),s=sin(a);return mat2(c,-s,s,c);}
float shape(vec3 p){
  p.xy=turn(.2)*p.xy;
  p.xz=turn(rotation.x)*p.xz;
  p.yz=turn(rotation.y)*p.yz;
  vec2 q=vec2(abs(p.x),p.y);
  vec2 stem=vec2(q.x-.146,abs(q.y-.1)-.54);
  vec2 wing=turn(.785398)*vec2(q.x-.20,q.y+.386);
  wing=abs(wing)-vec2(.426,.14);
  float a=length(max(stem,0.))+min(0.,max(stem.x,stem.y));
  float b=length(max(wing,0.))+min(0.,max(wing.x,wing.y));
  vec2 d=vec2(min(a,b),abs(p.z)-.087);
  return min(max(d.x,d.y),0.)+length(max(d,0.))-.092;
}
void main(){
  vec3 ray=normalize(vec3(uv,-3.6)),eye=vec3(0.,0.,3.6),p;
  float t=2.65,dist;
  for(int i=0;i<32;i++){
    p=eye+t*ray;
    dist=shape(p);
    if(dist<.0007||t>4.7) break;
    t+=dist;
  }
  if(dist>.003||t>4.7)discard;
  vec2 e=vec2(.001,0.);
  vec3 normal=normalize(vec3(shape(p+e.xyy)-shape(p-e.xyy),shape(p+e.yxy)-shape(p-e.yxy),shape(p+e.yyx)-shape(p-e.yyx)));
  vec3 r=reflect(ray,normal);
  float v=r.y+.46*sin(r.x*3.+r.z*1.6)+.28*p.x;
  vec3 col=mix(vec3(.016,.09,.51),vec3(.04,.37,1.),.5+.5*sin(v*6.));
  col=mix(col,vec3(.45,.93,1.),smoothstep(.42,.88,cos(v*5.)));
  col=mix(col,vec3(.96,1.,1.),smoothstep(.89,.99,cos(v*5.)));
  col+=vec3(.64,.62,1.)*pow(max(0.,cos(9.*r.x+3.*r.y)),32.);
  col+=vec3(.35,.8,1.)*pow(1.-abs(dot(ray,normal)),2.);
  gl_FragColor=vec4(col,1.);
}`;

export default function Arrow() {
  const ref = useRef(null);
  useEffect(() => {
    const el = ref.current,
      region = el.closest(".download-art");
    const gl = el.getContext("webgl", {
      alpha: true,
      antialias: false,
      powerPreference: "low-power",
      preserveDrawingBuffer: true,
    });
    if (!gl) return;
    const program = gl.createProgram();
    for (const [type, src] of [
      [
        gl.VERTEX_SHADER,
        "attribute vec2 p;varying vec2 uv;void main(){uv=p;gl_Position=vec4(p,0.,1.);}",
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
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) return;
    gl.useProgram(program);
    const buffer = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.bufferData(
      gl.ARRAY_BUFFER,
      new Float32Array([-1, -1, 3, -1, -1, 3]),
      gl.STATIC_DRAW,
    );
    const pos = gl.getAttribLocation(program, "p");
    gl.vertexAttribPointer(pos, 2, gl.FLOAT, false, 0, 0);
    gl.enableVertexAttribArray(pos);
    const rotation = gl.getUniformLocation(program, "rotation");
    const reduced = matchMedia("(prefers-reduced-motion: reduce)");
    let frame = 0,
      visible = false,
      x = 0,
      y = 0,
      tx = 0,
      ty = 0;
    function draw() {
      frame = 0;
      if (!visible) return;
      x += (tx - x) * 0.18;
      y += (ty - y) * 0.18;
      gl.clear(gl.COLOR_BUFFER_BIT);
      gl.uniform2f(rotation, 0.42 + x, -0.23 + y);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      el.style.opacity = "1";
      if (Math.abs(x - tx) + Math.abs(y - ty) > 0.002) wake();
    }
    function wake() {
      if (visible && !frame) frame = requestAnimationFrame(draw);
    }
    function move(event) {
      if (reduced.matches || event.pointerType === "touch") return;
      const r = region.getBoundingClientRect();
      tx = (0.5 - (event.clientX - r.left) / r.width) * 1.45;
      ty = ((event.clientY - r.top) / r.height - 0.5) * 1.15;
      wake();
    }
    function reset() {
      tx = ty = 0;
      wake();
    }
    const observer = new IntersectionObserver(([entry]) => {
      visible = entry.isIntersecting;
      wake();
    });
    observer.observe(el);
    region.addEventListener("pointermove", move);
    region.addEventListener("pointerleave", reset);
    return () => {
      observer.disconnect();
      cancelAnimationFrame(frame);
      region.removeEventListener("pointermove", move);
      region.removeEventListener("pointerleave", reset);
      gl.deleteBuffer(buffer);
      gl.deleteProgram(program);
    };
  }, []);
  return <canvas aria-hidden="true" ref={ref} width="560" height="560" />;
}
