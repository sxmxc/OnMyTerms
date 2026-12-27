$pin = (Get-Content -Raw .config/dotnet-tools.json | ConvertFrom-Json).tools.s1interop.version
$cache = (Get-Content -Raw obj/project.assets.json | ConvertFrom-Json -AsHashtable).packageFolders.Keys | Select-Object -First 1
$toolDir = "$cache/s1interop/$pin/tools/net8.0/any"
Add-Type -Path "$toolDir/Mono.Cecil.dll"
$outputs = @{
    Mono = 'bin/DualRuntime/Mono/netstandard2.1/OnMyTerms_Mono.dll'
    Il2cpp = 'bin/DualRuntime/Il2Cpp/net6.0/OnMyTerms_Il2cpp.dll'
}

function Test-Assembly($runtime, $file) {
    $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $file).Path)
    try {
        $numeric = $version.Split('-')[0] + '.0'
        $attributes = @{}
        foreach ($a in $asm.CustomAttributes) { $attributes[$a.AttributeType.Name] = $a }
        $info = $attributes.MelonInfoAttribute.ConstructorArguments
        if ($asm.Name.Name -cne "OnMyTerms_$runtime" -or $asm.Name.Version.ToString() -ne $numeric -or
            $attributes.AssemblyFileVersionAttribute.ConstructorArguments[0].Value -ne $numeric -or
            $attributes.AssemblyInformationalVersionAttribute.ConstructorArguments[0].Value -cne $version -or
            $info[0].Value.FullName -cne 'OnMyTerms.Core' -or $info[1].Value -cne 'On My Terms' -or
            $info[2].Value -cne $version -or $info[3].Value -cne 'Voidmoose' -or
            $attributes.MelonGameAttribute.ConstructorArguments[1].Value -cne 'Schedule I') { throw "Wrong metadata in $file" }
        $refs = $asm.MainModule.AssemblyReferences
        foreach ($name in 'Assembly-CSharp','0Harmony','MelonLoader','UnityEngine.UI','S1API') {
            if ($name -cnotin $refs.Name) { throw "Missing $name in $file" }
        }
        $native = $runtime -eq 'Il2cpp'
        if ($native -and 'S1Interop.Compiler.Generated.S1InteropEventRepair' -in $asm.MainModule.GetTypeReferences().FullName) {
            throw "Machine-specific S1Interop event repairs in $file"
        }
        # MelonLoader 0.7.5 serializes CompatibleDomains as an Int32 after the attribute prolog.
        $domain = [BitConverter]::ToInt32($attributes.MelonPlatformDomainAttribute.GetBlob(), 2)
        if ($domain -ne (1 + [int]$native) -or
            $attributes.MelonGameAttribute.ConstructorArguments[0].Value -cne 'TVGS' -or
            ($refs | Where-Object Name -eq S1API).Version.ToString() -ne '3.3.0.0' -or
            ('S1Interop.Runtime' -in $refs.Name) -ne $native -or ('netstandard' -in $refs.Name) -eq $native -or
            ('Il2CppScheduleOne.Economy.Customer' -in $asm.MainModule.GetTypeReferences().FullName) -ne $native) {
            throw "Wrong runtime references in $file"
        }
    } finally { $asm.Dispose() }
}

function Test-Packages($root, [switch]$CompareBuild) {
    foreach ($runtime in $outputs.Keys) {
        $entry = "mods/OnMyTerms_$runtime.dll"
        $file = Join-Path $root $entry
        Test-Assembly $runtime $file
        $hash = (Get-FileHash -LiteralPath $file).Hash
        if ($CompareBuild -and (Get-FileHash -LiteralPath $outputs[$runtime]).Hash -ne $hash) {
            throw "Stale $entry. Run just package after rebuilding the mod."
        }
        $zip = [IO.Compression.ZipFile]::OpenRead("$root/OnMyTerms-$version-$runtime.zip")
        try {
            if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne $entry) { throw "Expected only $entry" }
            $stream = $zip.Entries[0].Open()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -ne $hash) { throw "Wrong ZIP contents for $entry" }
            } finally { $stream.Dispose() }
        } finally { $zip.Dispose() }
        if ($root -eq "packages") { Write-Host "Verified $root/$entry and $root/OnMyTerms-$version-$runtime.zip" }
    }
}

function New-Packages {
    $stage = New-Item -ItemType Directory -Path "obj/pack-$([guid]::NewGuid())"
    try {
        $null = New-Item -ItemType Directory "$stage/mods"
        foreach ($runtime in $outputs.Keys) {
            Test-Assembly $runtime $outputs[$runtime]
            $entry = "mods/OnMyTerms_$runtime.dll"
            Copy-Item -LiteralPath $outputs[$runtime] -Destination "$stage/$entry"
            $zip = [IO.Compression.ZipFile]::Open("$stage/OnMyTerms-$version-$runtime.zip",'Create')
            try { $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$stage/$entry",$entry) }
            finally { $zip.Dispose() }
        }
        Test-Packages $stage -CompareBuild
        $null = New-Item -ItemType Directory packages/mods -Force
        Copy-Item "$stage/mods/*.dll" packages/mods -Force
        Copy-Item "$stage/*.zip" packages -Force
        Test-Packages packages -CompareBuild
    } finally {
        if ($stage.Parent.FullName -eq (Resolve-Path obj).Path) { Remove-Item -LiteralPath $stage.FullName -Recurse -Force }
    }
}
