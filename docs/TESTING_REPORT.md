# Alfred 3.1.1 verification

## Windows workstation measurements

The builds ran on a 16 GB Windows host with a Ryzen 7 5700X and RTX 3060. Results are local observations. GPU memory, committed address space, physical working set and startup latency are distinct. Measurements vary with shader compilation, file caching and question length.

- Local Qwen3.5-4B, 40 generated turns with a rolling 8-pair history and one worker. The selected 32-token physical batch peaked at 960 MiB working set. Turn 40 used 958 MiB and 5,411 MiB of Windows private commit. The first response began in 3,603 ms. Subsequent first text took 284 ms median and 294 ms p95. The worker exited on release and reloaded in 2,256 ms. Earlier 64-token batch trials peaked at 983 and 1,236 MiB. The older 3.1.0 three-question run had peaked at 3,143 MiB. The new three-question run reached 800 MiB. These figures are per process and impose no hard limit.
- Automatic release waits until the response stream is complete. It may retire an idle process early if host memory is low, the model working set exceeds 1,024 MiB or Windows private commit exceeds 5,632 MiB. A reply in progress can exceed those values.
- Existing seven local clips, same audio and explicit languages. Median final decode fell from 3,123 to 1,281 ms. Maximum sampled recognition working set fell from 360 to 323 MiB. Six normalized clips matched. The mixed-language meeting question still contained errors.
- Two Windows synthetic voices, 30 greeting, command and negative fixtures, including four wake-to-decoder command paths. All matched. These tests do not establish live speaker accuracy or guarantee that a physical headset was audible.
- Journal, trust and backend proof suites passed 48, 44 and 29 checks. The desktop test covers local completion, history, cancellation and actual process release. The UI check visits nine views and repeats 180 transitions, including guarded manual release and bilingual search. Offscreen timing excludes display latency.

## Final regression and remaining limits

A later run exercised bilingual time and date, Windows memory and disk readings, five calculations, saving and reopening a note, timer persistence, cancellation and simulated expiry, project memory, command negation, literal dictation, saved search, recovery and actual idle shutdown. The tests used isolated data. Real messages, power changes and destructive actions were not executed.

The final development binary processed 40 turns with a measured peak of 925 MiB, 5,391 MiB private commit at turn 40, a warm median of 286 ms and a warm p95 of 370 ms. After unloading, it answered using a saved context fixture. Another run with the selected settings peaked at 1,196 MiB. Cold starts on the local hard disk ranged from approximately 2 seconds to 26.4 seconds. Short commands avoid this load. The default Windows microphone delivered samples but the initial quiet test measured zero on the coarse level meter. Check mic and the speaker picker provide a live hardware check. Physical audibility, spontaneous speech and multi-hour stress remain unverified.

## Daily scenarios

The revised local prompt passed two short letters and two questions in English and Bengali. The check requires the requested names and time references. It does not grade the writing. Check any invented details or placeholders before using drafts. The editor proof launched a second Windows process, changed a dedicated text field, verified undo and rejected a conflicting manual edit. This used a test adapter, without global keystrokes or delivery to any messaging account.

A synthetic English question and two Bengali questions produced the intended topics, correct capital cities and non-silent reply audio. End of input to rendered WAV took 3.27, 3.99 and 2.91 seconds respectively. An earlier randomized Bengali synthesis misrecognized a keyword. The reproducible tests use a fixed Piper voice with random variation disabled. These samples do not predict headset performance. The subsequent 40-turn run peaked at 906 MiB with 5,282 MiB of private commit. First text on a warm model took 300 ms median and 362 ms p95.

## Installation checks

Maintenance tests run all four combinations of retaining and deleting optional packages and personal files, check rejection of path traversal and preserve unrelated files. The package verifier extracts to a new folder and compares each file hash. The network smoke test obtained HTTP 200 from the website URL produced by the router and retrieved live search and news results. This test does not operate a browser or send messages.

## Reproduction

Build with build.ps1. Use --conversation-check for the synthetic question-to-audio path, --everyday-check for routing, folder lookup, drafts and answers, and --public-check for fixed network queries to example.com, Bing and Google News. Run tests/journal.ps1 -Suite Editor for the isolated Windows editor. Run Alfred.exe with --wake-check for synthetic wake samples, --memory-check for 40 local questions and a restart, --ui-check for layout and navigation, or --desktop-check for the desktop workflow. The full test set assumes local weights, installed English Windows voices and the Bengali packs. Only --mic-level-check opens the default input briefly to read counters. Only --output-check plays the short test signals. Neither runs on app startup. Keep build reports and generated audio out of Git.

