# Build, validate and package

Use a standard Windows 11 x64 account, Windows PowerShell, Git LFS, .NET Framework 4.8, System.Speech and Visual C++ x64 runtime. Work in a writable local repository with several GB of free disk. Avoid a working tree shared with untrusted users. Local dependencies live in engine and models. There is no npm, Python, cloud account or hosted model requirement for the desktop runtime.

~~~powershell
git lfs pull --include="models/**"
.\build.ps1
if ($LASTEXITCODE) { throw 'Build failed' }
.\installer\portable.ps1 -SkipBuild
~~~

The build enumerates source/*.cs, compiles a staged x64 Windows binary with the Framework compiler, runs hidden checks and copies the successful build to Alfred.exe. Exit any running copy before replacing the binary. Use -Launch only for interactive testing. Omit -SkipBuild on the packaging script to rebuild. It assembles an allowlist in build/package-*, embeds the compressed archive, verifies extracted hashes, runs speech, logic and UI diagnostics and tries a second extraction to ensure refusal. Artifacts appear under releases. Rebuilds can differ in timestamp and binary identity.

## Diagnostics

Run from the repository root. Wait for each windowed executable to exit. Use synthetic profiles and data. Ignore old error logs unless they match the current invocation.

~~~powershell
function Invoke-AlfredDiagnostic([string]$Mode) {
    $p = Start-Process -FilePath "$PWD\Alfred.exe" -ArgumentList $Mode -WorkingDirectory $PWD -WindowStyle Hidden -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "Failed $Mode" }
}
Invoke-AlfredDiagnostic '--self-test'
Invoke-AlfredDiagnostic '--check-speech-engine'
Invoke-AlfredDiagnostic '--ui-check'
Invoke-AlfredDiagnostic '--desktop-check'
~~~

Set ALFRED_TEST_RECOVERY=1 for the extended backup and recovery fixture with an available writable F drive. Check build/tests.txt, native-check.txt and ui*.png. The desktop journey uses its own build/journey-* directory. Install Local chat to exercise model, restore and cancel branches. Check journey.txt for those explicit PASS lines. The offline shell check alone skips that branch if weights are absent.

Optional network check --verify-sources probes six download URLs. Optional --bench-chat runs inference on local weights. Run tests/voice.ps1 with FFmpeg on PATH and the optional Bengali packs installed. Inspect build/voice.txt and build/listen.txt. Timings vary with CPU, drivers, voice settings, cache warmth and selected models.

To test HTTP range recovery, place the pinned upstream llama and Piper archives at build/assets/llama.zip and build/assets/piper.zip. Install all three optional packs, then run tests/resume.ps1 on a development checkout. This opt-in online test compiles the production Assets.cs in isolation and creates temporary copies under build/resume-*. Reserve at least 4 GB free disk. It truncates each copy by 1 KiB, runs real downloads, checks integrity and validates a repeat installation. Servers may send full files. Remove only the generated test directory after verification.

## Release checklist

Inspect the diff, changed licenses and payload allowlist. Only versioned release executables use the release LFS rule. Check that Git stores an LFS pointer, inspect the JSON manifest and verify the SHA-256 against a fresh download after pushing. Keep prior tags and history. Do not publish the working profile or build directory. Before broadly distributing, follow [release gates](NEXT_STEPS.md).
