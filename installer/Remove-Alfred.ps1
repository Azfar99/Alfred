# Control Panel entry for the current user's installation.
# Only a confirmed successful interactive removal returns 42. Cancel leaves both files in place.
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($PSScriptRoot)
if($root.Length -le 3 -or $root.StartsWith('\\')){throw 'Invalid application directory'}
function Assert-AlfredDirectory {
    for($p=Get-Item -LiteralPath $root;$null -ne $p;$p=$p.Parent){
        if($p.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked directory'}
    }
}
Assert-AlfredDirectory
$helper=Join-Path $root 'Uninstall.exe'
$env:TEMP=$env:TMP=$root
$parent=Split-Path -Parent $root
Set-Location -LiteralPath $parent
[Environment]::CurrentDirectory=$parent
$app=Start-Process -FilePath $helper -WorkingDirectory $parent -PassThru -Wait
if($app.ExitCode -ne 42){exit $app.ExitCode}
Assert-AlfredDirectory
if(Test-Path -LiteralPath (Join-Path $root 'Alfred.exe')){throw 'Application still present'}
if(Test-Path -LiteralPath (Join-Path $root 'release-manifest.json')){throw 'Installation still present'}
Remove-Item -LiteralPath $helper
Remove-Item -LiteralPath $PSCommandPath
if([IO.Directory]::GetFileSystemEntries($root).Length -eq 0){
    [IO.Directory]::Delete($root,$false)
}
