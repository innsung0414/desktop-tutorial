param(
    [Parameter(Mandatory = $true)][string] $MakeNsis,
    [Parameter(Mandatory = $true)][string] $WindowsBuild,
    [Parameter(Mandatory = $true)][string] $Output,
    [switch] $Verification
)

$ErrorActionPreference = 'Stop'
$compiler = (Resolve-Path -LiteralPath $MakeNsis).Path
$payload = (Resolve-Path -LiteralPath $WindowsBuild).Path.TrimEnd('\')
$target = [IO.Path]::GetFullPath($Output)
foreach ($file in @('JumpDashPrototype.exe', 'UnityPlayer.dll', 'JumpDashPrototype_Data\app.info')) {
    if (!(Test-Path -LiteralPath (Join-Path $payload $file) -PathType Leaf)) {
        throw "Windows build is missing $file"
    }
}
if (!(Test-Path -LiteralPath (Split-Path -Parent $target) -PathType Container)) {
    throw "The setup output folder does not exist."
}

$removeList = New-TemporaryFile
try {
    $entries = Get-ChildItem -LiteralPath $payload -Recurse -Force |
        Where-Object { ($_.FullName.Substring($payload.Length + 1) -split '\\' |
            Where-Object { $_ -like '*DoNotShip*' }).Count -eq 0 }
    $commands = foreach ($entry in $entries | Where-Object { !$_.PSIsContainer }) {
        $relative = $entry.FullName.Substring($payload.Length + 1).Replace('$', '$$')
        'Delete "$INSTDIR\' + $relative + '"'
    }
    $commands += foreach ($entry in $entries | Where-Object PSIsContainer |
        Sort-Object { $_.FullName.Length } -Descending) {
        $relative = $entry.FullName.Substring($payload.Length + 1).Replace('$', '$$')
        'RMDir "$INSTDIR\' + $relative + '"'
    }
    [IO.File]::WriteAllLines($removeList.FullName, [string[]]$commands, [Text.UTF8Encoding]::new($true))

    $arguments = @('/V3', '/INPUTCHARSET', 'UTF8', "/DGAME_FILES=$payload", "/DSETUP_EXE=$target", "/DREMOVE_LIST=$($removeList.FullName)")
    if ($Verification) { $arguments += '/DVERIFY_INSTALL' }
    $arguments += (Join-Path $PSScriptRoot 'jumpDash.nsi')
    & $compiler @arguments
    if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $target -PathType Leaf)) {
        throw "NSIS build failed with exit code $LASTEXITCODE"
    }
} finally {
    Remove-Item -LiteralPath $removeList.FullName -ErrorAction SilentlyContinue
}
