# Alfred 3.1.0 verification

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
