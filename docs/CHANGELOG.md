# Alfred changes

## 3.0.0 candidate · 2027-01-01

Based on the public 2.x desktop tree at 8e846eb. Existing commands, timers, note handling, reviewed drafts, screenshot selection, offline speech and the native orb remain available. No history rewrite or silent replacement of a previous installation.

- Added local streaming chat with optional Qwen3.5-4B through llama.cpp. A leading question mark forces question mode. Optional user-configured providers request consent and omit stored context.
- Added a bilingual home surface with a setup shortcut, eight workspace views, compact overlay, tray access, desktop preferences, keyboard shortcuts, amplitude feedback and reduced motion.
- Added explicit project memories, local document excerpts and the protected chat journal. Save the most recent eight complete pairs by choice. Active drafts reset when switching context. Questions keep their question mode when edited.
- Added read-only declarative skills, a bundled MCP status check, permission review and a bounded local activity log.
- Added optional Piper Bengali speech, explicit Bengali recognition selection, custom two-word English wake phrases, sentence playback, interruption and reproducible audio fixtures.
- Added pinned downloads with resume checks, portable installation, payload verification, startup checks, SQLite migration and recovery checks, offscreen desktop diagnostics and benchmark reports.
- Removed previously tracked runtime files from the current source tree and ignored local data, private keys, optional local models and working files. Earlier Git history is unchanged.

## Upgrading from 2.x

Exit the old application and retain it until verified. Choose a separate writable location. There is no automatic import of old settings, notes or microphone state. Reconfigure devices in Voice. Preserve original personal files outside Git. Use the same Windows account for DPAPI recovery. The 2.0.1 installer and its manifest are historical artifacts.
