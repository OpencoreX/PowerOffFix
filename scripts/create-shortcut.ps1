param(
    [string]$ProjectRoot = (Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent)
)
$exe = Join-Path $ProjectRoot 'bin\Release\net48\PowerOffFix.exe'
$icon = Join-Path $ProjectRoot 'Assets\poweroff.ico'
$desktop = [Environment]::GetFolderPath('Desktop')
$shell = New-Object -ComObject WScript.Shell

function New-Sc([string]$path, [string]$argLine, [string]$desc) {
    $s = $shell.CreateShortcut($path)
    $s.TargetPath = $exe
    $s.Arguments = $argLine
    $s.WorkingDirectory = Split-Path $exe -Parent
    if (Test-Path $icon) { $s.IconLocation = "$icon,0" }
    $s.Description = $desc
    $s.Save()
}

New-Sc (Join-Path $desktop 'PowerOff Fix.lnk') '' 'PowerOff Widget - schedule shutdown'
New-Sc (Join-Path $desktop 'Shutdown Now (Force).lnk') '--shutdown' 'Force shutdown'
$startMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\PowerOff Fix.lnk'
New-Sc $startMenu '' 'PowerOff Widget'
Write-Host 'Shortcuts OK'