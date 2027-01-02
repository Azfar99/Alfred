# Alfred desktop packaging

For 3.1.1 run **installer/portable.ps1** from Windows PowerShell or PowerShell on Windows x64 after getting the Git LFS files. Build and run from a writable local path. The .NET Framework compiler, speech libraries, VC++ x64 runtime and Git LFS are required. Only the curated payload in the build script is included.

The output in releases uses the earlier Portable-Setup filename for compatibility. Its interactive setup extracts to a new physical directory, creates a per-user desktop shortcut and registers Alfred in Programs and Features. The verification mode extracts the same payload without changing the user's desktop or registry. It checks each file hash and runs isolated native, UI, routing, maintenance and overwrite tests.

Control Panel runs Remove-Alfred.ps1 under the current Windows script policy. Uninstall.exe presents the choices, validates paths and removes the selected files. The wrapper removes the maintenance pair only after a completed removal. Cancel preserves both. If local scripts are disallowed, run Uninstall.exe directly and remove the maintenance pair manually after the app is uninstalled. No service, scheduled task or policy change is required.

The legacy Inno Setup scripts are retained for historical 2.x source builds only. Do not use them to build a 3.1.1 release.
