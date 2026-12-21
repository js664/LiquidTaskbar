import React, { useEffect, useRef, useState } from "react";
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
  RotateCcw,
} from "lucide-react";
import {
  faGithub,
  faSpotify,
  faChrome,
  faDiscord,
} from "@fortawesome/free-brands-svg-icons";
import "./style.css";
import "./display.css";
import "./flow.css";
import Desktop from "./Desktop.jsx";
import Arrow from "./Arrow.jsx";
import "./motion.css";
import Current from "./Current.jsx";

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
// Read the actual capsule bounds, including the caps. Pointer coordinates
// stay in CSS pixels and never move the content under the pointer.
function locate(event) {
  const panel = event.currentTarget;
  const r = panel.getBoundingClientRect();
  const x = event.clientX - r.left,
    y = event.clientY - r.top;
  const vars = panel.style;
  vars.setProperty("--lg-x", x + "px");
  vars.setProperty("--lg-y", y + "px");
  vars.setProperty("--reflection", 1 - y / r.height);
  panel.dataset.lit = "";
}
function unlight(e) {
  delete e.currentTarget.dataset.lit;
}
function Surface({ children, type }) {
  return (
    <Glass
      variant="clear"
      className={"surface " + type}
      onPointerEnter={locate}
      onPointerMove={locate}
      onPointerDown={locate}
      onPointerLeave={unlight}
      onPointerCancel={unlight}
      onPointerUp={(e) => {
        if (e.pointerType !== "mouse") unlight(e);
      }}
    >
      <span className="specular" aria-hidden="true" />
      {children}
    </Glass>
  );
}
const Material = React.createContext(false);
function Pill({ children, type }) {
  const simple = React.useContext(Material);
  return simple ? (
    <div className={"pill " + type}>
      {simple === "animated" && <Surface type="separate" />}
      {children}
    </div>
  ) : (
    <Surface type={"pill " + type}>{children}</Surface>
  );
}
function Clock() {
  const [date, setDate] = useState(() => new Date());
  useEffect(() => {
    const timer = setInterval(() => setDate(new Date()), 15000);
    return () => clearInterval(timer);
  }, []);
  return (
    <span>
      {date.toLocaleTimeString([], {
        hour: "2-digit",
        minute: "2-digit",
        hour12: false,
      })}
      <small>{date.toLocaleDateString("en-GB")}</small>
    </span>
  );
}
function System() {
  return (
    <Pill type="system">
      <ChevronUp />
      <Wifi />
      <Volume2 />
      <BatteryFull />
      <Clock />
    </Pill>
  );
}
function Bar({ animated = false, mode = 5, single = false }) {
  const row = (
    <>
      {" "}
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
    </>
  );
  return (
    <div
      className={"bar m" + mode}
      role="img"
      aria-label={modes[mode] + (single ? ", one rounded bar" : "")}
    >
      {animated && <Surface type="joined" />}
      <Material.Provider value={animated ? "animated" : mode !== 5 || single}>
        {single ? <Surface type="continuous">{row}</Surface> : row}
      </Material.Provider>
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
            <span>Liquid</span>
            <span>Glass</span>
          </div>
          <a className="dive" href="#preview">
            Test it out
          </a>
        </div>
        <div className="subject">
          <Bar animated />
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
            <p>Liquid glass for the Windows&nbsp;11 taskbar.</p>
            <Get light />
          </div>
        </div>
      </header>
    </div>
  );
}

