# Alfred changes

## 3.1.1 · Windows candidate

- Separate wake greetings from commands with an audio handoff that preserves the next word. Enable wake on Home and preview the selected output device in Voice.
- Decode short commands in a smaller audio window. Keep full context for long dictation.
- Run one local chat worker on demand with bounded caches, explicit idle release and Windows job cleanup for model workers.
- Find features by English or Bengali keyword. Inspect live process working sets and request earlier model release in Activity.

## 3.1.0 candidate · 2027-01-02

- Upgraded saved conversations to schema v3. Added guarded WAL, a stable sort index, bilingual title retrieval, debounced background lookup, transaction-wide import rollback and 48 journal checks. A 3.0 build cannot open an upgraded journal. Use separate folders and retain a pre-upgrade snapshot.
- Added pinned development references, evidence gates, a cross-component review and the sector checkpoint register. Development skills stay out of the installer.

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

## 3.1 security review

- Restrict imported text and recipe paths. Clear unsaved provider keys on navigation. Use explicit event codes and reject unknown providers. Added an offline security harness.

## 3.1 provider reliability

- Coalesce streaming UI work without delaying the first posted update. Validate role order and cap retained context. Track transient provider cooldowns independently.

## 3.1 interaction and voice

- Add editable local dictation with original text, spelling rules, reversible correction and manual handoff. Tune English recognition on 16-thread systems. Record mixed-language limitations.
- Add daylight and graphite palettes, custom vector navigation, focus feedback, view search, compact rail, refreshed filament visuals and a 40-second Windows demo with optional Bengali subtitles.
