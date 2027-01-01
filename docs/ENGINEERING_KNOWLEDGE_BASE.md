# Engineering knowledge base · 3.1

## Repeatable review cycle

Start with a clean reference commit and current tests. Identify the small behavior to change and a failure that illustrates it. Consult current first-party docs, repository activity, licenses, dependencies and risks. Compare useful candidates on the same inputs. Inspect every file before adding any local skill. Keep local profiles, commands, service credentials and microphone data out of research. Run isolated checks on real artifacts. Record results, regressions, exclusions and the next decision here. If a result is worse, retain the working path. No background service or unattended package installation is enabled.

## Development reference tiers

These are internal decisions. Full URLs, exact revisions, hashes, license choices and dispositions are in [the acquisition ledger](ACQUIRED_SKILLS_AND_STACK_LEDGER.md).

| Source | Tier | Applied lesson | Cost and boundary |
| --- | --- | --- | --- |
| Obra verification | A | Compare the full installer and run fresh suites after edits | Markdown only, no hooks |
| Addy Osmani interface design and testing | A | Separate request contract, transient error state, regression tests | No new production dependency |
| Addy Osmani hardening and accessibility | B | Test protected profile, file handles and exports. Draw explicit focus and expose keyboard actions | Native controls require additional device testing. No external audit script executed. |
| Impeccable and UI/UX Pro Max | A for references | Distinguish functional workspaces from marketing pages, check motion, empty and disabled states | Selected native audit, critique, type and CSV only. Excluded external runners and bootstrap. |
| Anthropic frontend and MCP guidance | B | Restrained presentation and explicit capability discovery | Platform-specific advice filtered for WinForms. No external MCP server runs. |
| Unlicensed or share-alike skill packs | Excluded | Avoid dependency duplication | Review redistribution independently before adoption |

## Voice technology review

Review date 2027-01-02 on the development PC. Documentation and published price examples can change. Rates have different quotas, products and billing units. No accounts were created and no recordings were uploaded. Check exact regions, model versions, current terms and data handling before opting into any hosted evaluation.

- **Local ASR.** Retain whisper.cpp and the tested small CPU path. Whisper and faster-whisper provide MIT-licensed options with different runtimes. CTranslate2 and NVIDIA NeMo need extra packaging and hardware testing. The IndicConformer 600M model card lists Bengali and MIT terms. Its input formats, deployment chain and code-switch behavior need a separate evaluation. The inspected Parakeet variant did not establish Bengali coverage. Riva is a different deployment and licensing decision.
- **Hosted ASR.** Google Speech V2 documents bn-BD in selected regional configurations. The inspected pricing page showed a standard tier of $0.016 per minute. Azure and AWS list bn-IN in their language matrices. Streaming options and rates depend on feature and region. Deepgram lists Bengali in parts of its catalog. Its pricing page returned 429 here. Speechmatics showed a starting $0.16/hour with training opt-in. AssemblyAI showed $0.15 and $0.21/hour examples. These are reference points, not equivalent quotations or permission to share audio. None were used as a fallback.
- **Capture and speech activity.** Existing Silero VAD and native segmentation avoid another audio owner. WebRTC APM and RNNoise are candidates for controlled echo and noise comparisons. Do not introduce a noise gate before measuring consonant loss and interruption behavior. No echo cancellation claim.
- **Speech output.** The bundled Windows voice path and optional Piper are the tested options. The current Piper successor is GPL-3.0. Bengali voice data has separate Attribution-ShareAlike and CMU terms. The older archived executable and model need independent review. Kokoro and XTTS have different language and license coverage. No validated Bengali replacement emerged. Google lists hosted bn-IN voices, subject to external terms.
- **Dictation.** The new review surface handles a completed segment independently from direct voice commands. Original text is visible and can be restored. Explicit phrase mappings are local, bounded and applied once, after interpretation. No guesses about named entities are saved. The review surface has no automatic send. See [benchmarks](VOICE_BENCHMARKS.md).
- **Storage.** SQLite's documented WAL reset fix changes the minimum safe branch for enabling WAL. Native Windows SQLite 3.53.4 passed the development tests. FTS5 stays in memory so the persistent journal does not hold a second cleartext copy.

## Sources checked

- Read · https://github.com/openai/whisper
- Read · https://github.com/SYSTRAN/faster-whisper
- Read · https://github.com/NVIDIA/NeMo
- Read · https://docs.nvidia.com/deeplearning/riva/user-guide/docs/
- Unavailable · https://deepgram.com/pricing
- Read · https://developers.deepgram.com/docs/models-languages-overview
- Read · https://cloud.google.com/speech-to-text/pricing
- Read · https://cloud.google.com/speech-to-text/docs/speech-to-text-supported-languages
- Read · https://azure.microsoft.com/en-us/pricing/details/cognitive-services/speech-services/
- Read · https://learn.microsoft.com/en-us/azure/ai-services/speech-service/language-support
- Read · https://aws.amazon.com/transcribe/pricing/
- Read · https://docs.aws.amazon.com/transcribe/latest/dg/supported-languages.html
- Read · https://www.speechmatics.com/pricing
- Read · https://www.assemblyai.com/pricing
- Read · https://github.com/snakers4/silero-vad
- Read · https://webrtc.googlesource.com/src/+/refs/heads/main/modules/audio_processing/g3doc/audio_processing_module.md
- Read · https://github.com/xiph/rnnoise
- Read · https://github.com/OHF-Voice/piper1-gpl
- Read · https://huggingface.co/hexgrad/Kokoro-82M
- Read · https://huggingface.co/coqui/XTTS-v2
- Read · https://cloud.google.com/text-to-speech/docs/voices
- Read · https://huggingface.co/rhasspy/piper-voices/blob/main/bn/bn_BD/google/medium/MODEL_CARD
- Read · https://arxiv.org/abs/2212.04356
- Read · https://www.sqlite.org/wal.html
- Read · https://www.sqlite.org/changes.html
- Read · https://www.sqlite.org/fts5.html
- Read · https://learn.microsoft.com/en-us/dotnet/standard/parallel-programming/task-cancellation
- Read · https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata
- Read · https://github.com/ggml-org/whisper.cpp/tree/master/examples/stream
- Read · https://huggingface.co/ai4bharat/indic-conformer-600m-multilingual
- Read · https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3
