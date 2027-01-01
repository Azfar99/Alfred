# Alfred 3.1.0 · Windows x64 portable candidate

Download the [portable setup](https://media.githubusercontent.com/media/Azfar99/Alfred/main/releases/Alfred-3.1.0-Windows-x64-Portable-Setup.exe). Compare the matching SHA-256. The unsigned installer requires a new writable folder. It includes CPU speech and the native desktop app. General local chat and Bengali voice packs are optional separate downloads. See [installation](../README.md), [changes](../docs/CHANGELOG.md) and [verification](../docs/TESTING_REPORT.md). Use latest-build.json for this candidate. VALIDATION.txt and the files below refer to the legacy build.

## Historical release · Alfred 2.0.1 - Windows x64 offline Setup

Run Alfred-2.0.1-Windows-x64-Setup.exe, choose a writable folder, then launch Alfred from Start Menu. Requires Windows10 1809+/Windows11 x64 and .NET4.7.2+. Microsoft VC++ prerequisite included.

Includes CPU multilingual speech model, greeted wake, neural VAD, blue orbit visual, voice draft/correction/explicit send and normal install/uninstall with retained notes/settings. No GPU/Python/API key required. Speech accuracy and real social-site accessibility vary.

Approximately219MB. Unsigned. Tested isolated install/reinstall/uninstall and CPU transcription on the development PC; clean-PC QA remains outstanding.

Upload Setup EXE, matching .sha256 and Windows-x64-manifest.json as GitHub Release assets. Do not commit the generated installer into the source repository.