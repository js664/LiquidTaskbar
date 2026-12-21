import React, { useEffect, useLayoutEffect, useRef, useState } from "react";
import {
  FolderOpen,
  Image as Photo,
  NotebookPen,
  Minus,
  Square,
  Copy,
  X,
  ArrowLeft,
  ArrowRight,
  ChevronRight,
  Home,
  Monitor,
  Download,
  Search,
  Move,
  RotateCcw,
  FileText,
} from "lucide-react";
import "./desktop.css";

const apps = [
  {
    name: "Pictures",
    Icon: FolderOpen,
    pos: [0.21, 0.17],
    compact: [0.84, 0.2],
  },
  { name: "Photos", Icon: Photo, pos: [0.75, 0.54], compact: [0.83, 0.64] },
  {
    name: "Notepad",
    Icon: NotebookPen,
    pos: [0.4, 0.48],
    compact: [0.66, 0.47],
  },
];
const clamp = (v) => Math.max(0, Math.min(1, v));
const start = () => apps.map(() => null);
function Glyph({ id }) {
  const Icon = apps[id].Icon;
  return (
    <span className={"glyph g" + id}>
      <Icon />
    </span>
  );
}

export default function Desktop({ scenes, scene, refract, single }) {
  const root = useRef(null),
    drag = useRef(null),
    positions = useRef(start());
  const [order, setOrder] = useState([0, 1]),
    [max, setMax] = useState(null);
  const [photo, setPhoto] = useState(2),
    [moved, setMoved] = useState(false);
  const [large, setLarge] = useState(false);
  // Chromium bends the live composited desktop directly. Other browsers
  // and oversized lenses use Glisse's renderer for the entire desktop.
  const drawn = large || !/Chrom(e|ium)\//.test(navigator.userAgent);
  useEffect(() => {
    const bar = root.current.nextElementSibling;
    const ro = new ResizeObserver(() =>
      setLarge(single && bar.offsetWidth * bar.offsetHeight > 79000),
    );
    ro.observe(bar);
    return () => ro.disconnect();
  }, [single]);
  function bounds(win) {
    const el = root.current;
    return [
      Math.max(1, el.clientWidth - win.offsetWidth - 12),
      Math.max(
        1,
        el.clientHeight -
          el.nextElementSibling.offsetHeight -
          win.firstElementChild.offsetHeight -
          36,
      ),
    ];
  }
  function position(id) {
    return (
      positions.current[id] ??
      (root.current.clientWidth < 700 ? apps[id].compact : apps[id].pos)
    );
  }
  function place(win, id, [w, h] = bounds(win)) {
    const [x, y] = position(id);
    win.style.transform =
      "translate3d(" +
      Math.round(6 + x * w) +
      "px," +
      Math.round(6 + y * h) +
      "px,0)";
  }
  useLayoutEffect(() => {
    const el = root.current;
    function layout() {
      el.querySelectorAll(".desk-window").forEach((win) =>
        place(win, Number(win.dataset.id)),
      );
    }
    layout();
    const ro = new ResizeObserver(layout);
    ro.observe(el);
    ro.observe(el.nextElementSibling);
    return () => ro.disconnect();
  }, [order, max]);
  function open(id) {
    setOrder((list) =>
      list.at(-1) === id ? list : [...list.filter((i) => i !== id), id],
    );
  }
  function close(id) {
    setOrder((list) => list.filter((i) => i !== id));
    setMax((current) => (current === id ? null : current));
  }
  function reset() {
    positions.current = start();
    setOrder([0, 1]);
    setMax(null);
    setMoved(false);
    setPhoto(2);
  }
  function begin(e, id) {
    if (!e.isPrimary || e.button !== 0) return;
    if (e.target.closest("button")) return;
    open(id);
    if (max === id) return;
    const win = e.currentTarget;
    const [w, h] = bounds(win);
    drag.current = {
      id,
      win,
      w,
      h,
      x: e.clientX,
      y: e.clientY,
      origin: position(id),
      pointer: e.pointerId,
    };
    root.current.setPointerCapture(e.pointerId);
    win.dataset.dragging = "";
  }
  // Shortcuts spring back on release so they cannot get lost under a window.
  function grabShortcut(e) {
    if (!e.isPrimary || e.button !== 0) return;
    const icon = e.currentTarget;
    delete icon.dataset.travelled;
    const r = icon.getBoundingClientRect(),
      box = root.current.getBoundingClientRect();
    drag.current = {
      icon,
      pointer: e.pointerId,
      x: e.clientX,
      y: e.clientY,
      left: box.left - r.left,
      right: box.right - r.right,
      top: box.top - r.top,
      bottom: box.bottom - r.bottom,
    };
    icon.setPointerCapture(e.pointerId);
  }
  function move(e) {
    const d = drag.current;
    if (!d || d.pointer !== e.pointerId) return;
    const dx = e.clientX - d.x,
      dy = e.clientY - d.y;
    if (d.icon) {
      if (Math.hypot(dx, dy) > 4) {
        d.icon.dataset.travelled = "";
        d.icon.dataset.dragging = "";
        if (!moved) setMoved(true);
      }
      if (d.icon.hasAttribute("data-dragging")) {
        const x = Math.max(d.left, Math.min(dx, d.right)),
          y = Math.max(d.top, Math.min(dy, d.bottom));
        d.icon.style.transform = "translate3d(" + x + "px," + y + "px,0)";
      }
      return;
    }
    positions.current[d.id] = [
      clamp(d.origin[0] + dx / d.w),
      clamp(d.origin[1] + dy / d.h),
    ];
    place(d.win, d.id, [d.w, d.h]);
    if (!moved && Math.hypot(dx, dy) > 3) setMoved(true);
  }
  function finish(e) {
    const d = drag.current;
    if (!d || e.pointerId !== d.pointer) return;
    if (d.icon) {
      delete d.icon.dataset.dragging;
      d.icon.style.transform = "";
    } else delete d.win.dataset.dragging;
    drag.current = null;
  }
  function key(e, id) {
    if (e.target !== e.currentTarget) return;
    if (e.key === "Escape") {
      close(id);
      return;
    }
    const direction = {
      ArrowUp: [0, -1],
      ArrowDown: [0, 1],
      ArrowRight: [1, 0],
      ArrowLeft: [-1, 0],
    }[e.key];
    if (!direction || max === id) return;
    e.preventDefault();
    open(id);
    positions.current[id] = position(id).map((v, i) =>
      clamp(v + direction[i] * 0.08),
    );
    setMoved(true);
    place(e.currentTarget, id);
  }
  return (
    <div
      ref={root}
      className="desktop"
      data-glisse-backdrop={refract && drawn ? "" : undefined}
      onPointerMove={move}
      onLostPointerCapture={finish}
      onPointerUp={finish}
      onPointerCancel={finish}
    >
      <img
        className="wallpaper"
        src={"./" + scenes[scene][1] + ".webp"}
        alt=""
        draggable="false"
      />
      <div className="shortcuts">
        {apps.map(({ name }, i) => (
          <button
            type="button"
            key={name}
            onPointerDown={grabShortcut}
            onClick={(e) => {
              if (!e.detail || !e.currentTarget.hasAttribute("data-travelled"))
                open(i);
            }}
            aria-label={"Open " + name}
          >
            <Glyph id={i} />
            {name}
          </button>
        ))}
      </div>
      {order.map((id) => {
        const name = apps[id].name;
        const full = max === id;
        const title =
          id === 1 ? scenes[photo][0] + ".jpg" : id === 2 ? "Notes.txt" : name;
        return (
          <section
            className={"desk-window win" + id}
            key={id}
            data-id={id}
            data-max={full}
            aria-label={name + " window. Drag or use arrow keys to move."}
            tabIndex={0}
            onKeyDown={(e) => key(e, id)}
            onPointerDown={(e) => begin(e, id)}
            onDragStart={(e) => e.preventDefault()}
          >
            <div className="caption">
              <Glyph id={id} />
              <span>{title}</span>
              <button aria-label={"Minimize " + name} onClick={() => close(id)}>
                <Minus />
              </button>
              <button
                aria-label={(full ? "Restore " : "Maximize ") + name}
                onClick={() => {
                  open(id);
                  setMax(full ? null : id);
                }}
              >
                {full ? <Copy /> : <Square />}
              </button>
              <button aria-label={"Close " + name} onClick={() => close(id)}>
                <X />
              </button>
            </div>
            {id === 0 ? (
              <>
                <div className="address">
                  <ArrowLeft />
                  <ArrowRight />
                  <span>
                    <Monitor />
                    <ChevronRight />
                    Pictures
                  </span>
                  <Search />
                </div>
                <div className="explorer">
                  <aside>
                    <span>
                      <Home />
                      Home
                    </span>
                    <span>
                      <Monitor />
                      Desktop
                    </span>
                    <span>
                      <Download />
                      Downloads
                    </span>
                    <span>
                      <Photo />
                      Pictures
                    </span>
                  </aside>
                  <div className="files">
                    {scenes.map(([label, src], i) => (
                      <button
                        key={src}
                        onClick={() => {
                          setPhoto(i);
                          open(1);
                        }}
                        aria-label={"View " + label}
                      >
                        <img
                          draggable="false"
                          alt=""
                          src={"./" + src + ".webp"}
                        />
                        {label}
                      </button>
                    ))}
                  </div>
                </div>
                <div className="statusline">3 items</div>
              </>
            ) : id === 1 ? (
              <img
                className="photo"
                src={"./" + scenes[photo][1] + ".webp"}
                draggable="false"
                alt={scenes[photo][0]}
              />
            ) : (
              <>
                <div className="note-menu">File　 Edit　 View</div>
                <div className="paper">
                  <FileText />
                  Weekend trip
                  <br />
                  01　Alpine night
                  <br />
                  02　Golden valley
                  <br />
                  03　Mountain lake
                </div>
              </>
            )}
          </section>
        );
      })}
      <div className="desk-tools">
        {!moved && (
          <span>
            <Move />
            Drag a window behind the taskbar
          </span>
        )}
        <button
          aria-label="Reset desktop layout"
          title="Reset desktop layout"
          onClick={reset}
        >
          <RotateCcw />
        </button>
      </div>
    </div>
  );
}