## 3.1.0 historical baseline

Start with [current evidence and limits](FEATURE_STATUS.md), [the voice comparison](VOICE_BENCHMARKS.md) and [release gates](NEXT_STEPS.md). The following observations are retained as the previous baseline.

## Alfred 3.0.0 candidate verification

Test host on 2027-01-01 was Windows 11 Pro x64, Ryzen 7 5700X, 16 GB RAM and RTX 3060 12 GB. These are local observations. See [diagnostic commands](DEVELOPMENT.md), [voice results](VOICE_BENCHMARKS.md) and [limits](NEXT_STEPS.md). The original baseline was 8e846eb. The release manifest identifies the final executable by SHA-256.

## Evidence by area

| Area | Check and observation | Limits |
| --- | --- | --- |
| Commands and desktop backend | Build and --self-test produced 44 PASS lines. Coverage includes bilingual routing, draft safety, timers, arithmetic, paths, audio segmentation, streams, cancellation and workflow restrictions. | Several assertions share each line. No real external message sent. |
| Data and recovery | Windows SQLite checked transaction rollback, foreign keys, Unicode, index plan, version transitions, scoped isolation, deletion and integrity. Extended fixture with ALFRED_TEST_RECOVERY=1 exercised backup and recovery on F. | Same host and Windows identity. No power loss or disk-full simulation. |
| Security and permissions | Tests cover disabled tools, scope, corrupt profile protection, explicit memory handling, erasure, blocked missing-key call and a real read-only MCP child. | [Security review](SECURITY_REVIEW.md) includes open issues. No paid service tests. |
| UI and accessibility | --ui-check renders eight destinations, checks the conversation at minimum size and exercises working state. --desktop-check verified language switch and return, workspace startup, overlay result, expansion and mic initially off. | No manual Narrator, contrast-theme or multi-DPI signoff. Some controls still use English. |
| AI and integration | Real local model returned 42, recalled MARIGOLD in context and answered ঢাকা. Compact view and main transcript received the answer. Restored saved chat, cancelled the next request and verified no partial turn was saved. | No broad reasoning, correctness or safety evaluation. Ollama and hosted provider end-to-end tests pending. |
| Voice and motion | sherpa-onnx 1.13.8 ABI, wake models and neural VAD loaded. Ten orb states rendered. Seven generated clips decoded. | Physical mic, loopback echo, live barge-in and device hot-swap remain unverified. |
| Asset acquisition | --verify-sources got six HTTP 206 responses through the app after updating TLS and connection behavior. Model inference and Piper used the local assets. The production download code also completed six truncated assets, validated the hashes, unpacked both archives and reused all installed assets on a second attempt. | Repeat the complete graphical download and retry flow on a clean PC. |
| Packaging | Portable build extracts a fresh copy, compares every allowlisted payload hash, reruns native, self-test and UI checks and refuses a second extraction to the same target. | Local automated path only. Publisher signature and clean Windows VM required for distribution. |

## Performance samples

Qwen3.5-4B Q4_K_M (2,740,937,888 bytes), llama.cpp b13880 Vulkan. Times are elapsed milliseconds to first text and completion. A single conversation is too small for percentile estimates.

| Request | First | Complete |
| --- | ---: | ---: |
| Arithmetic after server startup | 25237 | 27254 |
| Context recall, same session | 115 | 151 |
| Bengali capital question | 1426 | 1449 |

Peak observed model host memory was 3143 MiB. Total GPU memory observed went from about 1003 to 4003 MiB including other applications. Model load depends heavily on disk and cache state.

An isolated desktop journey measured 283 ms from the start of the diagnostic inside the UI to its compact form, 49 MiB process working set, 188 ms for 100 drawing iterations with ten PNG writes, 4432/4576 ms on the arithmetic request and 31 ms for cancellation. The preceding run measured 295 ms, 50 MiB, 188 ms, 3280/3395 ms and 31 ms respectively. The final build with the bilingual home screen and a parallel asset test recorded 356 ms, 48 MiB, 242 ms, 28377/28714 ms and 47 ms. Draft clearing in both views and safe question editing also passed. Drawing offscreen omits display composition. The shell measurement excludes process initialization. One 15-read journal fixture took 8 ms, which is insufficient to predict performance for a large history.

Release assessment is a functional single-host candidate with external validation outstanding. See [acceptance work](NEXT_STEPS.md).
