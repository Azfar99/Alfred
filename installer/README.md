# Alfred desktop packaging

For 3.1.1 run **installer/portable.ps1** from Windows PowerShell or PowerShell on Windows x64 after getting the Git LFS files. Build and run from a writable local path. The .NET Framework compiler, speech libraries, VC++ x64 runtime and Git LFS are required. Only the curated payload in the build script is included.

The output in releases uses the earlier Portable-Setup filename for compatibility. Its interactive setup extracts to a new physical directory, creates a per-user desktop shortcut and registers Alfred in Programs and Features. The verification mode extracts the same payload without changing the user's desktop or registry. It checks each file hash and runs isolated native, UI, routing, maintenance and overwrite tests.

Control Panel starts Uninstall.exe directly. No shell, service, startup task or script permission is needed. It validates all paths before removal. The small running uninstaller stays in the selected folder and can be deleted after exit. Cancel preserves everything.

The legacy Inno Setup scripts are retained for historical 2.x source builds only. Do not use them to build a 3.1.1 release.
