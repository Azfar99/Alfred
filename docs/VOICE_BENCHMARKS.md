# Speech evaluation

Windows 11 Pro, Ryzen 7 5700X, 16 GB RAM, RTX 3060 12 GB. Both recognition paths below used CPU. Run tests/voice.ps1 after installing the optional Bengali voice and recognition packs. The script produces local WAVs from Windows speech and Bengali Piper, resamples to 16 kHz mono with FFmpeg and sends them to the compiled recognizer. See build/listen.txt. No live microphone recordings or personally identifying inputs are included.

| Prompt or variant | Seconds of audio | Decode ms | Result after punctuation and case normalization |
| --- | ---: | ---: | --- |
| Open calculator | 1.924 | 3037 | Exact |
| What time is it | 1.744 | 3159 | Exact |
| আমার নাম আলফ্রেড | 1.686 | 3316 | Exact |
| এখন কয়টা বাজে | 1.524 | 3198 | Exact |
| আজকের meeting কখন শুরু হবে | 2.127 | 3489 | আজকের মেতিন কখন শুরু হবে |
| English time question at 1.25× | 1.379 | 3143 | Exact |
| Bengali introduction with seeded pink noise | 1.686 | 3333 | Exact |

6 of 7 exact utterances, one word substitution across 24 reference words, sample WER 4.17%. Three English samples used small Q5 multilingual with explicit English. Four Bengali samples used the optional Bengali Q5 pack. Recognition peak sampled at 360 MiB. Each decode includes process startup. Repeated synthetic voices and near-duplicates cannot establish live accuracy.

## Tradeoffs

In a separate four-clip comparison using Bengali Piper, a larger medium model made 1 edit over 14 words and took approximately 4.84 times the audio length. The optional Bengali pack made 2 edits at 1.84 times length. Multilingual small made 15 edits at 1.73 times length. Earlier trials using synthetic eSpeak had 18, 19 and 17 edits on 24 words with multilingual small, base and tiny. Different voices, language settings and test sets change results substantially. Keep multilingual small for broad default coverage and offer explicit Bengali selection. Do not use the synthetic score to promise accuracy or to authorize a sensitive action.

Time to first completed audio buffer was 98 and 31 ms for Windows English and 742, 674 and 689 ms for Bengali Piper. These numbers exclude speaker hardware, listening, generation and human reaction. Live end-to-end response, naturalness, wake misses and false activations remain unmeasured.

## 3.1 CPU trial and fresh synthesis

On the original clips a seven-thread English test took 2028, 2050 and 2082 ms with the same normalized words. Trials at 6, 7 and 8 threads changed the noisy Bengali name to আলফোরেড. The 8-thread trial also disabled the decoder fallback. Retain four threads for Bengali and auto detection. On hosts with 16 or more logical CPU cores the English-only CPU path now uses seven. These timings are single runs and include process launch.

Regenerating the audio with tests/voice.ps1 can change the synthesized pronunciation. The following 3.1 rerun used new samples. Use Python 3 and tests/score_voice.py to reproduce scoring from build/voice.txt, build/listen.txt and the corresponding WAVs. Scores use normalized case, NFC and punctuation removal. Character distance excludes whitespace, counts Unicode code points and does not claim grapheme equivalence.

| Clips | Word edits | Character edits | Median final decode | Real-time factor |
| --- | ---: | ---: | ---: | ---: |
| English, 3 | 0/10 | 0/38 | 2069 ms | 1.24 |
| Bengali, 3 | 0/9 | 0/40 | 3167 ms | 1.93 |
| Mixed, 1 | 3/5 | 11/22 | 3350 ms | 1.54 |
| Total | 3/24 | 11/100 | 3123 ms | 1.57 |

The mixed sentence worsened on fresh synthesis. The raw WER was 12.5% and CER 11%, before any personal corrections. Do not generalize this result. The recorded name fixture passed the full draft, vocabulary, undo and review path. No word-by-word partial result, human speaker trial, punctuation accuracy, sustained CPU utilization or live interruption measurement is claimed. Peak observed ASR memory was 360 MiB. Local inference has no metered speech charge.
