$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$env:TEMP=$env:TMP=$env:TMPDIR=Join-Path $root 'temp'
function Invoke-AlfredBench([string]$Mode){
    $p=Start-Process -FilePath "$root\Alfred.exe" -ArgumentList "--bench-$Mode" -WorkingDirectory $root -WindowStyle Hidden -Wait -PassThru
    if($p.ExitCode){throw "Benchmark failed. See build/--bench-$Mode.err"}
    Get-Content "build\$Mode.txt" -Encoding UTF8
}
Invoke-AlfredBench voice
for($i=0;$i -lt 7;$i++){
    $src=if($i -eq 5){1}elseif($i -eq 6){2}else{$i}
    $filter=@()
    if($i -eq 5){$filter=@('-af','atempo=1.25')}
    if($i -eq 6){$filter=@('-f','lavfi','-i','anoisesrc=color=pink:amplitude=0.07:seed=4','-filter_complex','[0:a][1:a]amix=inputs=2:duration=first')}
    & ffmpeg -nostdin -v error -y -i "build\voice-$src.wav" @filter -ar 16000 -ac 1 "build\input-$i.wav"
    if($LASTEXITCODE){throw 'Audio fixture conversion failed.'}
}
Invoke-AlfredBench listen
