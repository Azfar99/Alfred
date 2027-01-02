param([ValidateSet('Journal','Trust','Backend','Editor')] [string]$Suite='Journal')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$env:TEMP=$env:TMP=$env:TMPDIR=Join-Path $root 'temp'
$job=Join-Path $root ('build\'+$Suite.ToLowerInvariant()+'-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $job -Force|Out-Null
New-Item -ItemType Directory -Path $env:TEMP -Force|Out-Null
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $fw 'WPF'
$sources=Get-ChildItem -LiteralPath source -Filter '*.cs'|Select-Object -ExpandProperty FullName
& "$fw\csc.exe" /nologo /target:exe /platform:x64 /codepage:65001 "/main:Alfred.$($Suite)Proof" "/out:$job\JournalProof.exe" /r:System.Security.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.VisualBasic.dll "/r:$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Speech\v4.0_4.0.0.0__31bf3856ad364e35\System.Speech.dll" "/r:$wpf\UIAutomationClient.dll" "/r:$wpf\UIAutomationTypes.dll" "/r:$wpf\WindowsBase.dll" $sources "tests\$($Suite)Proof.cs"
if($LASTEXITCODE){throw 'Compilation failed'}
& "$job\JournalProof.exe" 2>&1|Tee-Object -FilePath "$job\results.txt"
if($LASTEXITCODE){throw "$Suite checks failed"}
