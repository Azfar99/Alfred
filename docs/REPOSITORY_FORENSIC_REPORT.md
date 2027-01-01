# Alfred baseline

The public Azfar99/Alfred repository had one branch, main at 8e846eb6b5a70314787f8637c018308afdd5e14d (2.0.1), and no tags or GitHub releases at inspection. The new checkout was clean with no separate source tree. The previous public history is the rollback point. Git LFS supplied eight voice assets. The archived installer is not a development dependency.

| Area | Baseline finding | Decision |
| --- | --- | --- |
| Entry | Start-Alfred.vbs → Alfred.exe → Program.Main, single instance per path and a WinForms Orb timer | Keep the overlay and hotkeys, add a proper conversation window |
| Speech | SpeechInput owns waveIn, an in-memory ring, sherpa-onnx Zipformer and Silero. SpeechTranscriber launches whisper.cpp, optional CUDA Turbo then CPU. SAPI was synchronous per phrase. | Keep native capture, add user interruption, language-aware output and partial response playback |
| Intelligence | Commands and VoiceActions parse Bengali and English with broad substring rules. Unknown commands retry twice. No LLM or conversation service. | Separate command execution from discussion and enforce a permission decision before effects |
| User data | Local notes, timers and status. The previous Git tree actually tracked three runtime files. There was no assistant memory database. | Stop tracking live data. Exclude it from packages. Use protected, opt-in memory and volatile conversation turns |
| Automation | Drafting uses focused desktop controls. ScreenGrab captures regions. Helpers discovers shortcuts. Power actions have a confirmation and countdown. | Preserve checks and add a deny-by-default review boundary. Never send model output back through command parsing |
| Build | Framework CSC, embedded regression tests and native checks, post-build app startup, versioned Inno payload and Git LFS | Make builds noninteractive, retain the old installer recipe separately, verify the candidate in isolation |
| Evidence | The former PROGRESS and history trees document earlier testing. Some instructions contain old absolute paths and optional hardware assumptions. | Treat those as historical, not current measurements |

There is no web backend, OAuth service, subscription, remote telemetry, or plugin runtime required by the original. Dependencies include Windows UI Automation, .NET Framework, System.Speech, native ONNX and whisper libraries and a VC++ x64 runtime. Do not execute old binaries to test new source. Old history may include previously published local artifacts. Removing tracking cannot revoke that history.
