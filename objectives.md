# Stash — micro objectives

Small, testable slices. Each slice must be seen working before the next starts.
Every objective has a **test** — how to prove it works with your own eyes.

## Slice 1 — copy detection + log (current)

- [x] Verify tooling: .NET SDK, editor
  - **Test:** fresh terminal → `dotnet --version` prints `8.0.422`; VS Code opens a `.cs` file with IntelliSense.
- [x] Repo housekeeping before first code commit: MIT license, VS .gitignore, README
  - **Test:** `LICENSE` says MIT, `.gitignore` header says Visual Studio, `README.md` exists. `git status` shows no `bin/` or `obj/` noise after a build.
- [x] Scaffold solution + WPF project, zero NuGet dependencies
  - **Test:** `dotnet build Stash.sln` succeeds; `Stash.csproj` has no `<PackageReference>` lines.
- [x] `Clip` model: opaque bag of ALL clipboard formats, never parsed
  - **Test:** copy from a webpage or Word → log line lists several formats (`UnicodeText`, `HTML Format`, `Rich Text Format`…) captured together in one clip.
- [x] `ClipboardMonitor`: OS event, no polling
  - **Test:** leave app running 5 min doing nothing → Task Manager shows 0% CPU. Code check: no `Timer`/`Sleep` loop reading the clipboard; only `WM_CLIPBOARDUPDATE` handling.
- [x] Debounce multi-fire: one copy = one capture
  - **Test:** `Set-Clipboard -Value "x"` in PowerShell → exactly one log line (was three before the fix).
- [x] Tray icon with Exit menu
  - **Test:** icon visible in tray on launch; right-click → Exit kills the process (check Task Manager: no orphan `Stash.exe`).
- [x] Console log: timestamp, format list, 80-char text preview
  - **Test:** copy a >80-char paragraph → preview truncated with `…`; copy multi-line text → preview on one line.
- [x] Automated smoke test passed (PowerShell copies, single capture each, idle CPU ~0)
- [x] **User check** — superseded: user advanced to slice 2 (sign-off implied). Multi-format
  and image-copy tests still worth doing by eye; log now invisible (WinExe) so
  they'd be done via pool UI in slice 3.
- [x] First code commit (`384bedf`)

## Slice 2 — green tick + notch

- [x] Green tick appears briefly on every capture
  - **Test:** copy in any app → tick visible top-right within ~150ms (debounce delay), gone after ~1s. Copy 3× fast → no stuck/flickering tick (hold timer restarts — tick just stays up).
  - Verified via `PrintWindow` capture: green ✓ during tick, collapsed pill after. Note: ordinary screenshots miss the notch (layered window) — that's a capture-tool artifact, not invisibility.
- [x] Tick collapses into subtle black notch, top-right corner
  - **Test:** notch sits top-right on the primary screen, stays above other windows (open a maximized app — notch still visible), doesn't steal focus (keep typing in Notepad while copying — cursor never leaves Notepad; `WS_EX_NOACTIVATE`).
  - Verified: window rect (1832,0)-(1904,40), visible, topmost. **User eye-check pending:** focus-steal + animation feel.
- [x] Switch csproj `Exe` → `WinExe`
  - **Test:** launching `Stash.exe` opens no console window; app still works via tick feedback. Verified.

## Slice 3 — pool ("stash")

- [ ] Click notch → pool opens with recent clips, newest first
  - **Test:** copy "a", "b", "c" → pool shows c, b, a. Click elsewhere → pool closes.
- [ ] Pool capped at `Clip.PoolCapacity` (20), oldest evicted
  - **Test:** copy 25 distinct strings (PowerShell loop: `1..25 | % { Set-Clipboard "clip $_"; Start-Sleep -m 400 }`) → pool holds exactly 20, "clip 1"–"clip 5" gone.
- [ ] Memory sane with full pool
  - **Test:** Task Manager working set doesn't balloon after filling pool; exits clean.

## Slice 4 — OLE drag-out prototype (make-or-break, isolated)

- [ ] Bare test window, drag ONE text clip into Word
  - **Test:** drag from test window → Word inserts the text at the drop point. Cursor shows copy-cursor over Word, no-drop cursor over desktop.
- [ ] Same drag into Notepad, terminal, browser textbox, Excel cell
  - **Test:** each target receives plain text. Per-format works everywhere — this proves the "per-format, not per-app" bet.
- [ ] Drag cancel is clean
  - **Test:** press Esc mid-drag / drop on invalid target → nothing inserted, app doesn't hang, source clip still in pool.

## Slice 5 — drag from pool

- [ ] Drag single clip from pool into other apps
  - **Test:** repeat slice-4 target matrix but starting from a real pool row. Clip stays in the pool after drop (drag = copy, not move).
- [ ] Multi-clip drag
  - **Test:** select 2–3 clips, drag into Notepad → all arrive (defined order, e.g. newest-last). Into Excel → sensible multi-cell/multi-line result.
- [ ] Optional hotkey grabs multiple clips
  - **Test:** hotkey works while another app has focus (global hook); doesn't fire inside Stash's own windows twice.

## Later (v1 close-out)

- [ ] Run at startup
  - **Test:** reboot → tray icon present without manual launch. Disable → reboot → not running.
- [ ] Lightweight footprint pass (Release build)
  - **Test:** `dotnet publish -c Release` build: measure working set after 10 min idle with full pool; 0% idle CPU; startup < ~1s to tray icon.
- [ ] No feature creep
  - **Test:** everything in `v2-ideas.md` still unbuilt. Diff review: no settings screens, tags, sync.
- [ ] README gets demo pictures/GIFs and a short video of notch + capture flow
  - **Test:** README renders tick/notch/preview visuals and a demo clip a first-time reader can watch, no need to build+run to see behavior.
