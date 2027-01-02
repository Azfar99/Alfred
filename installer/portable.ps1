param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$env:TEMP=$env:TMP=$env:TMPDIR=Join-Path $root 'temp'
New-Item -Type Directory -Force -Path $env:TEMP | Out-Null
if(!$SkipBuild){& .\build.ps1}
$version='3.1.1'
if((Get-Item Alfred.exe).VersionInfo.FileVersion -ne "$version.0"){throw "Rebuild first"}
$job=Join-Path $root ('build\package-'+[guid]::NewGuid().ToString('N'))
$app=Join-Path $job 'app'
$exe="Alfred-$version-Windows-x64-Portable-Setup.exe"
New-Item -Type Directory -Path $app | Out-Null
$files=@('Alfred.exe','COMMANDS-BN.txt','README.md','docs/workspace.png','installer/THIRD-PARTY-NOTICES.txt','skills/briefing.json','models/ggml-small-q5_1.bin','models/silero_vad.onnx','models/wake/keywords.txt','models/wake/tokens.txt','engine/sherpa/sherpa-onnx-c-api.dll','engine/sherpa/onnxruntime.dll','engine/Release/whisper-cli.exe','engine/Release/whisper.dll','engine/Release/ggml-base.dll','engine/Release/ggml.dll')
foreach($pattern in @('models/wake/*.int8.onnx','engine/Release/ggml-cpu-*.dll','third-party/licenses/*.txt','docs/*.md')){
    foreach($f in Get-ChildItem -Path $pattern -File){$files+=$f.FullName.Substring($root.Length+1).Replace('\','/')}
}
if((Get-FileHash models/ggml-small-q5_1.bin).Hash -ne 'ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb'){throw "Run git lfs pull for the speech model"}
$manifest=foreach($rel in $files){
    $file=Get-Item -LiteralPath $rel
    if($file.LinkType -or $file.Length -lt 1){throw "Invalid source file $rel"}
    $target=Join-Path $app $rel
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $target
    [ordered]@{path=$rel;size=$file.Length;sha256=(Get-FileHash -LiteralPath $target).Hash.ToLowerInvariant()}
}
function Write-AlfredMetadata([string]$Path,[string]$Value){
    [IO.File]::WriteAllText($Path,$Value.Replace([string][char]13,'')+[char]10)
}
$cleanup=Join-Path $app 'Remove-Alfred.ps1'
Copy-Item -LiteralPath 'installer\Remove-Alfred.ps1' -Destination $cleanup
$allowed=($files | ForEach-Object {'"'+$_+'"'}) -join ','
$map='class Package { public static readonly string[] Core = new string[]{'+$allowed+'};public const string Cleanup="'+(Get-FileHash -LiteralPath $cleanup).Hash+'";}'
[IO.File]::WriteAllText("$job\Package.cs",$map)
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /target:winexe /optimize+ "/out:$app\Uninstall.exe" /win32icon:installer\Alfred.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll installer\Maintenance.cs "$job\Package.cs"
if($LASTEXITCODE){throw 'Maintenance compilation failed'}
foreach($rel in 'Uninstall.exe','Remove-Alfred.ps1'){
    $target=Join-Path $app $rel
    $manifest+=[ordered]@{path=$rel;size=(Get-Item -LiteralPath $target).Length;sha256=(Get-FileHash -LiteralPath $target).Hash.ToLowerInvariant()}
}
$json=[ordered]@{version=$version;files=$manifest}|ConvertTo-Json -Depth 5
Write-AlfredMetadata "$app\release-manifest.json" $json
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($app,"$job\payload.zip",[IO.Compression.CompressionLevel]::Fastest,$false)
$hash=(Get-FileHash "$job\payload.zip").Hash
[IO.File]::WriteAllText("$job\Release.cs",'class Release {public const string Sha="'+$hash+'";}')
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /target:winexe /optimize+ "/out:$job\$exe" "/resource:$job\payload.zip,app.zip" /win32icon:installer\Alfred.ico /r:System.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll installer\PortableSetup.cs "$job\Release.cs"
if($LASTEXITCODE){throw 'Compiler failed'}
function Test-AlfredPackage([string]$File,[string]$Mode){
    $p=Start-Process -FilePath $File -ArgumentList $Mode -WindowStyle Hidden -WorkingDirectory (Split-Path -Parent $File) -PassThru -Wait
    if($p.ExitCode){throw "Validation failed $Mode in $job"}
}
Test-AlfredPackage "$job\$exe" '--verify-payload'
$installed=Join-Path $job 'verification\Alfred'
foreach($file in $manifest){if((Get-FileHash -LiteralPath (Join-Path $installed $file.path)).Hash -ne $file.sha256){throw "Unpack failed"}}
Test-AlfredPackage "$installed\Uninstall.exe" '--self-test'
Test-AlfredPackage "$installed\Alfred.exe" '--self-test'
Test-AlfredPackage "$installed\Alfred.exe" '--check-speech-engine'
Test-AlfredPackage "$installed\Alfred.exe" '--ui-check'
$check=Start-Process -FilePath "$job\$exe" -ArgumentList '--verify-payload' -WindowStyle Hidden -WorkingDirectory $job -PassThru -Wait
if(!$check.ExitCode -or !(Test-Path "$job\verification\validation.txt") -or !(Select-String -LiteralPath "$job\verification\validation.txt" -SimpleMatch 'Existing installations will be preserved')){throw 'Overwrite guard failed'}
Copy-Item -LiteralPath "$job\$exe" -Destination "releases\$exe"
Copy-Item -LiteralPath "$app\release-manifest.json" -Destination "releases\$exe.manifest.json"
$sha=(Get-FileHash "releases\$exe").Hash.ToLowerInvariant()
Write-AlfredMetadata "$root\releases\$exe.sha256" "$sha  $exe"
$latest=[ordered]@{
    version=$version
    channel='candidate'
    setup=$exe
    bytes=(Get-Item -LiteralPath "releases\$exe").Length
    sha256=$sha
    manifest="$exe.manifest.json"
    payloadFiles=$manifest.Count
    signed=$false
}
Write-AlfredMetadata "$root\releases\latest-build.json" ($latest | ConvertTo-Json)
Write-Output "Verified $($manifest.Count) payload files and native, UI, self-test and overwrite checks. $sha"
