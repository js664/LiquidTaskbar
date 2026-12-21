# Liquid Taskbar

[Download the Windows 11 x64 installer](https://github.com/js664/LiquidTaskbar/releases/latest/download/LiquidTaskbar-Setup-x64.exe) · [Try the interactive demo](https://js664.github.io/LiquidTaskbar/) · [Portable ZIP and checksums](https://github.com/js664/LiquidTaskbar/releases/latest)

Liquid Taskbar gives Widgets, pinned apps and the system tray separate glass backgrounds. Windows keeps control of the buttons, search, previews and keyboard shortcuts. The app runs independently of TranslucentTB.

[![Interactive website illustration of three taskbar groups on an alpine wallpaper](web/public/preview.png)](https://js664.github.io/LiquidTaskbar/)

## Install

1. Use Windows 11 x64 with the standard primary taskbar. Close any other taskbar styling apps and turn off their automatic startup. For all three groups, center the taskbar and enable Widgets.
2. Download the installer or extract the entire portable ZIP. This preview is unsigned. Review the [source](Glass.cs) and compare the output of `Get-FileHash .\LiquidTaskbar-Setup-x64.exe` with the SHA256SUMS.txt file on the same release. A checksum confirms the downloaded bytes match the release.
3. Run the installer for your account or start LiquidTaskbar.exe from the extracted folder. Keep both DLLs next to the executable. The installer offers optional startup at sign-in.
4. Click the blue bubble in the notification area. Check the hidden icons menu if needed. Choose **Liquid Glass** or pick a different finish.

## What you can change

![Native Windows Quick Options panel](web/public/menu.png)

- Choose **Windows Default** or **Liquid Glass** for each state. Windows Default restores the system background and border. **Legacy options** holds Opaque, Clear, Blur and Acrylic. Opaque always uses a solid color. Acrylic can use a fallback color when Windows disables the effect.
- Choose **Accent color** to preview red, green, blue and opacity. Change the taskbar border independently.
- Under **Automatic changes**, choose overrides for visible or maximized apps, Start, Search and Task View. Select **Keep current** to disable an override.
- Under **Effects and appearance**, toggle hover highlights, prismatic glow or live refraction independently. Use **Settings → Refresh taskbar layout** after a display change.
- Use **Pause** or quit to return to the Windows appearance. High contrast pauses effects automatically.

## Window rules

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

## How it works

- **Backdrop.cpp** implements a Windows XAML Diagnostics extension. Windows loads Backdrop.dll in Explorer to change the taskbar background and stroke. It restores the original brush and opacity when the app disconnects. The extension may stay loaded until sign-out.
- **Glass.cs** reads the positions of taskbar controls through UI Automation. It caches the rim and redraws highlights in response to pointer movement and spring motion. It checks layout and foreground state periodically.
- **Frost.cpp** uses Windows Composition host backdrop brushes clipped to rounded rectangles. When Search temporarily hides the button list, the app keeps the previous layout for the same taskbar bounds.
- **Refraction.cs** uses windowed Windows Magnification controls when an eligible window extends beneath the bar. Five vertical scaling bands approximate a curved lens. The app does not save images or send them anywhere. Turn off **Effects and appearance → Refract windows behind glass** to use the lighter frosted treatment. This optical effect can use additional memory and differs from the stronger, circular web demonstration.
- **Quick.cs** hosts native Windows XAML controls in a desktop flyout. **Menu.cs** and **Profiles.cs** handle local profile selection. No telemetry or account is required.

## Preview limits and removal

Tested on Windows 11 x64 build 26300.10251. This preview targets one centered, horizontal primary taskbar. Other layouts, multiple displays, auto-hide, mixed DPI and future shell changes may behave differently. State detection relies on Windows window classes and process names. Battery saver and shell transitions need broader hardware testing. This is an independent project with its own profile format.

To uninstall, uncheck **Start at sign-in**, quit, then use **Settings → Apps → Installed apps**. For portable use, remove the extracted folder after quitting. If the DLL is locked, sign out and back in first. Local profiles remain in `%LOCALAPPDATA%\LiquidTaskbar` for reuse.

[Report a bug](https://github.com/js664/LiquidTaskbar/issues) with your Windows build, scaling, monitor setup, selected profile and steps to reproduce. Redact personal window titles, paths and other private information.

## Build from source

Use Windows x64, Visual Studio 2022 or newer with Desktop development with C++, a recent Windows 11 SDK with C++/WinRT, the .NET Framework 4.8 compiler and PowerShell. The tested toolchain used Visual Studio 18 Build Tools and Windows SDK 10.0.26100.0.

```powershell
.\build.ps1
```

This builds the native DLLs and application and runs geometry, profile, rule matching, mask and spring tests. Run `./package.ps1` with Inno Setup 6 installed to create the installer, ZIP and SHA-256 list under out. Build in a separate directory from a running copy.

The website uses Node.js 24, React, Vite and Glisse. Run `npm ci` and `npm run dev` in web. Run `npm run build` there to regenerate docs for GitHub Pages.

## Credits and terms

Copyright 2026 js664. The original code is source-available under [PolyForm Noncommercial 1.0.0](LICENSE). Commercial use requires separate permission.

Inspired by the workflow of [TranslucentTB](https://github.com/TranslucentTB/TranslucentTB). The glass lighting and motion adapt [Glisse](https://github.com/0kzh/glisse) by Kelvin Zhang under the [MIT license](Glisse-LICENSE.txt). Third-party fonts, images, libraries and icons retain their own [licenses and credits](web/public/credits.txt). This project is independent of Microsoft and the referenced projects.
