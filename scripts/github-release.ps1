#requires -Version 7
param(
    [Parameter(Mandatory)][string]$Tag,
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][string]$Source
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/version.ps1"
. "$PSScriptRoot/changelog.ps1"

$version = (Get-Content -Raw -LiteralPath "$Source/VERSION").TrimEnd()
$parsed = Read-Version $version
if ($Tag -cne "v$version") { throw "Tag $Tag does not match VERSION ($version)." }
$notes = Get-ReleaseNotes $version
$assets = foreach ($runtime in 'Il2cpp','Mono') {
    (Get-Item -LiteralPath "$Source/packages/OnMyTerms-$version-$runtime.zip").FullName
}

# A manual run may target an older tag. Publish only the commit that passed CI.
$repo = $env:GITHUB_REPOSITORY
$remoteCommit = gh api "repos/$repo/commits/refs%2Ftags%2F$Tag" --jq .sha
if ($LASTEXITCODE -or $remoteCommit -cne $Commit) { throw "Cannot confirm $Tag still points to $Commit." }

$file = New-TemporaryFile
try {
    Set-Content -LiteralPath $file.FullName -Value $notes -Encoding utf8
    $flags = @()
    if ($parsed.Channel) { $flags = @('--prerelease', '--latest=false') }
    gh release create $Tag --repo $repo --verify-tag --title "On My Terms $version" --notes-file $file.FullName @flags @assets
    if ($LASTEXITCODE) { throw "Could not publish $Tag. Check GitHub Releases for an existing release or partial draft." }
} finally {
    Remove-Item -LiteralPath $file.FullName
}
