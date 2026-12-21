<div align="center">

# Liquid Taskbar

**One rounded bar or three floating glass groups for Windows 11.**

[Download for Windows 11 x64](https://github.com/js664/LiquidTaskbar/releases/latest/download/LiquidTaskbar-Setup-x64.exe) · [Try the interactive demo](https://js664.github.io/LiquidTaskbar/) · [Portable ZIP](https://github.com/js664/LiquidTaskbar/releases/latest/download/LiquidTaskbar-Portable-x64.zip)

[![Illustrated preview of floating glass groups on an alpine wallpaper](web/public/preview.png)](https://js664.github.io/LiquidTaskbar/)

[Release notes and checksums](https://github.com/js664/LiquidTaskbar/releases/latest) · [Report a bug](https://github.com/js664/LiquidTaskbar/issues) · [PolyForm Noncommercial](LICENSE)

</div>

Liquid Taskbar adds a glass background to your existing taskbar. Windows still handles Start, Search, window previews and keyboard shortcuts. The app runs independently of TranslucentTB.

## Get started

1. **Close other taskbar styling apps.** If you're upgrading, quit the running copy of Liquid Taskbar first.
2. **[Run the installer](https://github.com/js664/LiquidTaskbar/releases/latest/download/LiquidTaskbar-Setup-x64.exe)** and choose whether to start at sign-in. For a portable setup, extract the entire ZIP and run �`LiquidTaskbar.exe�` with both DLLs beside it.
3. **Click the blue bubble** in the notification area and choose **Liquid Glass**. Check the hidden icons menu if you don't see it.

> This preview is unsigned. You can compare �`Get-FileHash .\LiquidTaskbar-Setup-x64.exe�` with the [published SHA-256 checksums](https://github.com/js664/LiquidTaskbar/releases/latest/download/SHA256SUMS.txt) before running it.

## Make it yours

<p align="center">
  <img src="media/quick-options.png" width="43%" alt="Quick Options showing Windows Default, Liquid Glass and Legacy options">
  &nbsp;&nbsp;
  <img src="media/appearance.png" width="43%" alt="Effects and appearance showing the glass tint slider, layout switches and live refraction">
</p>

Open **Effects and appearance** to change the glass while you watch the taskbar.

| To get this look | Change this setting |
| --- | --- |
| One continuous glass surface | Turn on **One rounded bar**. |
| Separate Widgets, apps and tray | Turn off **One rounded bar**. Center the taskbar and enable Widgets in Windows. |
| Only apps and the tray | Turn on **Hide Widgets button** with the split layout. |
| Untinted glass | Set **Glass tint** to **0%**. The rim and live refraction stay available. **Reset** returns to **12%**. |
| A quieter desktop | Turn off **Prismatic glow** or **Hover highlights**. |
| Lower memory use | Turn off **Refract windows behind glass**. |

**Windows Default** restores the Windows taskbar finish. **Legacy options** holds Opaque, Clear, Blur and Acrylic. Choose **Pause** or **Quit** to release all styling, including the preview background.

## What's new in 0.3.0

- Window previews keep a solid background behind their titles, even when an automatic change switches the taskbar to Windows Default.
- A single lens bends content around the rounded edges. The refresh rate drops when the background is still.
- Glass follows the Start button as windows open and close. Crowded groups can join to keep buttons inside the rounded edges.

## Automatic changes

Choose a finish for visible or maximized apps, Start, Search and Task View. If glass disappears when an app opens, check **Automatic changes → App visible** and **App maximized**. Choose **Keep current** to remove either override.

**Settings → Reduce effects on battery saver** pauses highlights, glow and refraction while preserving your style.


## Window rules

<details>
<summary>Match apps by process name, title or window class</summary>

Choose **Settings → Edit profiles and rules**. In `%LOCALAPPDATA%\LiquidTaskbar\profiles.json`, replace the empty `Rules` array with a list like this and choose **Settings → Reload settings** after saving.

```json
[
  {
    "Process": "notepad.exe",
    "Active": { "Mode": "LiquidGlass", "Border": false },
    "Inactive": { "Mode": "Clear" }
  },
  { "Title": "Picture-in-Picture", "Ignore": true }
]
```

Fields are optional. Match a process name with or without .exe, a case-insensitive title substring or an exact window class in `ClassName`. Multiple fields must all match. Use `LiquidGlass` without spaces for Liquid Glass and `Normal` for Windows Default in JSON. Accent values are signed 32-bit ARGB integers. The tray picker writes them for you.

**Settings → Reduce effects on battery saver** pauses highlights, glow and refraction without changing styles. The old Battery style is ignored. Start, Search and Task View keep the previous style unless you choose an override. Window rules take priority over maximized, visible and desktop styles. The app checks visible windows in stacking order and uses the first matching rule for each. Ignore skips that window. Configuration edits stay on this PC. The last saved file is backed up as profiles.json.bak.

</details>

## How it works

- **Backdrop.cpp** implements a Windows XAML Diagnostics extension. Windows loads GlassHost.dll in Explorer to style the taskbar, the Widgets button and the background of grouped previews. It restores the original brush and opacity when the app disconnects. The extension may stay loaded until sign-out.
- **Glass.cs** reads the positions of taskbar controls through UI Automation. It caches the rim and redraws highlights in response to pointer movement and spring motion. It checks layout and foreground state periodically.
- **Frost.cpp** uses Windows Composition host backdrop brushes clipped to rounded rectangles. When Search temporarily hides the button list, the app keeps the previous layout for the same taskbar bounds.
- **Refraction.cs** processes a narrow taskbar strip in memory through a Windows Magnification callback. It calculates a Glisse displacement map when the layout changes and reuses it across frames. No images are saved or uploaded. If the callback is unavailable, the app falls back to the frosted treatment. The desktop lens is gentler than the circular web demo.
- **Quick.cs** hosts native Windows XAML controls in a desktop flyout. **Menu.cs** and **Profiles.cs** handle local profile selection. No telemetry or account is required.

## Compatibility and removal

Tested on Windows 11 x64 build 26300.10251. This preview targets one centered, horizontal primary taskbar. Other layouts, multiple displays, auto-hide, mixed DPI and future shell changes may behave differently. State detection relies on Windows window classes and process names. Battery saver and shell transitions need broader hardware testing. This is an independent project with its own profile format.

To uninstall, uncheck **Start at sign-in**, quit, then use **Settings → Apps → Installed apps**. For portable use, remove the extracted folder after quitting. If the DLL is locked, sign out and back in first. Local profiles remain in `%LOCALAPPDATA%\LiquidTaskbar` for reuse.

[Report a bug](https://github.com/js664/LiquidTaskbar/issues) with your Windows build, scaling, monitor setup, selected profile and steps to reproduce. Redact personal window titles, paths and other private information.

## Build from source

<details>
<summary>Windows app, tests, installer and website</summary>


Use Windows x64, Visual Studio 2022 or newer with Desktop development with C++, a recent Windows 11 SDK with C++/WinRT, the .NET Framework 4.8 compiler and PowerShell. The tested toolchain used Visual Studio 18 Build Tools and Windows SDK 10.0.26100.0.

```powershell
.\build.ps1
```

This builds the native DLLs and application and runs geometry, profile, rule matching, mask and spring tests. Run `./package.ps1` with Inno Setup 6 installed to create the installer, ZIP and SHA-256 list under out. Build in a separate directory from a running copy.

The website uses Node.js 24, React, Vite and Glisse. Run `npm ci` and `npm run dev` in web. Run `npm run build` there to regenerate docs for GitHub Pages.

</details>

## Credits and terms

Copyright 2026 js664. The original code is source-available under [PolyForm Noncommercial 1.0.0](LICENSE). Commercial use requires separate permission.

Inspired by the workflow of [TranslucentTB](https://github.com/TranslucentTB/TranslucentTB). The glass lighting and motion adapt [Glisse](https://github.com/0kzh/glisse) by Kelvin Zhang under the [MIT license](Glisse-LICENSE.txt). Third-party fonts, images, libraries and icons retain their own [licenses and credits](web/public/credits.txt). This project is independent of Microsoft and the referenced projects.
