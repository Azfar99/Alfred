# Engineering cycle status

For 3.1.1 see [current measurements](TESTING_REPORT.md) and [changes](CHANGELOG.md). Earlier milestones follow.

06afc9e is the previous tested package. [Test evidence](TESTING_REPORT.md) describes the 3.0.0 desktop candidate. The new cycle starts with the [checkpoint register](MICRO_ENGINEERING_CHECKLISTS.md) and [baseline audit](REDESIGN_AND_SKILL_UPGRADE_LOG.md). Only fresh observations count toward the new cycle. Unverified items remain pending. The dependency order starts with the journal, security and backend.

## Sector 14 · VERIFIED on the development host

1. Framework build, native speech check and 44 PASS lines. Journal proofs run with tests/journal.ps1, which compiles the production sources into an isolated runner.
2. The 45 numbered journal assertions align with the checkpoint IDs. Additional 46–48 cover rollback of an interrupted import, project-only import and refusal to import a file into itself.
3. The saved chat view was rendered, inspected and exercised with an immediate query change from English to সভা and navigation away during a pending search. The fixture passed on both views. No claim of a full screen-reader or display matrix.
4. Scope, malformed schema, gap, orphan, cancelled lookup, unsupported version, duplicate destination and transaction failure cases exercised. SQLite 3.53.4 on this host supports memory-only FTS5. User-selected data stays DPAPI-protected. An in-memory index cannot defend against a process running as the current user.
5. Changes and limits are in [storage](DATABASE_ARCHITECTURE.md). The next dependency is sector 15. See [the audit](REDESIGN_AND_SKILL_UPGRADE_LOG.md).

## Sector 15 · VERIFIED for the listed local controls

Run tests/journal.ps1 -Suite Trust. 44 assertions cover protected profile reads, export content and removal, hidden key clearing, command-shaped model output, non-executable documents, provider denial and destination, import restrictions and event allowlisting. The remaining evidence overlaps the 48 journal tests for event pruning, the native MCP child test and --desktop-check for compact draft clearing. File redirect classification is tested via a simulated attribute. No real credential or network share is required. The file picker checks the final opened handle. Manual adversarial review, external service behavior and organizational policy testing remain separate release conditions.

## Sector 13 · VERIFIED for local contract and lifecycle checks

29 assertions with tests/journal.ps1 -Suite Backend exercise typed requests, eight-pair and character limits, hosted payload isolation, invalid streams, token cancellation, one posted callback per backlog, ordered updates, per-provider failure cooldown and clearing. The live desktop run used a loopback server with authorization, completed in 3429 ms and cancelled the next request in 31 ms. The startup, idle-unload path and cancellation wiring were also reviewed in LocalHost and the UI timer. No live paid requests. An extended idle soak and service outage exercise remain open.

## 3.1 desktop and voice milestone

VERIFIED on this PC. The built-in suite reported 44 PASS lines. Independent Journal, Trust and Backend runners check 48, 44 and 29 assertions respectively. --ui-check exercises nine views, a daylight switch and compact width. --desktop-check completed the overlay, actual Qwen response, cancellation, bilingual lookup, real speech decoding of a prerecorded fixture, editable correction, restoration and draft-only transfer. The final filmed run measured 383 ms for the diagnostic shell excluding the lookup fixture, 55 MiB app working set, 221 ms for 120 offscreen orb draws including 12 PNG files, 3006 ms to first arithmetic text, 3112 ms to completion and 32 ms to cancel a subsequent reply.

IMPLEMENTED. Native graphite and daylight palettes, grouped icon navigation with a compact mode and Ctrl+K, nine destinations, a personal dictation vocabulary, and a local speech review surface. Tested text tokens on the three panel colors gave minimum WCAG contrast 7.36:1 in graphite and 5.34:1 in daylight. This does not cover every custom or system-drawn state.

PENDING. No certification of all 740 criteria. Physical microphone and speaker loop, echo control, true partial ASR, mixed-language robustness, full theme coverage, screen readers, display scaling, hands-on accessibility, cloud service testing, clean-machine release testing, signing and commercial license review remain open. The user-facing milestone includes selected interface and packaging changes alongside pending voice work. The [knowledge base](ENGINEERING_KNOWLEDGE_BASE.md) records source choices.

The demo uses the real app with a separate synthetic profile, a prerecorded Bengali Piper sample and an optional local model. It edits together two actual diagnostic runs. The same prompt produced additional incorrect text on one run. Verify model answers. No desktop outside Alfred was captured. To reproduce captures, generate voice fixtures, install the local model and optional Bengali packs, set ALFRED_DEMO=1 for --desktop-check only and inspect the isolated journey folder. The demo assumes the development language packs and a recognized name and can fail on another voice.
