import React, { useEffect, useState } from "react";
import { createRoot } from "react-dom/client";
import { Glass, Slider } from "glisse";
import "glisse/styles.css";
import {
  Download,
  Search,
  Wifi,
  Volume2,
  BatteryFull,
  CloudSun,
  ChevronUp,
  Plus,
  Folder,
  Terminal,
  Settings,
  ArrowUpRight,
  Monitor,
  PanelsTopLeft,
  Maximize,
  Layers,
} from "lucide-react";
import {
  faGithub,
  faSpotify,
  faChrome,
  faDiscord,
} from "@fortawesome/free-brands-svg-icons";
import "./style.css";
import Lens from "./Lens.jsx";
import "./motion.css";
import "./display.css";
import "./flow.css";
import Current from "./Current.jsx";
import Tide from "./Tide.jsx";

const repo = "https://github.com/js664/LiquidTaskbar";
const exe = repo + "/releases/latest/download/LiquidTaskbar-Setup-x64.exe";
const scenes = [
  ["Alpine night", 4],
  ["Golden valley", 3],
  ["Mountain lake", 6],
];
const modes = [
  "Windows Default",
  "Opaque",
  "Clear",
  "Blur",
  "Acrylic",
  "Liquid Glass",
];
const descriptions = [
  "Windows draws its usual background.",
  "A solid fill keeps the icons easy to read.",
  "Let the wallpaper show through.",
  "Soften the wallpaper behind the full bar.",
  "Add a tinted Windows acrylic background.",
  "Separate Widgets, apps and the system tray into floating groups.",
];
function Brand({ icon, size = 20 }) {
  let [w, h, , , path] = icon.icon;
  return (
    <svg
      aria-hidden="true"
      width={size}
      height={size}
      viewBox={"0 0 " + w + " " + h}
    >
      <path fill="currentColor" d={path} />
    </svg>
  );
}
function Logo() {
  return (
    <a className="logo" href="#home">
      <i aria-hidden="true" />
      Liquid Taskbar
    </a>
  );
}
function Get({ light = false }) {
  return (
    <a className={"ts-button " + (light ? "light" : "")} href={exe}>
      <Download size={20} /> Download for Windows
    </a>
  );
}
function Pill({ children, type }) {
  function move(e) {
    const rect = e.currentTarget.getBoundingClientRect();
    e.currentTarget.style.setProperty("--x", e.clientX - rect.left + "px");
  }
  return (
    <Glass
      variant="clear"
      className={"pill " + type}
      onPointerMove={move}
      onPointerDown={move}
    >
      {children}
    </Glass>
  );
}
function System() {
  return (
    <Pill type="system">
      <ChevronUp />
      <Wifi />
      <Volume2 />
      <BatteryFull />
      <span>
        10:24<small>21/06/2026</small>
      </span>
    </Pill>
  );
}
function Bar({ mode = 5, single = false }) {
  return (
    <div
      className={"bar m" + mode}
      data-glisse-refraction={mode === 5 ? undefined : "off"}
      role="img"
      aria-label={
        modes[mode] +
        (single ? " in one rounded bar" : "") +
        " preview with weather, Start, Search, apps and the clock"
      }
    >
      <div className="joined" aria-hidden="true" />
      <Pill type="weather">
        <span className="sun">
          <CloudSun strokeWidth={2.2} />
        </span>
        <span>
          18°C<small>Partly cloudy</small>
        </span>
      </Pill>
      <Pill type="apps">
        <i className="windows" />
        <span className="search">
          <Search /> <span>Search</span>
        </span>
        <i className="folder">
          <Folder fill="#ffc34e" strokeWidth={1.6} />
        </i>
        <i className="chrome">
          <Brand icon={faChrome} />
        </i>
        <i className="music">
          <Brand icon={faSpotify} />
        </i>
        <i className="chat">
          <Brand icon={faDiscord} />
        </i>
        <i className="term">
          <Terminal />
        </i>
        <i className="gear">
          <Settings />
        </i>
      </Pill>
      <System />
    </div>
  );
}
function Scene({ scene, refract = false }) {
  return (
    <div className="land" aria-hidden="true">
      {scenes.map(([name, id], i) => (
        <img
          key={id}
          src={"./" + id + ".webp"}
          alt=""
          fetchPriority={i ? "low" : "high"}
          data-glisse-backdrop={refract && i === scene ? "" : undefined}
          className={i === scene ? "current" : ""}
        />
      ))}
    </div>
  );
}
function Choice({ scene, setScene }) {
  return (
    <div className="choice" role="group" aria-label="Preview wallpaper">
      {scenes.map(([name, id], i) => (
        <button
          type="button"
          key={id}
          title={name}
          aria-label={name}
          aria-pressed={i === scene}
          onClick={() => setScene(i)}
          style={{ backgroundImage: "url(./" + id + ".webp)" }}
        />
      ))}
    </div>
  );
}
function Hero() {
  return (
    <div className="journey" id="home">
      <header className="hero">
        <nav>
          <Logo />
          <div>
            <a href="#preview">Try it</a>
            <a href="#install">Install</a>
            <a href="#faq">FAQ</a>
            <a href={repo} aria-label="GitHub repository">
              <Brand icon={faGithub} size={23} />
              <span>GitHub</span>
            </a>
          </div>
        </nav>
        <div className="fluid">
          <Current />
          <div className="story-words" aria-hidden="true">
            <span>One bar.</span>
            <span>Three groups.</span>
          </div>
          <a className="dive" href="#preview">
            Try the finishes
          </a>
        </div>
        <div className="subject">
          <Bar />
        </div>
        <div className="headline">
          <h1 className="ts-title" aria-label="Liquid Taskbar">
            {[..."Liquid Taskbar"].map((char, i) => (
              <span key={i} style={{ "--i": i }} aria-hidden="true">
                {char === " " ? "\u00a0" : char}
              </span>
            ))}
          </h1>
          <div className="lead">
            <p>Give your Windows 11 taskbar a liquid glass finish.</p>
            <Get light />
          </div>
        </div>
      </header>
    </div>
  );
}
function Demo({ scene, setScene }) {
  const [mode, setMode] = useState(5);
  const [peek, setPeek] = useState(null);
  const [single, setSingle] = useState(false);
  const [tint, setTint] = useState(12);
  const finish = peek ?? mode;
  const option = (i) => (
    <button
      key={i}
      aria-pressed={mode === i}
      onClick={() => {
        setMode(i);
        setPeek(null);
      }}
      onPointerEnter={(e) => {
        if (e.pointerType === "mouse") setPeek(i);
      }}
      onPointerLeave={() => setPeek(null)}
      onBlur={() => setPeek(null)}
    >
      <span
        aria-hidden="true"
        className={"sample sample" + i}
        style={{
          "--land":
            "url(" +
            new URL("./" + scenes[scene][1] + ".webp", document.baseURI).href +
            ")",
        }}
      >
        <b />
        <b />
        <b />
      </span>
      {modes[i]}
    </button>
  );
  return (
    <section id="preview" className="wrap demo">
      <div className="pair">
        <h2>Make it yours.</h2>
        <p aria-live="polite">
          {finish === 5 && single
            ? "Keep every icon on one continuous piece of glass."
            : descriptions[finish]}
        </p>
      </div>
      <div
        className="stage"
        data-joined={finish === 5 && single}
        style={{ "--tint": tint / 100 }}
      >
        <Scene scene={scene} refract={finish === 5} />
        <Choice scene={scene} setScene={setScene} />
        <Bar mode={finish} single={finish === 5 && single} />
      </div>
      <div className="tuning" hidden={mode !== 5}>
        <button
          className="switch"
          role="switch"
          aria-checked={single}
          onClick={() => setSingle(!single)}
        >
          <i />
          One rounded bar
        </button>
        <div className="tint-control">
          <span>Tint {tint}%</span>
          <Slider
            min={0}
            max={100}
            value={tint}
            onValueChange={setTint}
            aria-label="Glass tint percent"
          />
          <button onClick={() => setTint(12)}>Reset</button>
        </div>
      </div>
      <div className="modes primary" role="group" aria-label="Taskbar preview">
        {option(0)}
        {option(5)}
      </div>
      <details
        className="legacy"
        onToggle={(e) => {
          if (!e.currentTarget.open) {
            setPeek(null);
            if (mode !== 0 && mode !== 5) setMode(5);
          }
        }}
      >
        <summary>
          Legacy options <Plus size={17} />
        </summary>
        <div className="modes" role="group" aria-label="Legacy options">
          {[1, 2, 3, 4].map(option)}
        </div>
      </details>
      <small className="caption">
        Interactive illustration. The app uses your own wallpaper and icons.
      </small>
    </section>
  );
}
const states = [
  ["Desktop", Monitor, 5],
  ["Visible window", PanelsTopLeft, 5],
  ["Maximized window", Maximize, 0],
  ["Start opened", Layers, 0],
  ["Search opened", Search, 5],
  ["Task View opened", Layers, 0],
];
function Profiles() {
  const [selected, set] = useState(0);
  return (
    <section className="wrap split" id="profiles">
      <div>
        <h2>
          Change with
          <br />
          your windows.
        </h2>
        <p>
          Keep glass on the desktop and bring back the Windows default when an
          app fills the screen. Pick a state to see a sample setup.
        </p>
      </div>
      <div className="profiles">
        {states.map(([s, Icon, m], i) => (
          <button key={s} onClick={() => set(i)} aria-pressed={selected === i}>
            <Icon size={18} />
            {s}
            <span>{modes[m]}</span>
          </button>
        ))}
        <div className="mini">
          <Bar mode={states[selected][2]} />
        </div>
      </div>
    </section>
  );
}
function Hover() {
  const [on, toggle] = useState(true);
  return (
    <section className="band">
      <div className="wrap split">
        <div className={"closeup " + (on ? "" : "still")}>
          <System />
        </div>
        <div>
          <h2>
            Light follows
            <br />
            your pointer.
          </h2>
          <p>
            Move across the glass or touch it. Switch highlights off for a still
            finish.
          </p>
          <button
            className="switch"
            role="switch"
            aria-checked={on}
            onClick={() => toggle(!on)}
          >
            <i />
            Hover highlights
          </button>
        </div>
      </div>
    </section>
  );
}
function Install() {
  return (
    <section className="wrap split install" id="install">
      <div>
        <h2>Get it running.</h2>
        <p>Windows 11 x64 · Preview 0.3.0</p>
        <Get light />
        <a className="textlink" href={repo + "/releases/latest"}>
          Release notes and checksums <ArrowUpRight size={16} />
        </a>
      </div>
      <ol>
        <li>
          <h3>Close other taskbar tools.</h3>
          <p>
            Use a centered taskbar and enable Widgets to see all three groups.
          </p>
        </li>
        <li>
          <h3>Run the installer.</h3>
          <p>
            Choose whether to start at sign-in. This preview is unsigned. Check
            the source and SHA-256 digest before running it.
          </p>
        </li>
        <li>
          <h3>Find the blue bubble.</h3>
          <p>
            Right-click it in the notification area to pick a finish, set an
            accent color or pause effects.
          </p>
        </li>
      </ol>
    </section>
  );
}
const faq = [
  [
    "Why does glass disappear when I open an app?",
    "Open Automatic changes and check App visible and App maximized. Choose Keep current to use your default style in both cases.",
  ],
  [
    "What bends behind the glass?",
    "When a window extends under the taskbar, the app uses Windows Magnification to bend a narrow strip of its live content. The buttons stay sharp. The web lens exaggerates the effect so you can see it. Turn off refraction under Effects and appearance for lower memory use.",
  ],
  [
    "Where are Clear, Blur and Acrylic?",
    "In any profile, open Legacy options to choose Opaque, Clear, Blur or Acrylic. Your saved profiles still work.",
  ],
  [
    "Do I need TranslucentTB?",
    "No. Liquid Taskbar runs independently. Exit any other taskbar styling utility before starting it.",
  ],
  [
    "Does it work with multiple monitors?",
    "This preview targets the primary, centered Windows 11 taskbar. Secondary displays and custom shells are untested.",
  ],
  [
    "What runs in Explorer?",
    "Windows XAML Diagnostics loads GlassHost.dll to style the taskbar and keep preview titles readable. The app uses Windows Composition for the glass. It does not replace Windows files.",
  ],
  [
    "How do I restore my taskbar?",
    "Choose Pause or Quit in Quick Options. To remove the app, quit it, then use Settings → Apps → Installed apps. If Windows reports a locked helper, disable start at sign-in, sign out and back in, then uninstall.",
  ],
  [
    "Is it free?",
    "Personal and other qualifying noncommercial use is free under PolyForm Noncommercial 1.0.0. Review the license before distributing or modifying the project.",
  ],
];
function App() {
  const [scene, setScene] = useState(0);
  const [effects, showEffects] = useState(false);
  useEffect(() => {
    const reduce = matchMedia("(prefers-reduced-motion: reduce)");
    const btns = [
      ...document.querySelectorAll(".ts-button, .dive, .modes button"),
    ];
    function follow(e) {
      if (reduce.matches || e.pointerType !== "mouse") return;
      const b = this.getBoundingClientRect();
      this.style.translate =
        (e.clientX - b.x - b.width / 2) * 0.1 +
        "px " +
        (e.clientY - b.y - b.height / 2) * 0.22 +
        "px";
    }
    function reset() {
      this.style.translate = "";
    }
    btns.forEach((b) => {
      b.addEventListener("pointermove", follow);
      b.addEventListener("pointerleave", reset);
    });

    return () => {
      btns.forEach((b) => {
        b.removeEventListener("pointermove", follow);
        b.removeEventListener("pointerleave", reset);
      });
    };
  }, []);
  useEffect(() => {
    const observer = new IntersectionObserver(
      (entries) =>
        entries.forEach((e) => {
          if (e.isIntersecting) {
            e.target.classList.add("in");
            observer.unobserve(e.target);
          }
        }),
      { rootMargin: "0px 0px 10% 0px" },
    );
    document
      .querySelectorAll("section")
      .forEach((node) => observer.observe(node));
    const motion = window.matchMedia("(prefers-reduced-motion: reduce)");
    const panels = [...document.querySelectorAll("main > section")];
    let frame = 0;
    const paint = () => {
      frame = 0;
      document.documentElement.style.setProperty(
        "--read",
        scrollY /
          Math.max(1, document.documentElement.scrollHeight - innerHeight),
      );
      for (const node of panels) {
        const r = node.getBoundingClientRect();
        if (r.bottom < 0 || r.top > innerHeight) continue;
        const t = (innerHeight - r.top) / (innerHeight + r.height);
        node.style.setProperty(
          "--pass",
          motion.matches ? 0 : (t - 0.5).toFixed(4),
        );
        node.style.setProperty(
          "--open",
          motion.matches ? 1 : Math.min(1, Math.max(0, t * 3.25)).toFixed(4),
        );
      }
    };
    const update = () => {
      if (!frame) frame = requestAnimationFrame(paint);
    };
    paint();
    window.addEventListener("scroll", update, { passive: true });
    window.addEventListener("resize", update);
    motion.addEventListener("change", update);
    return () => {
      observer.disconnect();
      window.removeEventListener("scroll", update);
      window.removeEventListener("resize", update);
      motion.removeEventListener("change", update);
      cancelAnimationFrame(frame);
    };
  }, []);
  return (
    <>
      <Hero />
      <main>
        <Demo {...{ scene, setScene }} />
        <Lens />
        <Profiles />
        <Hover />
        <section className="wrap split details">
          <div>
            <h2>One tray menu.</h2>
            <p>
              Windows still handles clicks, previews and keyboard shortcuts. The
              glass sits behind the taskbar buttons.
            </p>
            <p>
              Open Effects and appearance to use one rounded bar, hide Widgets,
              or adjust the glass tint all the way down to zero.
            </p>
            <a className="textlink" href={repo + "#window-rules"}>
              See a rule example <ArrowUpRight size={16} />
            </a>
          </div>
          <div className="panel-view">
            <div className="screens">
              <img
                loading="lazy"
                src="./menu.png"
                aria-hidden={effects}
                alt="Quick Options showing Windows Default, Liquid Glass and Legacy options"
              />
              <img
                loading="lazy"
                src="./appearance.png"
                aria-hidden={!effects}
                alt="Glass tint, one rounded bar and the Widgets visibility control"
              />
            </div>
            <div
              className="tabs"
              role="group"
              aria-label="View a settings panel"
            >
              <button
                onClick={() => showEffects(false)}
                aria-pressed={!effects}
              >
                Quick Options
              </button>
              <button onClick={() => showEffects(true)} aria-pressed={effects}>
                Appearance
              </button>
            </div>
          </div>
        </section>
        <Install />
        <section className="wrap split faq" id="faq">
          <h2>Questions</h2>
          <div>
            {faq.map(([q, a]) => (
              <details key={q}>
                <summary>
                  {q}
                  <Plus size={19} />
                </summary>
                <p>{a}</p>
              </details>
            ))}
          </div>
        </section>
        <section className="end">
          <Tide />
          <h2>Ready for Windows 11?</h2>
          <Get light />
          <p>Free for noncommercial use · Windows 11 x64</p>
        </section>
      </main>
      <footer className="wrap">
        <Logo />
        <a href={repo}>Source</a>
        <a href={repo + "/issues"}>Report a bug</a>
        <a href="./PolyForm.txt">License</a>
        <a href="./credits.txt">Credits</a>
      </footer>
    </>
  );
}
createRoot(document.getElementById("root")).render(<App />);
