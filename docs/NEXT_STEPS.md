# Handoff and release gates

Use [the build guide](DEVELOPMENT.md) to reproduce checks. Read [measurements](TESTING_REPORT.md), [speech evidence](VOICE_BENCHMARKS.md) and [risk review](SECURITY_REVIEW.md) before changing defaults. The [implementation matrix](IMPLEMENTATION_MATRIX.md) records the earlier gap assessment. Current status follows.

## Verified on one workstation

- Local streamed model, follow-up context, Bengali output, cancellation and transcript recovery.
- Synthetic speech, native wake and VAD initialization, generated voice playback buffers.
- Model and command separation, invalid profiles, explicit memory controls, SQLite migrations, integrity, history scoping and backup recovery.
- Main window rendering, quick overlay, microphone-off initialization, language switching, draft clearing and a read-only tool subprocess.

## Required before general availability

1. **Distribution and licensing.** Confirm redistribution rights and maintain license inventory for every bundled binary and any optional Bengali weights. Keep external packs separate pending review. Obtain an authorized publisher identity, sign both executables, timestamp them and verify a fresh public download. Avoid advising users to bypass Windows warnings.
2. **Clean machine.** Install as an ordinary user on Windows 11 with and without VC++ x64. Exercise an empty folder, an existing folder, long paths, non-ASCII names, low disk and offline mode. Test the complete download, interruption, retry and uninstall journey. Validate without a Vulkan device. Keep an earlier installation for rollback.
3. **Voice.** With consent collect representative Bangla, English and code-switched trials from multiple speakers. Measure wake misses and false positives per hour, transcription word and character error, time to first sound and cancelled output. Cover speakers vs headphones, ambient noise, live interruption, microphone unplug and hotkey conflicts. Require explicit review for consequential commands.
4. **Security and durability.** Review same-user access, binaries, provider isolation, temporary audio and logs. Test a second Windows identity, file locking, disk-full failures, abrupt shutdown and multi-version restore. Test external provider connections only with dedicated accounts and costs approved in advance.
5. **Accessibility and reliability.** Follow [the accessibility checklist](ACCESSIBILITY_REVIEW.md). Run a long idle and repeated conversation soak, check GPU release, memory, handle counts and crash recovery. Validate native app and browser behavior with test accounts before promising third-party compatibility.

## Product backlog

Context retrieval currently uses term overlap. The assistant runs explicit reviewed actions and skills. It has no autonomous web agent, generalized desktop planner, arbitrary remote MCP server, continuous duplex conversation, visual reasoning, cloud synchronization or automatic updater. The interface supports a subset of Bengali strings and rich text. Full localization and full Markdown remain open. Prioritize voice latency and safe recovery over broader automation. Record evidence and acceptance conditions with each change.
