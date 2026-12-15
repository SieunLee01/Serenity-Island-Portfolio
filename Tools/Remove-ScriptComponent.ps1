# Removes every MonoBehaviour component that uses the given script GUID from a scene/prefab YAML file.
# Use before deleting a script so no "Missing Script" is left behind.
# Aborts without writing if anything else (e.g. a Button OnClick target) still references the component.
#   Usage: Tools\Remove-ScriptComponent.ps1 -Path <file.prefab|file.unity> -ScriptGuid <guid>
param(
    [Parameter(Mandatory)] [string] $Path,
    [Parameter(Mandatory)] [string] $ScriptGuid
)
$ErrorActionPreference = 'Stop'
$text = [IO.File]::ReadAllText($Path)

# Split into YAML documents (each starts with "--- !u!")
$parts = [regex]::Split($text, "(?m)^(?=--- !u!)")
$removeIds = @()
$kept = foreach ($p in $parts) {
    if ($p -match '^--- !u!114 &(\d+)' -and $p -match "m_Script: \{fileID: 11500000, guid: $ScriptGuid, type: 3\}") {
        $removeIds += ([regex]::Match($p, '^--- !u!114 &(\d+)').Groups[1].Value)
        continue
    }
    $p
}
if (-not $removeIds) { Write-Host "[skip] $Path : no component with that GUID"; return }

$result = -join $kept
foreach ($id in $removeIds) {
    # Remove from the owning GameObject's m_Component list
    $result = [regex]::Replace($result, "(?m)^  - component: \{fileID: $id\}\r?\n", '')
    if ($result -match "fileID: $id\}") {
        throw "$Path : component $id is still referenced elsewhere. Check it manually."
    }
}
[IO.File]::WriteAllText($Path, $result, (New-Object Text.UTF8Encoding($false)))
Write-Host "[ok] $Path : removed $($removeIds.Count) component(s) ($($removeIds -join ', '))"
