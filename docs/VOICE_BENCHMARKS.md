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
