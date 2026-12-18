# Changelog

Changes to **Tools for Studio One** — a utility suite for managing and
archiving PreSonus Studio One songs (Song Archiver, Un-Archiver, Folder
Sweeper, Song Backup, Song ReNamer, Path Fixer).

Versioning is semantic. Dates are the release date; earlier detail is in the
git history.

---

## 1.4.5 — 2026-12-18 (Windows only)
The Windows installer now shows the install folder page and remembers your choice for updates. The app itself is unchanged.

## 1.4.4 — 2026-11-18 (Windows + macOS)

- Added: **Dry run** option in Song Backup. Tick it and the Backup button becomes
  **Dry Run**: you go through the same steps (including the unused-takes choice), but
  nothing is copied. The result is a list with one row per song: sub folder count,
  whether Master and Mix Down files would be copied, and the total file count.
  **Save Report...** writes the dry run to a Markdown (.md) file, including the files
  each song would copy.
- Windows moves from 1.4.2 and macOS from 1.4.3, so both are 1.4.4 again.

## 1.4.3 — 2026-11-04 (macOS only)

- Fixed: the app now runs on Intel Macs. Until now it was built for Apple Silicon only and would not open on an Intel Mac. It is now one app that runs on both, so the download is a bit bigger.
- Windows is unchanged (still 1.4.2).

## 1.4.2 — 2026-10-10

- Fixed: Song ReNamer now renames the song file itself. If the folder holds a single
  .song whose name differed from the folder's, renaming changed the folder but left the
  song (and its Mixdown and Master files) under the old name. Now they follow the new name.
  A folder with several songs behaves as before: only the song named like the folder is renamed.

## 1.4.1 — 2026-09-29 (macOS only)

- Fixed: the macOS app did not launch at all — no window, no process. It was
  signed for the hardened runtime without the entitlements a .NET app needs,
  so macOS killed it at startup. Now signed with them, and the build checks
  that the signed app actually stays running before it is packaged.

## 1.4.0 — 2026-09-15 (macOS), 2026-09-29 (Windows)

First real macOS release. On 2026-09-29 Windows moved from 1.3.2 to 1.4.0 so
both platforms share the same Major.Minor version. There are no functional
changes on Windows: it behaves exactly like 1.3.2.

- Song Archiver and Song ReNamer, the last two tools missing from the
  macOS (Avalonia) build, are now fully implemented: same folder analysis,
  missing-media detection, media-file grid, and WAV preview as Windows.
  All six tools are now available on both platforms.
- New cross-platform audio preview for WAV playback (Windows: hidden
  PowerShell `SoundPlayer`; macOS: `afplay`), replacing WPF's Windows-only
  `MediaPlayer`.
- Fixed: every `DataGrid` in the macOS build (Sweeper, Song Archiver, the
  multi-song picker) was rendering with no visible rows or headers — the
  DataGrid control's theme was never registered in the app.
- Redrew the Home screen's tool icons to match the polished, filled glyph
  style already used on Windows, replacing thin placeholder line icons
  (including two that had been silently duplicated between tools).
- Signed and notarized with the same Developer ID used for the plugins and
  The Installer.

## 1.3.2 — 2026-09-11

No functional app changes. Packaging only:

- Switched to a framework-dependent publish (needs the .NET 10 Desktop
  Runtime, fetched or bundled by the installer) — much smaller download than
  the old self-contained exe.
- Replaced the raw exe download with a real signed Inno Setup installer:
  Start Menu + optional desktop shortcut, proper Add/Remove Programs entry,
  and Web / Offline flavours depending on whether the target machine has
  internet during install.
- Installer now detects a prior install and offers Update/Reinstall or
  Uninstall, instead of always assuming an update.

## 1.3.1 — 2026-05-31

- **Path Fixer:** fixed XML corruption in `SongPathFixer` when folder names
  contained special characters.
- Added a standalone repair script for `.song` files corrupted by the
  pre-1.3.1 Path Fixer bug.

## 1.3.0 — 2026-05-31

- Added **Path Fixer** — detect and correct broken internal file paths in a
  `.song` after it has been moved or restored.
- Added **Un-Archiver** — restore a song from an archive ZIP and fix its
  internal paths automatically.
- Recent-documents cleanup; assorted bug fixes.

## 1.2.0 — 2026-05-26

- Added **Song Backup** — sync a song folder to a backup location, copying only
  new or changed files.
- Added **Song ReNamer** — rename the whole song package (folder, `.song`
  files, Mixdown/Master audio) in one step.
- In-app help system; home-screen updates.

## 1.x — 2026-03

- Initial suite: **Song Archiver** (optimised ZIP archives with HTML
  documentation, optional inclusion of unused media and Mixdown/Master) and
  **Folder Sweeper** (find and safely delete orphaned cache/temp folders).
- Improved media-path resolution and archive-request logic.

## Unreleased

- Licence changed to PolyForm Noncommercial 1.0.0.
- Six Walls rebrand: app icon, corrected assembly identity, branding assets.
- macOS CI pointed at `trunk`.