function Letters({ text }) {
  return (
    <span className="letters" aria-label={text}>
      {[...text].map((c, i) => (
        <span aria-hidden="true" key={i} style={{ "--i": i }}>
          {c === " " ? "\u00a0" : c}
        </span>
      ))}
    </span>
  );
}
function Demo() {
  const [mode, select] = useState(5);
  const [scene, setScene] = useState(0);
  const [single, setSingle] = useState(false);
  const [tint, setTint] = useState(12);
  const [visible, show] = useState(false);
  const stage = useRef(null);
  useEffect(() => {
    const io = new IntersectionObserver(
      ([entry]) => show(entry.isIntersecting),
      { rootMargin: "80px" },
    );
    io.observe(stage.current);
    return () => io.disconnect();
  }, []);
  const option = (i) => (
    <button
      type="button"
      key={i}
      aria-pressed={i === mode}
      onClick={() => select(i)}
    >
      {modes[i]}
    </button>
  );
  const glass = mode === 5;
  return (
    <section id="preview" className="demo">
      <div className="demo-head">
        <h2>
          <Letters text="Test it out" />
        </h2>
        <Choice scene={scene} setScene={setScene} />
      </div>
      <div className="stage" ref={stage} style={{ "--tint": tint / 100 }}>
        <Desktop
          scenes={scenes}
          scene={scene}
          refract={glass && visible}
          single={single}
        />
        <Bar mode={mode} single={glass && single} />
      </div>
      <div className="deck">
        <div className="modes primary" role="group" aria-label="Taskbar finish">
          {option(5)}
          {option(0)}
        </div>
        <div className="tuning" hidden={!glass}>
          <button
            className="switch"
            type="button"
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
            <button
              type="button"
              title="Reset tint to 12%"
              aria-label="Reset tint to 12%"
              onClick={() => setTint(12)}
            >
              <RotateCcw size={18} />
            </button>
          </div>
        </div>
        <details
          className="legacy"
          onToggle={(e) => {
            if (!e.currentTarget.open && mode > 0 && mode < 5) select(5);
          }}
        >
          <summary>
            Legacy options <Plus size={17} />
          </summary>
          <div className="modes" role="group" aria-label="Legacy options">
            {[1, 2, 3, 4].map(option)}
          </div>
        </details>
      </div>
    </section>
  );
}
const notes = [
  [
    "Installation",
    "Quit other taskbar tools and any previous copy of Liquid Taskbar. Run the installer, then click the blue bubble in the notification area. For the portable version, extract the whole ZIP before opening LiquidTaskbar.exe.",
  ],
  [
    "Supported displays",
    "The preview targets the primary monitor with a centered Windows 11 taskbar. Secondary displays and custom shells are untested.",
  ],
  [
    "Glass disappears when an app opens",
    "Under Automatic changes, set App visible and App maximized to Keep current.",
  ],
  [
    "What runs in Explorer?",
    "Windows loads GlassHost.dll to style the taskbar and window previews. Refraction processes a narrow strip of the screen in memory. The app doesn’t save or upload images.",
  ],
  [
    "Restore the Windows taskbar",
    "Choose Pause or Quit from the tray menu. To uninstall, quit first, then open Settings → Apps → Installed apps.",
  ],
];
function App() {
  useEffect(() => {
    const io = new IntersectionObserver(
      (entries) => {
        for (const entry of entries)
          if (entry.isIntersecting) {
            entry.target.classList.add("shown");
            io.unobserve(entry.target);
          }
      },
      { threshold: 0.08 },
    );
    document
      .querySelectorAll(
        ".demo-head,.stage,.deck,.download-art,#faq details,footer",
      )
      .forEach((el) => io.observe(el));
    return () => io.disconnect();
  }, []);
  return (
    <>
      <Hero />
      <main>
        <Demo />
        <section id="install">
          <div className="download-art">
            <div className="downloads">
              <h2>
                Windows
                <br />
                11 x64
              </h2>
              <p>Unsigned preview · Free for noncommercial use</p>
              <Get light />
              <div className="links">
                <a
                  href={
                    repo +
                    "/releases/latest/download/LiquidTaskbar-Portable-x64.zip"
                  }
                >
                  Portable ZIP
                </a>
                <a href={repo + "/releases/latest/download/SHA256SUMS.txt"}>
                  SHA-256
                </a>
                <a href={repo + "/releases/latest"}>Release notes</a>
              </div>
            </div>
            <a className="sculpture" href={exe} aria-label="Download installer">
              <Arrow />
            </a>
          </div>
          <div id="faq">
            <h2>FAQ</h2>
            <div>
              {notes.map(([q, a], i) => (
                <details key={q}>
                  <summary>
                    <small>0{i + 1}</small>
                    <span>{q}</span>
                    <Plus size={20} />
                  </summary>
                  <p>{a}</p>
                </details>
              ))}
            </div>
          </div>
        </section>
      </main>
      <footer>
        <a
          href="#home"
          className="signature"
          aria-label="Liquid Taskbar, back to top"
        >
          <Letters text="Liquid Taskbar" />
          <ChevronUp />
        </a>
        <a href={repo}>Source</a>
        <a href={repo + "/issues"}>Report a bug</a>
        <a href="./PolyForm.txt">License</a>
        <a href="./credits.txt">Credits</a>
      </footer>
    </>
  );
}
createRoot(document.getElementById("root")).render(<App />);
