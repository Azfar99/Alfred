# Baseline audit and change record

Snapshot 06afc9e. The Git history bundle was verified on F before changing the project. This is a design and code review, not a usability study. Scores are subjective estimates of the evidence for each end-to-end path, on a scale from 0 to 10. A low score indicates missing proof or a visible deficiency. Shared values reflect the common shell, coordinator and storage code. For backend paths the visual scores evaluate the user-visible results and diagnostics. No rating certifies accessibility or security.

The dimensions in order are originality (O), bilingual type (T), layout (L), input feedback (I), truthful state (S), voice (V), orb integration (R), accessibility (A), backend (B), data (D), protection (P) and resource cost (C). Any dimension below 8.5 schedules work. Every row below qualifies. Prioritize 14, 15, 13 and 07 before redesigning the shell.

| Path | O | T | L | I | S | V | R | A | B | D | P | C | Finding and action |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Conversation, welcome, composer | 6 | 6 | 7 | 5 | 8 | 7 | 7 | 6 | 7 | 7 | 8 | 7 | Distinct orb, weak disabled contrast. Make actions contextual and replies structured. |
| Memory, facts and export | 4 | 5 | 6 | 5 | 8 | 4 | 5 | 6 | 7 | 6 | 7 | 7 | Project filters exist. Show retrieval origin, ranking and export consequences. |
| Skills and MCP | 4 | 5 | 6 | 5 | 8 | 4 | 6 | 5 | 7 | 7 | 8 | 7 | Keep opt-in trust. Surface permission boundary per step. |
| Models, keys and packs | 4 | 5 | 6 | 6 | 7 | 5 | 5 | 6 | 7 | 7 | 7 | 6 | Separate optional providers from local readiness and progress. |
| Voice controls and wake | 5 | 6 | 6 | 5 | 7 | 6 | 7 | 5 | 7 | 7 | 7 | 6 | Device and interference feedback needed. |
| Activity, timings and events | 4 | 5 | 5 | 4 | 7 | 5 | 6 | 5 | 7 | 7 | 8 | 7 | Need readable units, provenance and a task lifecycle. |
| Saved chats and recovery | 4 | 5 | 5 | 5 | 7 | 4 | 5 | 5 | 5 | 7 | 8 | 5 | UI decrypts on typing. Move lookup to cancellable jobs, protect index. |
| Desktop settings, onboarding | 4 | 6 | 5 | 5 | 7 | 6 | 7 | 5 | 7 | 7 | 7 | 7 | Fixed sizing, partial labels and no daylight choice. |
| Window, tray and rail | 5 | 5 | 5 | 4 | 8 | 6 | 7 | 5 | 7 | 7 | 7 | 7 | Native controls need keyboard traversal, focus and density tuning. |
| Orb, meter and state ring | 8 | 5 | 7 | 6 | 7 | 7 | 8 | 5 | 7 | 7 | 7 | 7 | Real amplitude but spectrally flat. Distinguish all twelve states. |
| Quick overlay | 5 | 5 | 6 | 5 | 7 | 7 | 7 | 5 | 7 | 7 | 7 | 7 | Label truncation and focus return require work. |
| Speech input, VAD, ASR | 5 | 6 | 6 | 5 | 7 | 5 | 7 | 5 | 7 | 7 | 7 | 5 | Multi-second decode. Measure partials and false wakes before tuning. |
| Speech output and interrupt | 6 | 6 | 6 | 6 | 7 | 6 | 7 | 6 | 7 | 7 | 7 | 7 | Separate time to buffer from audible onset and speaker leakage. |
| Provider, streaming and jobs | 5 | 6 | 6 | 5 | 7 | 6 | 6 | 6 | 6 | 7 | 7 | 5 | Bound failure frequency and UI backlog. Preserve cloud isolation. |
| Commands, files, drafts and approval | 5 | 6 | 6 | 5 | 8 | 6 | 6 | 6 | 7 | 6 | 7 | 7 | Check effective storage paths and keep action data distinct from model text. |
| Profile, chat, message and event storage | 4 | 5 | 6 | 5 | 7 | 4 | 5 | 5 | 6 | 7 | 7 | 6 | Version checks lack complete schema validation. Verify WAL, transactional restore and UTF-8. |
| Package, update trust and diagnostics | 5 | 5 | 6 | 6 | 8 | 4 | 4 | 5 | 7 | 7 | 6 | 6 | Unsigned. Require clean-machine install and signing evidence. |

The Impeccable audit and critique references informed the focus, scale and cognitive-load review. UI/UX Pro Max provided state, contrast and feedback criteria. Addy Osmani's interface guidance prioritizes stable results and compatibility. The verification checklist requires runnable evidence before upgrading a status. Do not infer that an imported reference changed the runtime.

## Change evidence

The [checkpoint ledger](MICRO_ENGINEERING_CHECKLISTS.md) distinguishes baseline, implementation and fresh verification. Changes are tracked against the original findings.

- **Journal and history.** Replaced a synchronous substring pass with cancellable, debounced, in-memory full-text and finite bilingual concept search. Added deterministic paging, schema checks and version-sensitive WAL. Replaced repeated commits during recovery with one transaction. Tests 1–48 and the desktop search journey passed. The search remains page-local and title-only. The audit does not claim embedding-level similarity.
- **Verification.** A real model response of ৪২ exposed an English-only assertion. The journey now accepts the correct number in either script and requires both views to contain the completed response. The corrected journey passed with lookup supersession and cancellation.

- **Trust boundaries.** Replaced file-name checks alone with a local drive check, ancestor inspection, locked read, final handle verification and strict decoding. Centralized per-message disclosure and validated provider choice. A fixed vocabulary now bounds journal events. Trust tests and database regression tests passed.

- **Model transport.** Replaced per-token UI posting with a bounded ordered accumulator. Request serialization now starts from a validated provider-specific contract. Three transient failures pause only that provider for 20 seconds. Backend harness passed 29 checks. External service availability was not exercised.

- **Dictation.** A separate review screen preserves heard text, personal corrections, reversible editing and an explicit handoff to the composer. A recorded clip ran through the actual Bengali recognizer and generated an editable draft. No physical device or word-level streaming signoff.
- **Surface.** Replaced the flat blue list with a native vector rail, keyboard finder, hover transition, focus outlines, charcoal and daylight surfaces. The 248 px rail collapses to 64 px. Inspected rendered workspace, daylight, dictation, history, memory and model views. The two tested palettes passed contrast checks for primary design tokens. Color values remain sRGB. No APCA, screen reader or 4K certification.
- **Motion.** The filament renderer now uses warm metallic lines and real audio levels. It drew twelve states in the harness. Frequency-band analysis and physically measured end-to-end audio latency remain open.
