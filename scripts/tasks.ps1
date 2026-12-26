#requires -Version 7
param([ValidateSet('ci','build','clean','version','bump','package','verify','release')]$Task, $Part, $Channel)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
. ./scripts/version.ps1
$version = (Get-Content -Raw VERSION).TrimEnd([char[]]"`r`n")
$null = Read-Version $version

function Invoke-Build {
    [string[]]$flags = if ($Task -ne 'build') { @('--no-incremental') } else { @() }
    dotnet build ./OnMyTerms.csproj -c DualRuntime -p:AutomateLocalDeployment=false @flags
    if ($LASTEXITCODE) { throw 'DualRuntime build failed.' }
}

function Test-Distributions {
    Invoke-Build
    . ./scripts/packages.ps1
    Test-Packages packages -CompareBuild
    & ./scripts/tests.ps1
}

switch ($Task) {
    version { $version }
    bump {
        $next = Step-Version $version $Part $Channel
        Set-Content VERSION $next -Encoding utf8
        "$version -> $next"
    }
    build { Invoke-Build }
    clean {
        dotnet clean OnMyTerms.csproj -c DualRuntime
        if ($LASTEXITCODE) { throw 'Clean failed.' }
        foreach ($path in 'obj/DualRuntime','bin/DualRuntime') {
            if (Test-Path $path) {
                $resolved = (Resolve-Path -LiteralPath $path).Path
                if ($resolved -ne [IO.Path]::GetFullPath($path) -or (Get-Item $path).LinkType -or
                    (Get-Item (Split-Path $path)).LinkType) { throw "Unsafe clean path $path" }
                Remove-Item -LiteralPath $resolved -Force -Recurse
            }
        }
    }
    package {
        Invoke-Build
        . ./scripts/packages.ps1
        New-Packages
    }
    ci {
        . ./scripts/changelog.ps1
        $null = Get-ReleaseNotes $version
        if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -cne "v$version") {
            throw "Tag $env:GITHUB_REF_NAME does not match VERSION ($version)."
        }
        dotnet tool restore
        if ($LASTEXITCODE) { throw 'Local tool restore failed.' }
        dotnet restore ./OnMyTerms.csproj
        if ($LASTEXITCODE) { throw 'Project restore failed.' }
        . ./scripts/packages.ps1
        & ./scripts/syntax.ps1
        Test-Packages packages
        & ./scripts/tests.ps1
    }
    verify { Test-Distributions }
    release { . ./scripts/release.ps1 }
}
