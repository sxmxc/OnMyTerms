$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/version.ps1"
function Assert-Rejected([scriptblock]$Action) {
    try { & $Action } catch { return }
    throw "Expected rejection of $Action"
}
foreach ($bad in '1.2.3-rc.1','01.0.0','1.0.0+build','1.0.0-beta.02','1.2.3-preview','1.2','1.2.3-ALPHA.1') {
    Assert-Rejected { Read-Version $bad }
}
foreach ($case in @(
    '1.2.3 major 2.0.0','1.2.3-beta.2 minor 1.3.0','1.2.3 patch 1.2.4',
    '1.2.3 alpha 1.2.4-alpha.1','1.2.4-alpha.1 alpha 1.2.4-alpha.2',
    '1.2.3 beta 1.2.4-beta.1','1.2.4-alpha.5 beta 1.2.4-beta.1',
    '1.2.4-beta.1 beta 1.2.4-beta.2','1.2.4-beta.2 stable 1.2.4',
    '1.2.3 minor 1.3.0-alpha.1 alpha','1.2.3 major 2.0.0-beta.1 beta'
)) {
    $from,$part,$expected,$channel = $case.Split(' ')
    if ((Step-Version $from $part $channel) -cne $expected) { throw "Failed $case" }
}
Assert-Rejected { Step-Version 1.2.3 stable }
Assert-Rejected { Step-Version '1.2.3-beta.2' alpha }
Assert-Rejected { Step-Version 1.2.3 patch rc }
Assert-Rejected { Step-Version 1.2.3 rc }
Write-Host 'Version tests passed.'
if (!(Get-Command Test-Packages -ErrorAction Ignore)) { return }
$temp = New-Item -ItemType Directory -Path "obj/test-$([guid]::NewGuid())"
try {
    Copy-Item packages/mods $temp -Recurse
    Copy-Item "packages/OnMyTerms-$version-*.zip" $temp
    Test-Packages $temp
    # Exercise the publisher with a local stand-in for GitHub CLI.
    $capture = @{}
    function gh {
        Set-Variable -Scope 1 -Name LASTEXITCODE -Value 0
        if ($args[0] -eq 'api') { return 'checked' }
        $capture.Command = $args
        $capture.Notes = (Get-Content -Raw -LiteralPath $args[([array]::IndexOf($args,'--notes-file') + 1)]).Trim()
    }
    $null = New-Item -ItemType Directory "$temp/scripts","$temp/packages"
    Copy-Item scripts/github-release.ps1,scripts/version.ps1,scripts/changelog.ps1 "$temp/scripts"
    $publish = "$temp/scripts/github-release.ps1"
    foreach ($v in '1.2.3','1.2.3-alpha.1','1.2.3-beta.2') {
        Set-Content "$temp/VERSION" $v
        Set-Content "$temp/CHANGELOG.md" @('# Changelog','## Unreleased','Next',"## $v","Notes for $v",'## 1.2.2','Old')
        Assert-Rejected { & $publish "v$v" checked $temp }
        foreach ($runtime in 'Il2cpp','Mono') {
            Copy-Item "packages/OnMyTerms-$version-$runtime.zip" "$temp/packages/OnMyTerms-$v-$runtime.zip"
        }
        $capture.Clear()
        & $publish "v$v" checked $temp
        $command = $capture.Command
        $preview = $v -ne '1.2.3'
        if (($command[0..2] -join ' ') -cne "release create v$v" -or $capture.Notes -cne "Notes for $v" -or
            ($command -contains '--prerelease') -ne $preview -or ($command -contains '--latest=false') -ne $preview -or
            (Split-Path $command[-2] -Leaf) -cne "OnMyTerms-$v-Il2cpp.zip" -or
            (Split-Path $command[-1] -Leaf) -cne "OnMyTerms-$v-Mono.zip") { throw "Wrong release command for $v" }
    }
    Assert-Rejected { & $publish v1.2.4 checked $temp }
    Assert-Rejected { & $publish "v$v" moved $temp }
    foreach ($invalid in '## Other',"## $v","## $v`nFirst`n## $v`nSecond") {
        Set-Content "$temp/CHANGELOG.md" $invalid
        Assert-Rejected { & $publish "v$v" checked $temp }
    }
    Write-Host 'Release tests passed.'
    # Simulate a newer build while keeping the staged DLL and ZIP identical.
    $outputs = @{ Mono = 'packages/mods/OnMyTerms_Mono.dll'; Il2cpp = 'packages/mods/OnMyTerms_Il2cpp.dll' }
    Test-Packages $temp -CompareBuild
    $outputs.Mono = $outputs.Il2cpp
    Assert-Rejected { Test-Packages $temp -CompareBuild }
    $mono = "$temp/mods/OnMyTerms_Mono.dll"
    Copy-Item "$temp/mods/OnMyTerms_Il2cpp.dll" $mono -Force
    Assert-Rejected { Test-Packages $temp }
    Set-Content $mono stale
    Assert-Rejected { Test-Packages $temp }
    Copy-Item packages/mods/OnMyTerms_Mono.dll $mono -Force
    $file = "$temp/OnMyTerms-$version-Mono.zip"
    Copy-Item "$temp/OnMyTerms-$version-Il2cpp.zip" $file -Force
    Assert-Rejected { Test-Packages $temp }
    Copy-Item "packages/OnMyTerms-$version-Mono.zip" $file -Force
    $zip = [IO.Compression.ZipFile]::Open($file,'Update')
    try { $null = $zip.CreateEntry('extra') } finally { $zip.Dispose() }
    Assert-Rejected { Test-Packages $temp }
    Remove-Item -LiteralPath $file
    Assert-Rejected { Test-Packages $temp }
} finally {
    if ($temp.Parent.FullName -eq (Resolve-Path obj).Path) { Remove-Item -LiteralPath $temp.FullName -Recurse -Force }
}
Write-Host 'Package rejection tests passed.'
