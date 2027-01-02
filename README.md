# Alfred 3.1.1 for Windows

[Watch the 40-second demo](https://raw.githubusercontent.com/Azfar99/Alfred/main/releases/Alfred-3.1-Demo.mp4) · [3.1.1 verification](docs/TESTING_REPORT.md)

A desktop companion for Bangla and English. Use the floating orb for a short question or open the workspace to talk, run commands, review a task, or resume a saved conversation. The microphone starts off. Core commands require no account or cloud API.

**Candidate build · Windows x64 · unsigned.** Hardware, security, accessibility and licensing review are ongoing. Read [verification and release gates](docs/TESTING_REPORT.md) before distribution.

[বাংলা নির্দেশিকা](docs/USER_GUIDE.md) · [Architecture](docs/ARCHITECTURE.md) · [Development](docs/DEVELOPMENT.md) · [Security](docs/SECURITY_REVIEW.md)

![Alfred on Windows with local chat installed](docs/workspace.png)

## Install

1. Download [Windows portable setup](https://media.githubusercontent.com/media/Azfar99/Alfred/main/releases/Alfred-3.1.1-Windows-x64-Portable-Setup.exe) and compare its [SHA-256](releases/Alfred-3.1.1-Windows-x64-Portable-Setup.exe.sha256) using PowerShell Get-FileHash. A tiny text file is a Git LFS pointer. Use the download link or Git LFS to get the installer.
2. On Windows 11 x64 with .NET Framework 4.8 and the Microsoft Visual C++ x64 runtime, open the setup and choose a **new** writable folder on a local drive. Keep your earlier installation and personal data until you have tested the new one. On the development workstation use the F drive. Do not override an organizational security block.
3. Open Alfred.exe. Click Talk for one utterance or type a command. Try “What time is it?” and “এখন কয়টা বাজে”. Use the tray to reopen or exit.
4. For general answers open **Models → Local chat**. It fetches about 2.8 GB of pinned Qwen3.5-4B and llama.cpp assets. Allow room for the download and model memory. Vulkan acceleration is recommended. No hosted key is needed. For Bengali output, install বাংলা voice. For explicit Bengali recognition, review the optional বাংলা ASR model terms and select বাংলা in Voice. Downloads require network access.

**Storage** — optional chat snapshots and local settings stay in data under the installation. Closing the window hides it to the tray unless changed in Desktop. The setup does not register an OS service, shortcut or automatic startup. To uninstall, exit from the tray, preserve your records and remove the portable folder. Backups are separate. See [data and recovery](docs/DATABASE_ARCHITECTURE.md).

[Changes since 2.x](docs/CHANGELOG.md) · [Speech benchmarks](docs/VOICE_BENCHMARKS.md) · [Remaining release gates](docs/NEXT_STEPS.md)

## Wake, voice and memory

Choose **Enable wake** on Home or press Ctrl+Alt+M. Say “Hi Alfred”, “Hello Alfred”, “Okay Alfred”, “Hey Alfred” or “Are you there, Alfred?” Wait for the short reply or include a command in the same breath. An optional two-word custom phrase replaces the built-in list. Talk captures a single turn. The wake word detector stays off until enabled.

Open **Voice** with Ctrl+5. Use **Check mic** while paused, try the two voice previews and select your headphones or speakers before saving. The deep preset uses a lower pitch, a Windows male voice when available and the Bengali pack’s speaker 9. Bengali recognition takes priority when installed and no explicit language has been saved. Switch to English for English commands. Automatic language selection can take longer.

Open **Activity** with Ctrl+6 to see separate app and model working sets. Unload an idle model manually or enable **Unload local chat after every reply**. This saves memory between requests at the cost of reloading the weights. The default idle times are 20 seconds in the foreground and 5 seconds with both windows hidden. Search for RAM, mic or মাইক with Ctrl+K.

## Dictate and review

Press **Ctrl+9** to open Dictation with wake listening paused. Choose বাংলা after installing its recognition pack, or English. Record one thought at a time. When you pause, the editable draft appears next to the original text. Add spelling rules such as আলফ্রেড = Alfred on separate lines. **Use as question** moves the draft into the composer without sending it. You can also copy it directly. This is local segment recognition. Code-switching, names and accents can still require manual corrections.

Use **Ctrl+K** to find a view, **Ctrl+B** to collapse the sidebar, and **Desktop → Daylight theme → Apply** to change the palette. Saved titles are searched within the current page. The new journal format requires 3.1. Keep older installations separate. The journal backup and recovery feature requires the F drive.

## Build from source

Install Git LFS, then use PowerShell on Windows. Building does not download local chat weights or launch the assistant automatically.

```powershell
git clone https://github.com/Azfar99/Alfred.git
Set-Location Alfred
git lfs pull --include="models/**"
.\build.ps1
.\Alfred.exe
```

The repository retains historical material for earlier versions. PROGRESS.md, archived validations, CUDA instructions and COMMANDS-BN.txt reflect previous builds. Use the current guides under docs for this version. Do not commit data, audio captures or credentials.
