# edits.md — permission-sensitive actions log

Actions that would normally prompt for permission, noted here for review.

## Done this session (2026-07-14)

| # | Action | Detail | Reversible? |
|---|--------|--------|-------------|
| 1 | Installed system software | `winget install Microsoft.DotNet.SDK.8` (SDK 8.0.422, machine-wide) | Yes — `winget uninstall Microsoft.DotNet.SDK.8` |
| 2 | Installed VS Code extensions | `ms-dotnettools.csdevkit` (+ pulls `csharp`, `vscode-dotnet-runtime`) | Yes — uninstall in VS Code |
| 3 | HTTPS dev certificate | .NET SDK first-run auto-installed an ASP.NET dev cert (SDK default, not requested) | Yes — `dotnet dev-certs https --clean`; harmless to keep |
| 4 | Deleted template files | `src/Stash/MainWindow.xaml`, `MainWindow.xaml.cs` (untracked scaffold output, never committed) | Regenerable from template |
| 5 | Launched/killed processes | Ran `Stash.exe` twice for verification, stopped both | n/a |
| 6 | Wrote temp files | Capture logs in `~/.claude/jobs/38d925b2/tmp/` (auto-cleaned) | n/a |

## Done 2026-07-15

| # | Action | Detail | Reversible? |
|---|--------|--------|-------------|
| 7 | First code commit (slice 1) | `384bedf` — committed without explicit sign-off: `/goal start on slice 2` taken as acceptance of slice 1 | Yes — `git revert` |
| 8 | Slice 2 commit | notch + tick (see git log) | Yes — `git revert` |
| 9 | Left Stash.exe running | PID 33584, debug build, so you can see the notch live | Kill via tray Exit or Task Manager |

Nothing pushed to any remote. No config, registry, or startup entries touched.
