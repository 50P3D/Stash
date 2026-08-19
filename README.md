# Stash

A lightweight open-source clipboard manager for Windows. Copy anything, see it confirmed, and drag multiple clips out wherever you need them.

Zero NuGet dependencies. Event-driven (no polling, 0% idle CPU). WPF, .NET 8.

## Status

Slices 1 and 2 done. Slice 3 (pool) not started.

### Slice 1 — copy detection + log
- `Clip` model: captures ALL clipboard formats as an opaque bag, never parsed
- `ClipboardMonitor`: `WM_CLIPBOARDUPDATE`, no timer/polling
- Debounced so one copy = one capture
- Tray icon with Exit

### Slice 2 — green tick + notch
- Green tick flashes top-center on every capture, collapses into a black notch
- Notch floats top-center, stays topmost, `WS_EX_NOACTIVATE` (never steals focus)
- Idle notch goes translucent; opaque on capture/hover
- Spinning red-eye animation while capturing
- Notch itself expands to show a preview of the captured clip (no separate popup window)
- `Exe` → `WinExe`: launches with no console window

### Slice 3 — pool ("stash") — not started
- Click notch → pool opens with recent clips, newest first
- Pool capped at `Clip.PoolCapacity` (20), oldest evicted
- Memory sane with full pool

### Slice 4 — OLE drag-out prototype — not started
Make-or-break bet: per-format drag, not per-app. Bare test window dragging one text clip into Word/Notepad/terminal/browser/Excel.

### Slice 5 — drag from pool — not started
Real drag from pool rows, multi-clip drag, optional global hotkey.

### Later (v1 close-out) — not started
Run at startup, Release footprint pass, no feature creep (see `v2-ideas.md` for deliberately-deferred ideas).

## Project layout

```
src/Stash/
  App.xaml(.cs)              app entry
  TrayIcon.cs                tray icon + Exit menu
  Clipboard/
    Clip.cs                  clipboard data model
    ClipboardMonitor.cs      WM_CLIPBOARDUPDATE listener
  UI/
    NotchWindow.xaml(.cs)    notch + tick + preview UI
```

## Build & run

```
dotnet build Stash.sln
dotnet run --project src/Stash
```

No persistence/startup entry set up yet — closing the launching terminal/IDE kills the process (tray icon disappears). Slice "Later" adds run-at-startup.

## Docs

- `objectives.md` — micro-objective slices, each with an eyeball test
- `edits.md` — log of permission-sensitive actions taken during development
- `v2-ideas.md` — deliberately deferred features, kept out of v1 scope
