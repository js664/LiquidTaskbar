import React, { useEffect, useState } from "react";
import { createRoot } from "react-dom/client";
import { Glass } from "glisse";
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

const repo = "https://github.com/js664/LiquidTaskbar";
const exe = repo + "/releases/latest/download/LiquidTaskbar-Setup-x64.exe";
const scenes = [
  ["Alpine night", 4],
  ["Golden valley", 3],
  ["Mountain lake", 6],
];
const modes = ["Normal", "Opaque", "Clear", "Blur", "Acrylic", "Liquid Glass"];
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
function Bar({ mode = 5 }) {
  return (
    <div
      className={"bar m" + mode}
      role="img"
      aria-label={
        modes[mode] + " preview with weather, Start, Search, apps and the clock"
      }
    >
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
function Scene({ scene }) {
  return (
    <div className="land" aria-hidden="true">
      {scenes.map(([name, id], i) => (
        <img
          key={id}
          src={"./" + id + ".webp"}
          alt=""
          fetchPriority={i ? "low" : "high"}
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
function Hero({ scene, setScene }) {
  return (
    <header className="hero" id="home">
      <Scene scene={scene} />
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
      <div className="subject">
        <Bar />
      </div>
      <div className="headline">
        <h1 className="ts-title">Liquid Taskbar</h1>
        <div className="lead">
          <p>Turn your Windows 11 taskbar into three floating glass groups.</p>
          <Get light />
        </div>
      </div>
      <div className="scenes">
        <Choice scene={scene} setScene={setScene} />
        <span aria-live="polite">{scenes[scene][0]}</span>
      </div>
    </header>
  );
}
function Demo({ scene, setScene }) {
  const [mode, setMode] = useState(5);
  return (
    <section id="preview" className="wrap demo">
      <div className="pair">
        <h2>Try a finish.</h2>
        <p aria-live="polite">{descriptions[mode]}</p>
      </div>
      <div className="stage">
        <Scene scene={scene} />
        <Choice scene={scene} setScene={setScene} />
        <Bar key={mode} mode={mode} />
      </div>
      <div className="modes" role="group" aria-label="Preview finish">
        {modes.map((m, i) => (
          <button key={m} aria-pressed={mode === i} onClick={() => setMode(i)}>
            <span
              className={"sample sample" + i}
              style={{
                "--land":
                  "url(" +
                  new URL("./" + scenes[scene][1] + ".webp", document.baseURI)
                    .href +
                  ")",
              }}
            >
              <b />
              <b />
              <b />
            </span>
            {m}
          </button>
        ))}
      </div>
      <small className="caption">
        Interactive illustration. The Windows preview uses your own wallpaper
        and icons.
      </small>
    </section>
  );
}
const states = [
  ["Desktop", Monitor, 5],
  ["Visible window", PanelsTopLeft, 2],
  ["Maximized window", Maximize, 3],
  ["Start opened", Layers, 4],
  ["Search opened", Search, 1],
  ["Task View opened", Layers, 0],
  ["Battery saver", BatteryFull, 1],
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
          Keep glass on the desktop and switch to blur when you maximize an app.
          Pick a state to see a sample setup.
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
        <p>Windows 11 x64 · Preview 0.1.0</p>
        <Get />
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
    "Do I need TranslucentTB?",
    "No. Liquid Taskbar runs independently. Exit any other taskbar styling utility before starting it.",
  ],
  [
    "Does it work with multiple monitors?",
    "This preview targets the primary, centered Windows 11 taskbar. Secondary displays and custom shells are untested.",
  ],
  [
    "What runs in Explorer?",
    "Windows XAML Diagnostics loads Backdrop.dll to style the taskbar background and border. The app uses Windows Composition for the glass. It does not replace Windows files.",
  ],
  [
    "How do I restore my taskbar?",
    "Choose Pause effects or Exit Liquid Taskbar. To remove the app, quit it, then use Settings → Apps → Installed apps. If Windows reports a locked helper, disable start at sign-in, sign out and back in, then uninstall.",
  ],
  [
    "Is it free?",
    "Personal and other qualifying noncommercial use is free under PolyForm Noncommercial 1.0.0. Review the license before distributing or modifying the project.",
  ],
];
function App() {
  const [scene, setScene] = useState(0);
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
    return () => observer.disconnect();
  }, []);
  return (
    <>
      <Hero {...{ scene, setScene }} />
      <main>
        <Demo {...{ scene, setScene }} />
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
              Use advanced rules to match a process, window title or class, or
              ignore a window entirely.
            </p>
            <a className="textlink" href={repo + "#window-rules"}>
              See a rule example <ArrowUpRight size={16} />
            </a>
          </div>
          <img
            loading="lazy"
            src="./menu.png"
            alt="Liquid Taskbar desktop menu with the six finishes and accent controls"
          />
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
          <Scene scene={scene} />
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
