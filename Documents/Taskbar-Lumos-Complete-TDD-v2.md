# Taskbar Lumos - Complete Technical Design Document v2.0

**Last Updated:** January 14, 2026  
**Target Release:** 40 days (extended from 30 to accommodate all features)  
**Status:** Consolidated Design (Original + Enhancement Features + Gaming/Dev Features)

---

## Table of Contents

1. [Product Overview](#1-product-overview)
2. [Complete Feature Set](#2-complete-feature-set)
3. [System Architecture](#3-system-architecture)
4. [Settings Model & Portability](#4-settings-model--portability)
5. [Technical Implementation](#5-technical-implementation)
6. [Development Roadmap (40 Days)](#6-development-roadmap-40-days)
7. [Testing Strategy](#7-testing-strategy)
8. [Risks & Mitigations](#8-risks--mitigations)
9. [Success Criteria & Release](#9-success-criteria--release)

---

## 1. Product Overview

### 1.1 Value Proposition

**Taskbar Lumos** is a professional Windows multi-monitor control utility that transforms taskbar interaction into a unified command center for display and window management. It shifts from "brightness slider app" to "complete multi-monitor workflow accelerator" by:

- **Instant per-monitor control** via taskbar scrolling (brightness, volume, contrast, color temperature)
- **Focus modes** (cinema/presentation mode) for distraction-free work
- **Window management** (teleport windows between monitors, fast focus switching)
- **Cursor utilities** (lock to game, rescue lost pointer, visual highlights)
- **Automation** via presets, time-based schedules, and hotkeys
- **Portability** with cloud sync across devices

### 1.2 Target Users

1. **Multi-monitor gamers** (FPS, racing, VR setups) → Cursor lock, focus dim, window teleport
2. **Software developers** (IDE on main, docs/chat on secondary) → Window move, focus mode, presets
3. **Content creators** (video editors, designers) → Brightness per-monitor, presets for editing/preview
4. **Finance/Trading** (multi-ticker dashboards) → Cursor rescue, focus modes, fast monitor switching
5. **Presentation professionals** → Presenter mode, dim audience monitors, cursor highlight

### 1.3 Core Differentiators vs. Competitors

| Feature | Taskbar Lumos | Twinkle Tray | Monitorian |
|---------|---------------|-------------|-----------|
| Per-monitor control via taskbar | ✓ | ✗ | ✗ |
| Focus Dim (cinema mode) | ✓ | ✗ | ✗ |
| Window teleport between monitors | ✓ | ✗ | ✗ |
| Cursor lock (gaming) | ✓ | ✗ | ✗ |
| Cursor rescue/highlight | ✓ | ✗ | ✗ |
| App-aware automation | ✓ | ✗ | ✗ |
| Cloud sync settings | ✓ | ✗ | Partial |
| Single-file executable | ✓ | ✓ | ✓ |
| Offline-first design | ✓ | ✓ | ✓ |

---

## 2. Complete Feature Set

### 2.1 Core Display Control Features

#### 2.1.1 Brightness Control
- **Interaction:** Scroll wheel on taskbar (primary or secondary monitor taskbars)
- **Per-monitor targeting:** Cursor position → `MonitorFromPoint()` → individual monitor brightness adjustment
- **Hardware implementation:** DDC/CI via `SetMonitorBrightness` (dxva2.dll)
- **Fallback chain:**
  1. DDC/CI (hardware EDID-based control)
  2. Gamma ramp (software gamma adjustment via User32.dll)
  3. Overlay (transparent darkening layer as final fallback)
- **Range:** 10–100% (configurable min/max per monitor)
- **Step size:** Default 10% (user-configurable, 1–20% range)

#### 2.1.2 Volume Control
- **Interaction:** Alt + Scroll on taskbar
- **Scope:** System master volume (CoreAudio)
- **Range:** 0–100% with mute toggle
- **Step size:** 5% (user-configurable)
- **Per-monitor:** Not applicable (system-level); displays on all active monitors

#### 2.1.3 Contrast Control
- **Interaction:** Ctrl + Scroll on taskbar
- **Per-monitor targeting:** Yes (DDC/CI commands)
- **Fallback:** None; graceful "not supported" message if hardware lacks DDC/CI
- **Range:** 0–100% (monitor-dependent limits)

#### 2.1.4 Color Temperature Control
- **Interaction:** Ctrl + Alt + Scroll on taskbar
- **Hardware mode:** DDC/CI color temperature presets (if supported)
- **Software mode:** Blue-light filter (custom overlay with warm color tint)
- **Presets:** 6500K (daylight), 5000K (neutral), 3500K (warm evening), 2700K (sleep)
- **Smooth transitions:** Optional fade-in over 1–5 seconds (configurable)

#### 2.1.5 Mode Cycling
- **Interaction:** Middle-click on taskbar
- **Behavior:** Cycles through: Brightness → Volume → Contrast → Color Temperature → Brightness
- **Visual indicator:** OSD shows current mode icon (brightness 💡, volume 🔊, contrast ⚙️, color 🌡️)

---

### 2.2 Focus & Productivity Features (NEW)

#### 2.2.1 Focus Dim (Cinema Mode)
- **Interaction:** Double-click taskbar OR hotkey (configurable, default: `Ctrl+Shift+F`)
- **Behavior:**
  - Dims **all secondary monitors** to 0% (or user-set "focus dim level," e.g., 20%)
  - Keeps **primary/active monitor** at current brightness
  - Restores original brightness on second double-click (toggle)
- **Use case:** Writing code, watching video, taking a call without secondary distractions
- **Animation:** Optional 500ms fade transition
- **Per-monitor:** Can set different "focus dim levels" per monitor

#### 2.2.2 Presentation Mode
- **Interaction:** Hotkey toggle (default: `Ctrl+Shift+P`)
- **Behavior:**
  - Dims non-presenting monitors to a low brightness (default 15%)
  - Highlights the primary/presenter monitor (remains at 100%)
  - Disables cursor visibility enhancements on secondary monitors
  - Activates cursor highlight (ripple effect) on primary monitor
- **Use case:** Giving a presentation; audience monitors dim, presenter can see notes on secondary while main projector is bright

#### 2.2.3 App-Aware Context Switching (NEW)
- **Interaction:** Automatic (no user interaction required)
- **Logic:**
  - **Game fullscreen detected** (via `GetWindowStyle()` + `GetForegroundWindow()`)
    - Auto-enable: Cursor lock mode
    - Auto-enable: Focus dim
    - Auto-disable: Taskbar scroll hook (prevent accidental brightness changes during gameplay)
    - Auto-apply: "Gaming" preset if exists
  - **IDE/Editor window active** (e.g., VS Code, Visual Studio window in focus)
    - Auto-apply: "Dev" preset (optimized contrast, cool color temp)
    - Auto-enable: Window teleport mode
  - **Presentation software detected** (PowerPoint, keynote)
    - Auto-apply: Presentation mode
    - Auto-enable: Cursor highlight
- **Configuration:** Whitelist/blacklist apps; enable/disable per-app rules in settings

---

### 2.3 Window Management Features (NEW)

#### 2.3.1 Window Teleport Between Monitors
- **Interaction:** Shift + Scroll on taskbar of target monitor
- **Behavior:**
  - Captures currently active window (`GetForegroundWindow()`)
  - Moves to center of clicked monitor (`SetWindowPos()` with monitor's RECT bounds)
  - Resizes to fit monitor if oversized
  - Brings window to foreground
- **Use case:** Drag-free quick window repositioning on 2+ monitor setups
- **Fallback:** If no active window, notification: "No active window to move"
- **Animation:** Optional 300ms slide transition

#### 2.3.2 Fast Monitor Focus Switch
- **Interaction:** Hotkey (default: `Ctrl+Alt+Right` / `Ctrl+Alt+Left`)
- **Behavior:**
  - Switches focus to next/previous monitor
  - Moves mouse cursor to center of target monitor
  - Brings active window on that monitor to foreground
  - Optional: Dims previously focused monitor slightly (visual cue)
- **Use case:** Quickly shift attention in triple+ monitor setups without manual cursor movement
- **Keyboard-only workflow:** Enables full workspace control without leaving keyboard

#### 2.3.3 Monitor Sync Toggle
- **Interaction:** Checkbox in settings OR hotkey (default: `Ctrl+Shift+S`)
- **Behavior:** When enabled, brightness/volume/contrast changes apply to **all monitors** in unison
- **Use case:** Uniform lighting across all displays for consistent color grading or office ambiance

---

### 2.4 Cursor Management Features (NEW)

#### 2.4.1 Cursor Lock to Monitor (Gaming Mode)
- **Interaction:** Hotkey toggle (default: `Ctrl+Shift+L`)
- **Behavior:**
  - Confines cursor to **active monitor only** (invisible barrier at monitor edges)
  - Prevents cursor escaping into secondary monitors during fullscreen games
  - Disables when hotkey pressed again (unlock)
- **Implementation:** `SetCursorPos()` in hook loop when cursor crosses monitor boundary
- **Use case:** FPS, racing sims, VR setups where cursor escaping causes loss of focus
- **Visual indicator:** Tray icon changes to show "Locked" state; OSD confirms "Cursor Locked to Monitor 1"

#### 2.4.2 Cursor Rescue (Mouse Jumper)
- **Interaction:** Hotkey (default: `Ctrl+Shift+Z`)
- **Behavior:**
  - Teleports cursor to **center of primary monitor**
  - Triggers visual ripple/spotlight effect at cursor location (1.5–2 second duration)
  - Highlights cursor with enlarged, bright ring (lime green or customizable color)
- **Use case:** Large 4+ monitor setups where cursor gets lost offscreen; streamer/presenter needs to find pointer
- **Animation:** Ripple expands from center cursor outward; optional chirp sound

#### 2.4.3 Cursor Visibility Enhancement
- **Interaction:** Toggle in settings OR hotkey (default: `Ctrl+Shift+V`)
- **Options:**
  - **Spotlight:** Large glowing circle around cursor (opacity: 30–100%, size: 50–200px)
  - **Ripple effect:** Concentric rings expand from cursor on movement
  - **Trail:** Ghost images of cursor path
  - **None:** Disabled
- **Customization:** Color (RGB), opacity, size, animation speed
- **Use case:** Accessibility, presentation recording, streaming

#### 2.4.4 Edge Warp / Seam Behavior Control
- **Interaction:** Dropdown menu in settings
- **Options:**
  1. **Default:** Windows native behavior (cursor flows across all monitors naturally)
  2. **Slow edge:** Cursor movement slows when approaching monitor seams
  3. **Push-through:** Requires deliberate second push to cross monitor boundary
  4. **Aligned warp:** Only crosses monitor boundary if cursor is within center 50% of the edge
  5. **Barrier:** Blocks crossing entirely (like cursor lock, but for normal desktop)
- **Use case:** Prevent accidental window switching during focused work; reduce cursor overshooting
- **Implementation:** Detects cursor position at monitor edge, applies conditional `SetCursorPos()` logic
- **Toggles Windows setting:** One-click access to Windows' built-in "Ease cursor movement between displays" setting

---

### 2.5 Automation & Presets

#### 2.5.1 Monitor Presets
- **Count:** 5 named presets per monitor + 5 global presets
- **Saved values per preset:** Brightness, volume, contrast, color temperature, cursor lock state
- **Hotkey binding:** Each preset can bind to a global hotkey (e.g., `Ctrl+1` = "Movie preset")
- **Quick access:** Right-click tray icon → select preset
- **Examples:**
  - **Movie:** Brightness 30%, Warm (3000K), Volume 20%, No cursor lock
  - **Work:** Brightness 80%, Neutral (5500K), Contrast 60%, Volume 100%
  - **Gaming:** Brightness 100%, Cursor lock ON, Focus dim ON, Cool (6500K)
  - **Presentation:** All monitors 100%, Presentation mode ON, Cursor highlight ON
  - **Sleep:** Brightness 5%, Very warm (2700K), Color temp fade enabled

#### 2.5.2 Time-Based Schedules
- **Interaction:** Settings → Schedules tab
- **Fields:**
  - Schedule name (e.g., "Evening dim")
  - Start time (HH:MM, 24-hour)
  - End time (HH:MM)
  - Actions to apply (preset name OR manual values)
  - Days of week (M–U, repeating)
  - Enabled toggle
- **Examples:**
  - 6:00 PM–11:00 PM: Apply "Evening" preset (warm, lower brightness)
  - 11:00 PM–7:00 AM: Apply "Sleep" preset (very low brightness, very warm)
  - 9:00 AM–5:00 PM: Apply "Work" preset (high brightness, neutral)
- **Conflict resolution:** If multiple schedules overlap, use highest priority (earliest-defined)
- **Notification:** Toast notification 5 minutes before schedule activates (toggle off in settings)
- **Smooth fade:** Optional 30-second fade transition between schedules

#### 2.5.3 Global Hotkeys
- **Hotkey structure:** Combination of modifiers (Ctrl, Shift, Alt) + single key (A–Z, 0–9, F1–F12)
- **System-wide:** Works even when app is not in focus
- **Conflict detection:** Warns user if hotkey is already bound by another app
- **Customizable actions:**
  - Brightness up/down (global or per-monitor)
  - Volume up/down
  - Contrast up/down
  - Color temperature up/down
  - Load preset (each preset can have unique hotkey)
  - Cycle mode
  - Toggle focus dim
  - Toggle presentation mode
  - Toggle cursor lock
  - Trigger cursor rescue
  - Fast monitor switch (left/right)
  - Monitor sync toggle
- **Editor:** Visual hotkey recorder (press keys, system captures + validates)

#### 2.5.4 Command-Line Interface (CLI)
- **Executable:** `lumos.exe` (same binary, auto-detects if CLI mode)
- **Syntax:** `lumos.exe [command] [options]`
- **Commands:**
  ```
  set <monitor_id> <property> <value>
    lumos.exe set monitor1 brightness 75
    lumos.exe set all brightness 60
    lumos.exe set monitor2 color-temp 3000
  
  preset <preset_name>
    lumos.exe preset movie
    lumos.exe preset work
  
  hotkey <action> <keys>
    lumos.exe hotkey brightnessUp Ctrl+Up
    lumos.exe hotkey focusDim Ctrl+Shift+F
  
  schedule <list|add|remove>
    lumos.exe schedule list
    lumos.exe schedule add evening 6pm 11pm preset=evening enabled=true
  
  status
    lumos.exe status (returns JSON of current monitor states)
  
  cloud <backup|restore|sync|auth>
    lumos.exe cloud auth
    lumos.exe cloud backup
    lumos.exe cloud restore
  ```
- **Return codes:**
  - 0 = success
  - 1 = invalid argument
  - 2 = monitor not found
  - 3 = cloud auth required
  - 127 = internal error
- **Useful for:** Automation scripts, batch operations, CI/CD pipelines, game launchers

---

### 2.6 Visual Feedback & UI

#### 2.6.1 On-Screen Display (OSD)
- **Appearance:** Windows 11 native style (semi-transparent dark background, bright text)
- **Location:** Center-top of affected monitor
- **Contents:**
  - Mode icon (💡 brightness, 🔊 volume, etc.)
  - Current value + percentage (0–100%)
  - Monitor identifier (if multi-monitor action)
  - Action feedback (e.g., "Cursor locked", "Preset: Movie loaded")
- **Duration:** 1.5 seconds auto-disappear
- **Animation:** Fade in/out (300ms)
- **Customization:** OSD style (native/flat/minimal), position, font size, opacity

#### 2.6.2 Tray Icon
- **Location:** System tray (bottom-right taskbar)
- **States:**
  - Default: Brightness meter icon (0–4 bars shown)
  - Highlight: Animated when action occurs (1-second pulse)
  - Gaming: Different icon (🎮) when cursor lock active
  - Cloud: Cloud icon indicator when syncing
- **Context menu (right-click):**
  - ✓ Open settings
  - ✓ Load preset (submenu)
  - ✓ Apply schedule (submenu)
  - ✓ Cursor lock (toggle, shows state)
  - ✓ Focus dim (toggle, shows state)
  - ✓ Presentation mode (toggle, shows state)
  - ✓ Monitor sync (toggle, shows state)
  - ✓ Cursor rescue
  - ✓ About / Version
  - ✓ Exit

#### 2.6.3 Settings Window
- **Window type:** Modern WPF (Windows 11 Fluent design)
- **Tabs:**
  1. **Monitor Control** — Per-monitor settings (brightness range, step size, default color temp)
  2. **Hotkeys** — Global hotkey configuration with visual recorder
  3. **Presets** — Create/edit/delete presets with preview
  4. **Schedules** — Time-based rules, conflict resolution, smooth fade toggle
  5. **Display & Behavior** — OSD style, tray behavior, app-aware rules, edge warp options
  6. **Cloud & Backup** — Google Drive sync, local import/export, backup history
  7. **Advanced** — Hook latency tuning, fallback chain priority, logging, debug mode
  8. **About** — Version, update checker, GitHub link, documentation
- **Validation:** Real-time feedback for invalid settings (color preview, hotkey conflicts)
- **Preview mode:** Changes apply in real-time (reversible until settings saved)

---

### 2.7 Settings Portability & Cloud Sync

#### 2.7.1 Local Export/Import
- **Format:** JSON with schema versioning
- **Export process:**
  1. Serialize current settings to JSON
  2. Optional: "Portable mode" (exclude `deviceId` and `physicalId` for cross-device compatibility)
  3. Save to user-selected file location
  4. Automatic local backup copy retained
- **Import process:**
  1. Parse JSON file
  2. Validate schema + data integrity
  3. Detect version mismatch → auto-migrate if needed
  4. Display preview (diff view) showing what will change
  5. Atomic apply to current settings
  6. Rollback capability if error occurs
- **Use case:** Share presets with teammates, backup before upgrading, transfer to new machine

#### 2.7.2 Google Drive Cloud Sync
- **OAuth 2.0 flow:**
  1. User clicks "Sign in with Google" in settings
  2. Loopback OAuth redirect: `http://localhost:8080/callback`
  3. User grants permission for `https://www.googleapis.com/auth/drive.appdata` scope
  4. Refresh token stored securely in Windows Credential Manager
  5. Access tokens cached + auto-refresh
- **Storage location:** Google Drive `/appDataFolder` (hidden from user, sync across devices)
- **Backup workflow:**
  1. User initiates manual backup OR auto-backup triggers (configurable interval: hourly/daily/on-change)
  2. Current settings serialized with `lastUpdatedUtc` timestamp
  3. Uploaded to Drive with `deviceId` tag for conflict resolution
  4. Confirmation toast shows backup timestamp
- **Restore workflow:**
  1. User initiates restore from settings → "Cloud" tab
  2. Downloads latest settings from Drive
  3. Compares local `lastUpdatedUtc` vs. cloud `lastUpdatedUtc`
  4. If different: Prompt user "Keep local or restore from cloud?"
  5. Apply selected version with rollback capability
- **Conflict resolution:** Timestamp-based + user-prompted (no silent overwrites)
- **Offline mode:** App works entirely offline; cloud sync retries on reconnect
- **Multi-device sync:** Settings stay in sync across work PC, laptop, home PC (via cloud)

---

## 3. System Architecture

### 3.1 High-Level Module Diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                    Taskbar Lumos Application                        │
├─────────────────────────────────────────────────────────────────────┤
│                                                                     │
│  ┌──────────────┐    ┌──────────────────┐    ┌──────────────────┐ │
│  │  Hook Engine │    │  Control Engine  │    │     UI Layer     │ │
│  ├──────────────┤    ├──────────────────┤    ├──────────────────┤ │
│  │• WH_MOUSE_LL│───→│• SetMonitorBright│───→│• Tray icon       │ │
│  │• Taskbar     │    │• CoreAudio API   │    │• Settings window │ │
│  │  detection   │    │• DDC/CI layer    │    │• OSD overlay     │ │
│  │• Scroll      │    │• Window APIs     │    │                  │ │
│  │  normalization│    │• Gamma fallback  │    │                  │ │
│  │• Mode parsing │    │• Cursor APIs     │    │                  │ │
│  └──────┬───────┘    └────────┬─────────┘    └────────┬─────────┘ │
│         │ ScrollIntent         │                      │            │
│         │ WindowMoveIntent     │                      │            │
│         │ CursorIntent         │                      │            │
│         └─────────────────────→┴──────────────────────┘            │
│                                                                     │
│  ┌─────────────────────────────────────────────────────────────┐  │
│  │              Settings & Persistence Layer                   │  │
│  ├─────────────────────────────────────────────────────────────┤  │
│  │                                                             │  │
│  │  ┌──────────────┐  ┌──────────────┐  ┌────────────────┐   │  │
│  │  │  JSON Config │  │ Auto-Backups │  │ Cloud Adapter  │   │  │
│  │  │  (local)     │  │  (last 5)    │  │ (Google Drive) │   │  │
│  │  └──────────────┘  └──────────────┘  └────────────────┘   │  │
│  │                                                             │  │
│  └─────────────────────────────────────────────────────────────┘  │
│                                                                     │
└─────────────────────────────────────────────────────────────────────┘

  External APIs & Services:
  • Windows User32.dll (MonitorFromPoint, SetCursorPos, SetWindowPos)
  • Windows Dxva2.dll (DDC/CI brightness/contrast)
  • Windows Gdi32.dll (Gamma ramp)
  • NAudio / CoreAudio (Volume control)
  • Google Drive API v3 (Cloud sync)
  • Windows Credential Manager (OAuth token storage)
```

### 3.2 Module Descriptions

#### **Module 1: Hook Engine**
- **Responsibility:** Capture user input (mouse wheel on taskbar) with minimal latency
- **Key components:**
  - `WH_MOUSE_LL` hook registration (global, low-level mouse events)
  - Taskbar window handle detection (`FindWindow("Shell_TrayWnd")`, `FindWindowEx()` for secondary taskbars)
  - Cursor position to monitor mapping (`MonitorFromPoint()` + `GetMonitorInfo()`)
  - Scroll wheel event parsing + mode modifier detection (Ctrl, Shift, Alt, CtrlAlt)
  - Intent normalization (e.g., Ctrl+Scroll → `ScrollIntent(mode: "Contrast")`)
- **Output:** Normalized `Intent` objects (ScrollIntent, WindowMoveIntent, CursorIntent) → Control Engine
- **Performance:** < 5ms latency (hook invoked on every mouse move; must not block)
- **Resilience:** Hook survives `explorer.exe` restart; auto-re-registers on taskbar crash

#### **Module 2: Control Engine**
- **Responsibility:** Execute intents on hardware/system via Windows APIs
- **Key components:**
  - `ApplyIntent()` dispatcher → routes intent to appropriate handler
  - Brightness control handler:
    - Try DDC/CI via dxva2.dll `SetMonitorBrightness()`
    - Fallback to gamma ramp via gdi32.dll
    - Final fallback: software overlay (darkening rectangle)
  - Volume control handler: NAudio → CoreAudio API
  - Contrast control handler: DDC/CI (no fallback; skip if unsupported)
  - Color temperature handler: DDC/CI OR software blue-light filter overlay
  - Window management handler: `SetWindowPos()`, `GetForegroundWindow()`, `SetFocus()`
  - Cursor management handler: `SetCursorPos()`, cursor confinement logic, ripple effect renderer
  - Monitor capability detection: Queries each monitor's DDC/CI support; caches results
  - Step enforcement: Applies user-defined step size (10%, 5%, etc.) + min/max bounds
- **Error handling:** Logs failures; gracefully degrades to next fallback; user notification if all fail
- **Async queuing:** Prevents blocking; queues rapid successive intents (e.g., rapid scroll)

#### **Module 3: UI Layer**
- **Responsibility:** Render user interface (tray icon, settings window, OSD)
- **Framework:** WPF (modern Windows 11 Fluent design)
- **Components:**
  - **Tray icon:** Dynamic indicator (brightness bar), context menu, tooltip
  - **Settings window:** Multi-tab configuration UI with live preview
  - **OSD renderer:** Fullscreen transparent overlay with text/icon, renders on target monitor
  - **Notification system:** Toast notifications for presets loaded, cloud sync status, etc.
- **Thread safety:** Marshals all UI updates to UI thread via `Dispatcher`

#### **Module 4: Settings & Persistence Layer**
- **Responsibility:** Load/save/validate settings; manage presets, schedules, hotkeys
- **Storage format:** JSON (single file: `lumos.settings.json` in `%APPDATA%/Lumos/`)
- **Components:**
  - In-memory settings model (POCO classes: Monitor, Preset, Schedule, Hotkey, GlobalSettings)
  - JSON serializer/deserializer (Newtonsoft.Json)
  - Schema validator (checks version, required fields, data type constraints)
  - Schema migrator (v1.0 → v2.0 migration with rollback)
  - Auto-backup manager (retains last 5 local backups with timestamps)
  - Atomic write logic (write to temp file, then rename for consistency)
- **Hotkey manager:** Registers/unregisters global hotkeys; detects conflicts via Windows API
- **Schedule manager:** Parses time rules; checks daily for activations; applies with fade transitions

#### **Module 5: Cloud Adapter**
- **Responsibility:** Handle Google Drive sync, OAuth, token management
- **Components:**
  - OAuth 2.0 handler (loopback redirect, token lifecycle management)
  - Windows Credential Manager integration (secure token storage)
  - Google Drive API client (upload/download via Google.Apis.Drive.v3)
  - Conflict resolver (timestamp-based comparison + user prompt)
  - Retry logic (exponential backoff for transient failures)
  - Offline queue (queues changes if offline; syncs on reconnect)
- **Scope:** Minimal `drive.appdata` (hidden folder, no access to user files)
- **Error handling:** Network errors don't crash app; user is notified; retry on next sync interval

---

### 3.3 Data Flow Diagram

```
Mouse Event (wheel on taskbar)
    ↓
    [Hook Engine]
    • Detect taskbar window
    • Get cursor position
    • Map to monitor
    • Parse scroll + modifiers
    ↓
    Intent (ScrollIntent | WindowMoveIntent | CursorIntent)
    ↓
    [Control Engine]
    • Load current settings for target monitor
    • Apply step size / bounds
    • Call appropriate hardware/system API
    ↓
    Hardware/System Effect (brightness changes, window moves, cursor repositions)
    ↓
    [UI Layer]
    • Render OSD (percentage, icon)
    • Update tray icon
    • Play optional sound
    ↓
    [Settings Layer]
    • Log action (for analytics/debug)
    • Auto-save to JSON if settings changed
    ↓
    [Cloud Adapter (optional)]
    • Queue for cloud sync if enabled
    • Upload in background batch
```

---

## 4. Settings Model & Portability

### 4.1 JSON Schema v2.0

```json
{
  "schemaVersion": "2.0",
  "appVersion": "2.0.0",
  "lastUpdatedUtc": "2026-01-14T10:30:00Z",
  "deviceId": "device-abc123-uuid",
  
  "global": {
    "scrollStep": 10,
    "osdStyle": "native",
    "osdPosition": "top-center",
    "osdOpacity": 0.85,
    "osdFontSize": 16,
    "autoSyncEnabled": true,
    "autoSyncIntervalMinutes": 60,
    "cursorLockEnabled": false,
    "focusDimLevel": 0,
    "cursorHighlightEnabled": false,
    "cursorHighlightStyle": "spotlight",
    "cursorHighlightColor": "#00FF00",
    "edgeWarpMode": "default",
    "monitorSyncEnabled": false,
    "scheduleTransitionMs": 500,
    "notifyBeforeScheduleMinutes": 5,
    "appAwareRulesEnabled": true
  },
  
  "monitors": [
    {
      "physicalId": "MONITOR1\\Device\\PlugPlay\\InstallationId\\...\\DDC_CI_EDID",
      "displayName": "Main (HDMI-1)",
      "position": "primary",
      "brightness": {
        "current": 75,
        "minimum": 10,
        "maximum": 100,
        "supportsHardware": true
      },
      "contrast": {
        "current": 50,
        "supportsHardware": false
      },
      "colorTemperature": {
        "current": 5500,
        "supportsHardware": false,
        "supportsSoftware": true
      },
      "presets": [
        {
          "name": "Movie",
          "brightness": 30,
          "contrast": 50,
          "colorTemperature": 3000,
          "cursorLocked": false,
          "hotkey": "Ctrl+1"
        },
        {
          "name": "Work",
          "brightness": 80,
          "contrast": 60,
          "colorTemperature": 5500,
          "cursorLocked": false,
          "hotkey": "Ctrl+2"
        },
        {
          "name": "Gaming",
          "brightness": 100,
          "contrast": 70,
          "colorTemperature": 6500,
          "cursorLocked": true,
          "hotkey": "Ctrl+3"
        }
      ]
    }
  ],
  
  "globalPresets": [
    {
      "name": "Evening",
      "appliesToMonitors": "all",
      "brightness": 60,
      "volume": 50,
      "colorTemperature": 3000,
      "focusDimEnabled": false,
      "cursorLockEnabled": false,
      "hotkey": "Ctrl+4"
    },
    {
      "name": "Presentation",
      "appliesToMonitors": "all",
      "brightness": 100,
      "focusDimEnabled": true,
      "focusDimLevel": 15,
      "cursorHighlightEnabled": true,
      "hotkey": "Ctrl+5"
    }
  ],
  
  "schedules": [
    {
      "name": "Evening Dim",
      "enabled": true,
      "startTime": "18:00",
      "endTime": "23:00",
      "daysOfWeek": ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
      "action": "preset",
      "presetName": "Evening"
    },
    {
      "name": "Sleep Mode",
      "enabled": true,
      "startTime": "23:00",
      "endTime": "07:00",
      "daysOfWeek": ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
      "action": "manual",
      "manualValues": {
        "brightness": 5,
        "colorTemperature": 2700
      }
    }
  ],
  
  "hotkeys": [
    {
      "action": "brightnessUp",
      "targetMonitor": "all",
      "keys": ["LCtrl", "Up"]
    },
    {
      "action": "brightnessDown",
      "targetMonitor": "all",
      "keys": ["LCtrl", "Down"]
    },
    {
      "action": "volumeUp",
      "keys": ["LAlt", "Up"]
    },
    {
      "action": "focusDim",
      "keys": ["LCtrl", "LShift", "F"]
    },
    {
      "action": "presentationMode",
      "keys": ["LCtrl", "LShift", "P"]
    },
    {
      "action": "cursorLock",
      "keys": ["LCtrl", "LShift", "L"]
    },
    {
      "action": "cursorRescue",
      "keys": ["LCtrl", "LShift", "Z"]
    },
    {
      "action": "monitorSwitchRight",
      "keys": ["LCtrl", "LAlt", "Right"]
    },
    {
      "action": "monitorSwitchLeft",
      "keys": ["LCtrl", "LAlt", "Left"]
    }
  ],
  
  "appAwareRules": [
    {
      "applicationName": "valorant.exe",
      "processName": ".*valorant.*",
      "rules": [
        { "action": "enableCursorLock" },
        { "action": "enableFocusDim" },
        { "action": "disableTaskbarHook" },
        { "action": "applyPreset", "presetName": "Gaming" }
      ],
      "enabled": true
    },
    {
      "applicationName": "devenv.exe",
      "processName": ".*Visual Studio.*",
      "rules": [
        { "action": "applyPreset", "presetName": "Work" },
        { "action": "enableWindowTeleport" }
      ],
      "enabled": true
    },
    {
      "applicationName": "POWERPNT.EXE",
      "processName": ".*PowerPoint.*",
      "rules": [
        { "action": "enablePresentationMode" },
        { "action": "enableCursorHighlight" }
      ],
      "enabled": true
    }
  ],
  
  "cloudSync": {
    "enabled": true,
    "lastSyncUtc": "2026-01-14T10:00:00Z",
    "googleAuthToken": "***encrypted***",
    "driveBackupId": "backup-2026-01-14T10-00-00Z.json",
    "conflictResolutionMode": "promptUser"
  }
}
```

### 4.2 Import/Export Workflow

**Export Process:**
1. User clicks "Export Settings" in settings window
2. App serializes current settings to JSON
3. Optional: Toggle "Portable mode" (removes `deviceId`, `physicalId` for cross-device use)
4. User selects save location (default: Desktop)
5. File saved as `lumos-backup-YYYY-MM-DD-HHMMSS.json`
6. Auto-backup copy created locally
7. Confirmation toast: "Settings exported to Desktop/lumos-backup-2026-01-14.json"

**Import Process:**
1. User clicks "Import Settings" → selects JSON file
2. App parses JSON + validates schema
3. If schema version mismatch: Auto-migrate (v1.0 → v2.0) with detailed log
4. Display preview window (diff view): shows what will change
5. User confirms: "Replace hotkeys? Replace schedules? Merge monitors?"
6. Atomic apply: Writes new settings to temp file, then renames to live file
7. Rollback available: "Undo" button reverts to previous settings for 5 minutes
8. Confirmation: "Settings imported successfully. Please restart Lumos."

**Local Backup Strategy:**
- Auto-backup before every import (so user can rollback)
- Retain last 5 auto-backups in `%APPDATA%/Lumos/backups/`
- Each backup named: `lumos-backup-YYYY-MM-DD-HHMMSS.json`
- Cleanup: Delete backups older than 30 days

### 4.3 Cloud Backup & Restore

**Backup Workflow:**
1. User clicks "Backup to Google Drive" in settings → Cloud tab
2. If not authenticated: Opens OAuth browser → user logs in → app stores refresh token in Credential Manager
3. Serializes current settings with `lastUpdatedUtc` + `deviceId`
4. Uploads to Google Drive `/appDataFolder/lumos-backup.json`
5. Toast confirmation: "Backup complete. Last sync: 2026-01-14 10:30 UTC"

**Auto-Backup (Optional):**
- User configurable interval: hourly, daily, or on-change
- Runs in background (non-blocking)
- Timestamp tracks each backup; user can see history in Cloud tab

**Restore Workflow:**
1. User clicks "Restore from Google Drive" in settings → Cloud tab
2. App downloads latest backup from Drive
3. Compares `lastUpdatedUtc`: local vs. cloud
4. If different: Dialog "Keep local settings or restore from cloud?"
   - "Keep Local": Discard cloud version
   - "Restore Cloud": Apply cloud version (with rollback available for 5 mins)
5. If same: "Settings already in sync"

**Conflict Resolution:**
- Timestamp-based: Most recent wins (unless user overrides)
- Per-device tagging: `deviceId` allows multi-device scenarios
- User-prompted: No silent overwrites
- Rollback: Full revert to pre-restore state if user clicks "Undo"

**Multi-Device Sync:**
- Settings auto-sync across devices if user enables "Auto-sync every [X] minutes"
- Conflict prompt if settings diverge (dev modified settings on laptop while desktop was offline)
- Last-write-wins with user notification

---

## 5. Technical Implementation

### 5.1 Technology Stack

| Layer | Technology | Justification |
|-------|-----------|---------------|
| **Language** | C#, .NET 8 | Modern, native Windows integration, strong async support |
| **UI Framework** | WPF | Native Windows 11 Fluent design, XAML bindings, tray support |
| **System Hooks** | User32.dll (SetWindowsHookEx) | Global mouse monitoring, low latency |
| **Monitor Detection** | User32.dll (MonitorFromPoint, GetMonitorInfo) | Accurate per-monitor targeting |
| **Brightness Control (Hardware)** | Dxva2.dll (SetMonitorBrightness) | DDC/CI support, industry standard |
| **Brightness Control (Fallback)** | Gdi32.dll (CreateDC, SetGammaBits) | Gamma ramp fallback for non-DDC monitors |
| **Brightness Control (Final Fallback)** | WPF Canvas/Rectangle | Software overlay darkening layer |
| **Volume Control** | NAudio (CoreAudio wrapper) | Managed API for system audio control |
| **JSON Serialization** | Newtonsoft.Json (JSON.NET) | Fast, reliable, schema validation |
| **Google Drive API** | Google.Apis.Drive.v3 | Official SDK, OAuth 2.0 support |
| **Token Storage** | Windows Credential Manager (CredentialManager.NET) | Secure, OS-managed credential storage |
| **Cursor Utilities** | User32.dll (SetCursorPos, GetCursorPos) | Cursor manipulation, lock logic |
| **Window Management** | User32.dll (SetWindowPos, GetForegroundWindow) | Window teleport, focus control |
| **Process Monitoring** | System.Diagnostics (Process enumeration) | App-aware rule detection |
| **Task Scheduling** | System.Timers.Timer | Background schedule checker |
| **Distribution** | .NET 8 Single-file publish | No installer, portable executable |

### 5.2 Key APIs & P/Invoke Signatures

#### Mouse Hook Registration
```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern IntPtr SetWindowsHookEx(
    int idHook,
    LowLevelMouseProc lpfn,
    IntPtr hMod,
    uint dwThreadId);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool UnhookWindowsHookEx(IntPtr hhk);

[DllImport("user32.dll", SetLastError = true)]
private static extern IntPtr CallNextHookEx(
    IntPtr hhk,
    int nCode,
    IntPtr wParam,
    IntPtr lParam);

private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

private const int WH_MOUSE_LL = 14;
private const uint WM_MOUSEWHEEL = 0x020A;
private const uint WM_MOUSEHWHEEL = 0x020E;
```

#### Monitor Detection
```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern IntPtr MonitorFromPoint(int x, int y, uint flags);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

private const uint MONITOR_DEFAULTTONULL = 0;
private const uint MONITOR_DEFAULTTOPRIMARY = 1;

[StructLayout(LayoutKind.Sequential)]
public struct MONITORINFO
{
    public uint cbSize;
    public RECT rcMonitor;
    public RECT rcWork;
    public uint dwFlags;
}

[StructLayout(LayoutKind.Sequential)]
public struct RECT
{
    public int left;
    public int top;
    public int right;
    public int bottom;
}
```

#### Brightness Control (DDC/CI)
```csharp
[DllImport("dxva2.dll", SetLastError = true)]
private static extern bool GetMonitorBrightness(
    IntPtr hMonitor,
    out uint pdwMinimumBrightness,
    out uint pdwCurrentBrightness,
    out uint pdwMaximumBrightness);

[DllImport("dxva2.dll", SetLastError = true)]
private static extern bool SetMonitorBrightness(
    IntPtr hMonitor,
    uint dwNewBrightness);

[DllImport("dxva2.dll", SetLastError = true)]
private static extern bool GetCapabilitiesString(
    IntPtr hMonitor,
    byte[] pszASCIICapabilitiesString,
    ref uint pdwCapabilitiesStringLengthInCharacters);
```

#### Gamma Ramp (Fallback)
```csharp
[DllImport("gdi32.dll", SetLastError = true)]
private static extern bool SetDeviceGammaRamp(
    IntPtr hdc,
    byte[] lpRamp);

[DllImport("gdi32.dll", SetLastError = true)]
private static extern bool GetDeviceGammaRamp(
    IntPtr hdc,
    byte[] lpRamp);

[DllImport("gdi32.dll", SetLastError = true)]
private static extern IntPtr CreateDC(
    string lpszDriver,
    string lpszDevice,
    string lpszOutput,
    IntPtr lpInitData);

[DllImport("gdi32.dll", SetLastError = true)]
private static extern bool DeleteDC(IntPtr hdc);
```

#### Cursor Control
```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern bool SetCursorPos(int x, int y);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool GetCursorPos(out POINT lpPoint);

[StructLayout(LayoutKind.Sequential)]
public struct POINT
{
    public int X;
    public int Y;
}

[DllImport("user32.dll")]
private static extern IntPtr GetForegroundWindow();

[DllImport("user32.dll")]
private static extern bool SetForegroundWindow(IntPtr hWnd);
```

#### Window Management
```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern bool SetWindowPos(
    IntPtr hWnd,
    IntPtr hWndInsertAfter,
    int x,
    int y,
    int cx,
    int cy,
    uint uFlags);

[DllImport("user32.dll")]
private static extern bool IsWindow(IntPtr hWnd);

[DllImport("user32.dll")]
private static extern bool IsWindowVisible(IntPtr hWnd);

private const uint SWP_NOSIZE = 0x0001;
private const uint SWP_NOZORDER = 0x0004;
private const uint SWP_SHOWWINDOW = 0x0040;
```

#### Taskbar Detection
```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

[DllImport("user32.dll", SetLastError = true)]
private static extern IntPtr FindWindowEx(
    IntPtr hwndParent,
    IntPtr hwndChildAfter,
    string lpszClass,
    string lpszWindow);

[DllImport("user32.dll")]
private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

[DllImport("user32.dll")]
private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

private const uint GW_HWNDNEXT = 2;
private const uint GW_HWNDPREV = 3;
```

#### Global Hotkey Registration
```csharp
[DllImport("user32.dll", SetLastError = true)]
private static extern bool RegisterHotKey(
    IntPtr hWnd,
    int id,
    uint fsModifiers,
    uint vk);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

private const uint MOD_CONTROL = 0x0002;
private const uint MOD_SHIFT = 0x0004;
private const uint MOD_ALT = 0x0001;
```

#### Google Drive API (Managed Code)
```csharp
using Google.Apis.Drive.v3;
using Google.Apis.Auth.OAuth2;

var credential = GoogleWebAuthorizationBroker.AuthorizeAsync(
    new ClientSecrets { ClientId = "...", ClientSecret = "..." },
    new[] { DriveService.Scope.DriveAppdata },
    "lumos-app",
    CancellationToken.None).Result;

var service = new DriveService(new BaseClientService.Initializer
{
    HttpClientInitializer = credential
});
```

---

## 6. Development Roadmap (40 Days)

### Phase 1: Core Hook + Brightness (Days 1–5)

**Objectives:**
- Set up .NET 8 WPF project with MVVM architecture
- Implement global `WH_MOUSE_LL` hook
- Detect taskbar windows (primary + secondary)
- Detect per-monitor cursor position via `MonitorFromPoint()`
- Implement basic brightness control via DDC/CI

**Deliverables:**
- Working hook with accurate taskbar detection
- Brightness adjustment on scroll (increments by 10%)
- OSD percentage display on affected monitor
- Beta build for testing

**Testing Focus:**
- Hook latency measurement (target: < 5ms)
- Taskbar detection accuracy across monitor configurations
- Brightness command reliability (success rate on various monitors)
- OSD rendering on all monitors
- Hook resilience (survives explorer.exe restart)

---

### Phase 2: Volume, Modes, Tray UI (Days 6–10)

**Objectives:**
- Implement CoreAudio volume control (Alt + Scroll)
- Add mode modifiers (Ctrl, CtrlAlt) for contrast and color temperature
- Implement mode cycling (middle-click)
- Build tray icon with dynamic indicator
- Create context menu (open settings, exit, basic status)

**Deliverables:**
- Volume control working (±5% per scroll)
- Mode switching functional (all 4 modes detectable)
- Tray icon with mode indicator
- OSD updates for all modes
- Mode cycle context menu

**Testing Focus:**
- Mode detection accuracy
- Volume API compatibility (various audio configurations)
- Tray icon stability
- OSD clarity for all mode types

---

### Phase 3: Settings System + Import/Export (Days 11–17)

**Objectives:**
- Design and implement JSON schema v2.0
- Build settings window UI (WPF, multi-tab)
- Implement local export/import with JSON validation
- Build auto-backup system (retain last 5 configs)
- Implement schema migration logic (v1.0 → v2.0)
- Add diff preview before import

**Deliverables:**
- Full settings editor with validation
- Import/export working with diff preview
- Local backup system operational
- Schema migration logic tested
- Settings window with all tabs (Monitor Control, Hotkeys, Presets, Schedules, Display, Cloud, Advanced, About)

**Testing Focus:**
- Schema validation (missing fields, type mismatches)
- Import error handling (corrupted JSON, schema version mismatch)
- Backup integrity (can restore from backup)
- Rollback functionality (undo last 5 minutes)

---

### Phase 4: Google Drive Sync + OAuth (Days 18–24)

**Objectives:**
- Implement OAuth 2.0 flow (Google authentication)
- Set up Google Drive appDataFolder integration
- Build backup/restore UI
- Implement token management via Windows Credential Manager
- Implement conflict resolution (timestamp-based)
- Handle offline scenarios gracefully

**Deliverables:**
- OAuth sign-in functional
- Backup to Google Drive working
- Restore from Google Drive with conflict resolution
- Automatic token refresh on expiry
- Offline queue (queues changes; syncs on reconnect)
- Cloud tab in settings window

**Testing Focus:**
- OAuth token lifecycle (generation, refresh, expiry)
- Google Drive API calls (upload, download, delete)
- Offline mode behavior (no crash, no data loss)
- Conflict resolution (local vs. cloud timestamps)
- Multi-device scenarios (sync across PCs)

---

### Phase 5: Power Features – Presets, Schedules, Hotkeys, CLI, + All NEW Features (Days 25–35)

**Objectives:**
- Implement preset management (5 per monitor, hotkey loading)
- Build time-based schedule system (time-of-day rules)
- Implement global hotkey binding (all actions)
- Build CLI interface (`lumos.exe set`, `lumos.exe preset`, etc.)
- **NEW: Implement Focus Dim (cinema mode) + Presentation mode**
- **NEW: Implement Window Teleport + Fast Monitor Switch**
- **NEW: Implement Cursor Lock + Cursor Rescue + Cursor Highlight**
- **NEW: Implement Edge Warp / Seam Behavior Control**
- **NEW: Implement App-Aware Context Switching (game detection, IDE detection, etc.)**
- **NEW: Implement Monitor Sync Toggle**

**Deliverables:**
- Presets UI (create, edit, delete) + hotkey system
- Schedule editor with time-of-day rules
- CLI working for all commands (set, preset, schedule, status, cloud)
- Global hotkey bindings for all actions
- Focus Dim toggle + Presentation mode toggle
- Window teleport working (Shift + Scroll)
- Fast monitor switch hotkeys (Ctrl+Alt+Right/Left)
- Cursor lock toggle (Ctrl+Shift+L)
- Cursor rescue with ripple effect (Ctrl+Shift+Z)
- Cursor highlight with customization (style, color, opacity)
- Edge warp dropdown menu (5 options)
- App-aware rules engine (detects fullscreen games, IDEs, presentation software)
- Monitor sync toggle (one-click unison brightness control)

**Testing Focus:**
- Hotkey conflicts (warns if hotkey already bound by Windows/another app)
- Schedule timing accuracy (rule activation at specified times)
- CLI parsing and validation
- Multi-monitor coordination (window moves, focus switches)
- App detection accuracy (game, IDE, presentation software)
- Cursor lock effectiveness (prevents escape from game window)
- Presentation mode functionality (dims non-presenting monitors, highlights presenter)

---

### Phase 6: Polish, Testing, Release (Days 36–40)

**Objectives:**
- Code review and optimization
- Comprehensive testing (unit, integration, E2E)
- Single-file executable generation
- Documentation (user guide, troubleshooting, API reference)
- GitHub release + changelog
- Performance profiling + optimization

**Deliverables:**
- 15–20 MB single-file executable (no installer)
- GitHub release with detailed changelog
- User guide (PDF + markdown)
- Troubleshooting guide (common issues, solutions)
- Sample settings file (lumos-example-settings.json)
- API reference for CLI
- Video tutorial (optional)

**Testing Focus:**
- Multi-monitor scenarios (2, 3, 4+ displays)
- DDC/CI fallback chain (hardware failure graceful degradation)
- Edge cases (monitor hot-plug, sleep/resume, taskbar restart)
- Performance benchmarks (hook latency, startup time, memory usage)
- Security audit (OAuth flow, credential storage, token lifecycle)

---

## 7. Testing Strategy

### 7.1 Unit Tests

**Target coverage:** 90%+ (mock all external APIs)

#### Hook Engine Tests
```
✓ Mouse wheel event parsing (positive/negative scroll, delta calculation)
✓ Mode modifier detection (Ctrl, Shift, Alt, combinations)
✓ Taskbar window detection (primary + secondary taskbars)
✓ Monitor detection edge cases (cursor on boundary, off-screen monitors)
✓ Intent normalization (scroll → ScrollIntent with correct mode/monitor)
```

#### Control Engine Tests
```
✓ Brightness application (valid range, step enforcement)
✓ Volume muting/unmuting
✓ Contrast control (handle unsupported monitors)
✓ Color temperature application (hardware + software modes)
✓ Fallback chain logic (DDC/CI → gamma → overlay)
✓ Error handling (graceful degradation, user notification)
✓ Window teleport (valid window, boundary detection)
✓ Cursor lock confinement (boundary enforcement, mouse trapped)
✓ Cursor rescue (teleport to center, ripple effect)
```

#### Settings Tests
```
✓ JSON serialization/deserialization (roundtrip consistency)
✓ Schema validation (required fields, type constraints)
✓ Schema migration (v1.0 → v2.0 data compatibility)
✓ Preset loading (correct values applied)
✓ Schedule parsing (time rules, day-of-week matching)
✓ Hotkey registration (unique IDs, conflict detection)
✓ Auto-backup creation (last 5 retained, old ones deleted)
```

#### Cloud Adapter Tests
```
✓ OAuth token flow (generation, storage, refresh)
✓ Google Drive upload/download (file integrity)
✓ Conflict resolution logic (timestamp comparison, user prompt)
✓ Offline queue (changes queued, synced on reconnect)
✓ Error handling (network failure, API quota exceeded)
```

### 7.2 Integration Tests

**Test environment:** Windows 10 + Windows 11, multi-monitor simulator if available

#### Multi-Monitor Scenarios
```
✓ 2-monitor setup (primary + secondary brightness control)
✓ 3-monitor setup (cursor to/from monitor 2)
✓ Monitor hot-plug (detect new monitor, apply settings)
✓ Monitor unplug (graceful handling, fallback to primary)
✓ Monitor reordering (logical order change, physical ID tracking)
✓ Sleep/resume (hook re-registration, settings restored)
```

#### DDC/CI Fallback Chain
```
✓ DDC/CI available → use hardware brightness
✓ DDC/CI unavailable → fallback to gamma ramp
✓ Gamma ramp unavailable → fallback to overlay
✓ All fail → user notification + graceful no-op
```

#### Settings Portability
```
✓ Export settings → import on same device (data roundtrip)
✓ Export settings → import on different device (portable mode)
✓ Cloud backup → restore on same device
✓ Cloud backup → restore on different device
✓ Conflict resolution (local vs. cloud timestamps)
```

#### App-Aware Rules
```
✓ Fullscreen game detected → cursor lock + focus dim applied
✓ Game loses focus → rules removed
✓ IDE window detected → dev preset applied
✓ Multiple rules active → correct priority order
```

#### Hotkey System
```
✓ Register global hotkey → trigger from any app
✓ Hotkey conflict detection (app warning user)
✓ Hotkey unregister (clean teardown)
✓ Hotkey persistence (survive app restart)
```

### 7.3 End-to-End Tests

#### Core Workflow
```
1. Start app → tray icon appears, hook active
2. Scroll on taskbar → brightness changes per monitor
3. Alt+scroll → volume changes
4. Ctrl+scroll → contrast changes
5. Ctrl+Alt+scroll → color temperature changes
6. Middle-click → mode cycles
7. Exit app → hook unregistered, no residual activity
```

#### Focus Dim Workflow
```
1. Open game in fullscreen on monitor 1
2. Secondary monitors automatically dim to focus dim level
3. Game loses focus → monitors restore to previous brightness
4. Double-click taskbar → focus dim toggles off/on manually
```

#### Window Teleport Workflow
```
1. Open text editor on monitor 1
2. Shift+scroll on monitor 2 taskbar
3. Text editor window teleports to monitor 2 center
4. Window size adjusted if needed to fit monitor 2
```

#### Cursor Lock Workflow
```
1. Launch fullscreen game
2. Cursor lock auto-enables (app-aware rule)
3. Move mouse to monitor edge → cursor bounces back (confined)
4. Close game → cursor lock auto-disables
5. Mouse moves freely across monitors again
```

#### Cloud Sync Workflow
```
1. Sign in with Google (OAuth flow)
2. Modify settings locally
3. Click "Backup to Drive" → settings uploaded
4. Modify same settings on another device
5. Click "Restore from Drive" → conflict dialog
6. Choose "Keep Local" → original device settings preserved
7. Other device auto-syncs on next interval
```

#### CLI Workflow
```
$ lumos.exe set monitor1 brightness 75
✓ Monitor 1 brightness set to 75%

$ lumos.exe preset movie
✓ "Movie" preset applied (brightness 30%, color temp 3000K, etc.)

$ lumos.exe status
{
  "monitors": [
    {"id": "monitor1", "brightness": 30, "colorTemp": 3000}
  ]
}

$ lumos.exe schedule add evening 6pm 11pm preset=evening enabled=true
✓ Schedule "evening" added
```

---

## 8. Risks & Mitigations

| Risk | Impact | Mitigation |
|------|--------|-----------|
| **DDC/CI incompatibility** | Monitor won't respond to brightness commands | Implement fallback chain (gamma → overlay); detect per-monitor capability; user notification |
| **Settings conflicts (multi-device)** | Different settings across devices, user confusion | Timestamp-based conflict resolution + user-prompted decision; no silent overwrites |
| **OAuth token security** | Compromised credentials, unauthorized Drive access | Store tokens in Windows Credential Manager (encrypted); use minimal scope (appdata-only); PKCE flow |
| **Hook latency** | Sluggish responsiveness, lag on scroll | Immediate event consumption; async control queuing; performance profiling; target < 5ms latency |
| **Taskbar detection failure** | Scroll commands ignored | Window handle caching with periodic refresh; fallback to primary monitor; detailed logging |
| **Google Drive API quota** | Rate limiting failures during backups | Batch operations; exponential backoff for retries; local retry queue (offline buffer) |
| **Settings file corruption** | Data loss, app crash on startup | Auto-backup system (retain last 5); atomic writes (temp file → rename); validation on load; rollback capability |
| **Monitor hot-plug crash** | App crashes when monitors added/removed | Enumerate monitors periodically; gracefully handle missing monitor references; user notification |
| **Explorer.exe restart** | Hook unregistered, app stops working | Auto re-register hook on taskbar reappearance; detect explorer.exe restart via window watch |
| **Game fullscreen detection failure** | App-aware rules don't trigger for some games | Whitelist/blacklist UI; manual override (always-on cursor lock hotkey); process name detection + window style inspection |
| **Cursor confinement edge cases** | Cursor escapes during gameplay on some systems | Test extensively on DirectX/Vulkan games; adjust boundary logic if needed; user can disable auto-lock |
| **Schedule execution delay** | Schedules trigger late or not at all | Background timer with sub-second precision; log all schedule activations; user can verify in logs |
| **Offline cloud sync conflict** | Both local and cloud modified offline; merge conflict | Always prompt user (no auto-resolution); show both versions in UI; user chooses one; keep edit history |
| **CLI parsing failure** | Malformed commands crash app | Validate all CLI arguments; return clear error messages; log errors to file; never crash on bad input |

---

## 9. Success Criteria & Release

### 9.1 Minimum Viable Product (MVP)

**Definition:** Features required for production release v1.0

- ✓ Taskbar scroll detection on primary + secondary monitors
- ✓ Per-monitor brightness control via DDC/CI (with gamma/overlay fallbacks)
- ✓ Volume control (Alt + Scroll)
- ✓ OSD feedback
- ✓ Tray icon with context menu
- ✓ Settings window (all major tabs)
- ✓ Local export/import with JSON validation
- ✓ Google Drive backup/restore
- ✓ Presets (5 per monitor)
- ✓ Schedules (time-based rules)
- ✓ Global hotkeys (all standard actions)
- ✓ CLI interface
- ✓ **NEW: Focus Dim + Presentation mode**
- ✓ **NEW: Window teleport + Fast monitor switch**
- ✓ **NEW: Cursor lock + Cursor rescue**
- ✓ **NEW: App-aware automation**

### 9.2 Full Release Criteria

**All MVP features implemented + passing:**

- ✓ 90%+ unit test coverage
- ✓ All integration tests passing (multi-monitor scenarios, fallback chains)
- ✓ E2E testing on Windows 10 + Windows 11
- ✓ Single-file 15–20 MB executable generated
- ✓ OAuth security audit completed
- ✓ Performance benchmarks (hook latency < 5ms, startup < 2s, memory < 100 MB)
- ✓ GitHub release with comprehensive documentation
- ✓ User guide + troubleshooting guide
- ✓ Sample settings file provided
- ✓ Video tutorial (optional)
- ✓ Changelog with all features listed

### 9.3 Release Checklist

Before publishing v2.0:

- [ ] All 40-day sprints completed
- [ ] Code reviewed (no TODO comments left)
- [ ] All unit tests passing (90%+ coverage)
- [ ] All integration tests passing
- [ ] Multi-monitor test matrix complete (2, 3, 4+ displays)
- [ ] Fallback chain tested (DDC/CI → gamma → overlay)
- [ ] App-aware rules tested on popular apps (Valorant, VS Code, PowerPoint, etc.)
- [ ] Cloud sync tested on 2+ devices
- [ ] CLI all commands tested
- [ ] Settings import/export roundtrip verified
- [ ] Performance profiling complete (< 5ms hook latency, < 2s startup)
- [ ] Security audit passed (OAuth, credential storage, API scopes)
- [ ] Single-file publish successful (15–20 MB)
- [ ] README.md written (features, installation, usage)
- [ ] Troubleshooting guide written (common issues, fixes)
- [ ] Sample settings file included (lumos-example-settings.json)
- [ ] GitHub release created with detailed changelog
- [ ] Installer/MSI optional (stretch goal)

### 9.4 Post-Release (v2.1 Roadmap)

**Candidate features for future releases:**

1. **Custom OSD themes** (color, font, animation style)
2. **Color profile management** (per-monitor color grading presets for designers)
3. **Energy-saving modes** (smart brightness reduction based on ambient light or activity)
4. **Gesture support** (trackpad gestures for window move, cursor rescue)
5. **Voice control** (e.g., "Lumos, set brightness to 50%")
6. **Integration with gaming platforms** (auto-detect game launch from Steam/Epic)
7. **Hardware support** (monitor RGB control, keyboard backlight sync)
8. **Analytics dashboard** (brightness usage over time, schedule adherence)
9. **Team settings sharing** (export presets for office teams)
10. **Plugin system** (third-party extensions for custom integrations)

---

## 10. Appendix

### 10.1 Glossary

- **DDC/CI:** Display Data Channel/Command Interface; hardware protocol for monitor control
- **Gamma ramp:** Software-based brightness adjustment via color lookup table
- **EDID:** Extended Display Identification Data; monitor info standard
- **OSD:** On-Screen Display; overlay showing current action feedback
- **Hook:** Global system event listener (mouse, keyboard)
- **Intent:** Normalized user action (e.g., ScrollIntent, WindowMoveIntent)
- **Fallback:** Alternate implementation if primary fails
- **Preset:** Named configuration of display settings (brightness, color temp, etc.)
- **Schedule:** Time-based rule (e.g., "6 PM → apply Evening preset")
- **Hotkey:** Global keyboard shortcut (works even when app not in focus)
- **App-aware:** Automatic behavior triggered by detected application
- **Focus Dim:** Cinema mode; dims secondary monitors to reduce distraction
- **Cursor lock:** Confines cursor to single monitor (gaming mode)
- **Window teleport:** Instant window repositioning between monitors

### 10.2 Example Scenarios

**Scenario 1: Software Developer (3 monitors)**
- Monitor 1 (left): IDE (VS Code)
- Monitor 2 (center): Code + chat (Slack)
- Monitor 3 (right): Docs (browser)

**Workflow:**
1. Start app → app-aware rule detects VS Code on monitor 1 → auto-applies "Dev" preset (brightness 80%, cool color temp, contrast 60%)
2. Scroll on monitor 3 taskbar → dims monitor 3 slightly (docs are reference, not focus)
3. Ctrl+Alt+Right hotkey → focus switches to monitor 2, cursor moves to center
4. Shift+Scroll on monitor 2 → window (chat) teleports to monitor 1 (center IDE view)
5. Evening schedule (6 PM) activates → all monitors dim to "Evening" preset
6. Ctrl+Shift+P → presentation mode ON → only monitor 1 bright, others dim (in case sharing screen)

**Scenario 2: Competitive Gamer (2 monitors)**
- Monitor 1 (main): Valorant (fullscreen)
- Monitor 2 (secondary): Discord + stream chat

**Workflow:**
1. Launch game → app-aware rule detects Valorant fullscreen → auto-enables cursor lock + focus dim + applies "Gaming" preset
2. Game window fully captures cursor (can't accidentally click Discord)
3. Secondary monitor dims to 20% brightness (reduce distraction, but still see Discord messages at a glance)
4. Ctrl+Shift+Z → cursor rescue (if accidentally clicks monitor 2, brings cursor back to game)
5. Game closes → cursor lock disables, focus dim disables, settings revert to "Work" preset
6. Cloud sync triggered (optional) → same presets available on laptop for practice sessions

**Scenario 3: Content Creator (4 monitors)**
- Monitor 1: Video editing software (main)
- Monitor 2: Media library (reference)
- Monitor 3: Timeline/preview (secondary view)
- Monitor 4: Chat/feedback

**Workflow:**
1. Open Premiere Pro → app-aware rule applies "Editing" preset (brightness 85%, color-accurate, neutral temp 5500K)
2. Scroll on monitor 4 taskbar → dims to low brightness (reduce distraction from chat notifications)
3. Ctrl+1 hotkey → load "Preview mode" preset (all monitors 100%, neutral lighting for color-accurate preview)
4. Ctrl+Shift+S → monitor sync toggle ON → all brightness/contrast changes apply to all monitors (uniform lighting for color grading)
5. Schedule (evening 6 PM) → switches to "Warm evening" preset for night editing

**Scenario 4: Multi-Device Professional**
- Laptop (work)
- Desktop (home office)
- Shared monitor setup

**Workflow:**
1. Configure settings on desktop: presets, schedules, hotkeys, app-aware rules
2. Click "Backup to Google Drive" → settings uploaded
3. Go to laptop, launch Lumos → settings not synchronized yet
4. Click "Restore from Google Drive" → downloads desktop settings
5. Laptop now has identical presets, schedules, hotkeys as desktop
6. Modify laptop settings slightly (cooler color temp) → auto-backup to cloud
7. Back to desktop, cloud sync interval triggers → desktop notified of laptop changes
8. Merge conflict (both modified settings) → dialog "Keep desktop or restore from laptop?"
9. User chooses "Keep desktop" → desktop settings unchanged; laptop settings stay as-is
10. Both devices in sync with last-write-wins for any future changes

---

## 11. References

1. **Microsoft Docs**: Monitor Control (DDC/CI)
2. **Stack Overflow**: Control brightness in Windows at software level
3. **GitHub**: Twinkle Tray (reference implementation)
4. **GitHub**: Monitorian (alternative reference)
5. **Google APIs**: Drive v3 documentation
6. **Windows Dev Docs**: SetWindowsHookEx, MonitorFromPoint, CoreAudio API
7. **NAudio Documentation**: CoreAudio integration
8. **JSON.NET Documentation**: Schema validation
9. **Windows Credential Manager**: Secure token storage
10. **NVIDIA/AMD**: Monitor EDID parsing (DDC/CI capability detection)

---

**Document Version:** 2.0  
**Status:** Ready for Implementation  
**Next Step:** Confirm feature set with stakeholders, begin Phase 1 development
