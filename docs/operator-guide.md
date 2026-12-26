# Repository operator guide

Use `just ci` to check a checkout without the game. To compile or release, follow the Windows setup below.

## First build

Install Git, [just](https://github.com/casey/just), PowerShell 7, the .NET 10 SDK and the .NET 8 runtime for S1Interop. The project targets .NET Standard 2.1 and .NET 6. NuGet restores S1API.Forked 3.3.0. The [tool manifest](../.config/dotnet-tools.json) pins S1Interop 0.1.0.

1. From a Mono install, copy `Schedule I_Data/Managed` and `Schedule I_Data/globalgamemanagers` into the same reference folder outside this repository. Keep the two together so the build can check the patch version.
2. Switch to the matching IL2CPP build. Install MelonLoader and launch the game once to generate `MelonLoader/Il2CppAssemblies`. Leave Steam on IL2CPP.
3. Copy [example.build.props](../example.build.props) to `local.build.props`. Set `LocalIl2CppDeploymentPath` to the folder containing `Schedule I.exe` and `MonoAssembliesPath` to the saved `Managed` directory. The example uses one installation for both MelonLoader folders (`net35` and `net6`).
4. From the repository root, run `just setup` and `just build`. In VS Code, open `OnMyTerms.sln` and select **DualRuntime / Any CPU**.

One `dotnet build OnMyTerms.csproj -c DualRuntime` produces both files. To test locally, copy the matching DLL into the game’s `Mods` folder. Builds leave the game untouched.

| Runtime | Build output |
| --- | --- |
| IL2CPP | `bin/DualRuntime/Il2Cpp/net6.0/OnMyTerms_Il2cpp.dll` |
| Mono | `bin/DualRuntime/Mono/netstandard2.1/OnMyTerms_Mono.dll` |

## Commands

| Command | What it does |
| --- | --- |
| `just` | List the available recipes. |
| `just setup` | Restore tools and packages, validate paths and prepare editor references in `obj/authoring`. Keeps existing local settings. |
| `just build` | Compile both runtimes. |
| `just clean` | Remove DualRuntime build outputs. Keep editor references and `packages/`. |
| `just version` | Print the version from `VERSION`. |
| `just bump <part> [channel]` | Change only `VERSION`. See the examples below. |
| `just ci` | Run the same source and package checks as GitHub Actions. Requires Git, PowerShell 7, .NET and NuGet access. |
| `just package` | Rebuild both DLLs and replace the staged copies and current version’s ZIPs. |
| `just verify` | Rebuild and compare against the existing distributions. Run version and package rejection tests. |
| `just release` | Verify, tag the current commit and push the branch and tag to `origin`. |

### Version examples

Each row starts independently. A numeric bump resets lower components. Adding `alpha` or `beta` starts that channel at 1.

| Command | Starting version | Result |
| --- | --- | --- |
| `just bump major` | 1.2.3-beta.2 | 2.0.0 |
| `just bump minor` | 1.2.3 | 1.3.0 |
| `just bump patch` | 1.2.3 | 1.2.4 |
| `just bump major alpha` | 1.2.3 | 2.0.0-alpha.1 |
| `just bump major beta` | 1.2.3 | 2.0.0-beta.1 |
| `just bump minor alpha` | 1.2.3 | 1.3.0-alpha.1 |
| `just bump minor beta` | 1.2.3 | 1.3.0-beta.1 |
| `just bump patch alpha` | 1.2.3 | 1.2.4-alpha.1 |
| `just bump patch beta` | 1.2.3 | 1.2.4-beta.1 |
| `just bump alpha` | 1.2.4-alpha.1 | 1.2.4-alpha.2 |
| `just bump beta` | 1.2.4-alpha.2 | 1.2.4-beta.1 |
| `just bump stable` | 1.2.4-beta.1 | 1.2.4 |

From stable, `just bump alpha` and `just bump beta` start the next patch. Repeating a channel increments its number. The script rejects beta-to-alpha regression on the same version, promoting an already stable version, leading zeroes, build metadata and other channels such as `rc`.

## What GitHub checks

[CI](../.github/workflows/ci.yml) runs on pushes, pull requests and manual dispatch. The Windows runner calls `./scripts/tasks.ps1 ci` directly. It parses C# and PowerShell, tests version changes, checks both DLLs’ runtime and MelonLoader metadata, and compares each ZIP’s sole entry with its staged DLL. Tag pushes must match `v<VERSION>`.

A matching DLL and ZIP can both be stale. GitHub has no game assemblies to compile against, so run `just verify` locally to catch that case. CI has read-only repository permissions and publishes nothing.

DualRuntime omits debug symbols and Source Link. A portable PDB can include the Git commit ID, and the DLL records the PDB checksum. With those enabled, committing a package can change the next build even when the code is identical. For a local debugging session, use `dotnet build OnMyTerms.csproj -c DualRuntime -p:DebugType=portable -p:DebugSymbols=true`. Use the normal recipes for distribution.

## Cut a release

1. Check `just version`. Bump only if needed. Run `just package`, then `just verify` and the [playtest checklist](testing.md).
2. Review `git status --short`. Include the intended source changes, `VERSION`, both DLLs in `packages/mods/` and both `packages/OnMyTerms-<version>-<runtime>.zip` files in your commit. Packaging leaves older ZIPs in place.
3. Confirm the working tree is clean, the current branch is correct and `origin` has one push URL. Run `just release` only when ready to push. It checks for an unused tag locally and remotely, verifies again, creates an annotated tag at HEAD and pushes both refs atomically. It does not create a GitHub Release.

If the push fails after tagging, keep the local tag. Inspect the branch and tag with the `git ls-remote` command printed by the script. If both landed, stop. If the remote tag is absent and HEAD still matches the intended commit, use the printed atomic push command. Investigate conflicting refs or lack of atomic push support before retrying.

## Refresh references

After a game update, replace the saved Mono folder and metadata together, regenerate IL2CPP assemblies by starting the updated game with MelonLoader, then run `just setup` and `just verify`. Keep `local.build.props` and all game files out of Git.

If IntelliSense loses game types, rerun `just setup` and reload the VS Code window. Check the C# Dev Kit log for the active configuration and the first design-time error. If verification reports a stale DLL, check for source changes and regenerated MelonLoader assemblies. A fresh interop assembly can change the IL2CPP output even when the game version stays the same. Review the change before running `just package`.
