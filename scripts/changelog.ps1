function Get-ReleaseNotes([string]$Version, [string]$Path = "$PSScriptRoot/../CHANGELOG.md") {
    $sections = (Get-Content -LiteralPath $Path -Raw) -csplit '(?m)^##[ \t]+'
    $heading = '\A' + [regex]::Escape($Version) + '[ \t]*(?:\r?\n|\z)'
    $entries = @($sections | Select-Object -Skip 1 | Where-Object { $_ -cmatch $heading })
    if ($entries.Count -ne 1) { throw "Expected one '## $Version' section in $Path." }
    $body = ($entries[0] -creplace $heading, '').Trim()
    if (!$body) { throw "Empty changelog for $Version." }
    $body
}
