# Use a development checkout with the six pinned source assets available locally.
# Each remote host may return a full file instead of honoring the requested byte range.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$job=Join-Path $root ('build\resume-'+[guid]::NewGuid().ToString('N'))
$env:TEMP=$env:TMP=$env:TMPDIR=Join-Path $job 'temp'
New-Item -ItemType Directory -Path $env:TEMP | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /platform:x64 /codepage:65001 "/out:$job\Resume.exe" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll source\Assets.cs tests\AssetResume.cs
if($LASTEXITCODE){throw 'Compile failed'}
$parts=[ordered]@{
    'chat'='build\assets\llama.zip'
    'voice'='build\assets\piper.zip'
    'Qwen3.5-4B-Q4_K_M.gguf'='models\Qwen3.5-4B-Q4_K_M.gguf'
    'bn.onnx'='engine\voice\bn.onnx'
    'bn.onnx.json'='engine\voice\bn.onnx.json'
    'ggml-bengali-q5_1.bin'='models\ggml-bengali-q5_1.bin'
}
foreach($item in $parts.GetEnumerator()){
    $part=Join-Path $env:TEMP ($item.Key+'.part')
    Copy-Item -LiteralPath $item.Value -Destination $part
    $stream=[IO.File]::OpenWrite($part)
    try{$stream.SetLength($stream.Length-1024)}finally{$stream.Dispose()}
}
Write-Output $job
& "$job\Resume.exe"
if($LASTEXITCODE){throw 'Resume failed'}
