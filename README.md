# On My Terms

A Schedule I 0.4.8 alpha mod by Voidmoose. Choose a registered meeting point for one customer request in the phone's existing scheduling window. The game still handles the deal, travel, payment and saving. Both runtime builds compile. Gameplay and multiplayer validation are pending.

## Install and play

1. Install MelonLoader (built against 0.7.5). Install the complete [S1API.Forked 3.3.0 release](https://github.com/ifBars/S1API/releases/tag/v3.3.0), including `Plugins`, `Mods` and `UserLibs`. The IL2CPP build needs `UserLibs/S1Interop.Runtime.dll`. The compiler is only for development.
2. Check **Game Type** in `MelonLoader/Latest.log`. Use the **Il2cpp** ZIP for IL2CPP (normally the default Steam branch) or **Mono** for Mono (normally alternate). Remove any older OnMyTerms DLLs. Extract one ZIP into the game folder beside the executable.
3. Accept an incoming request or schedule an accepted counteroffer. Leave **Customer's Choice** alone and pick the time as usual, or open **Meeting Location**, scroll and select a point. Click the field again to dismiss the list. Choose Customer's Choice to reset. Canceling the window discards your selection.

The selector targets single-player and the local host. Remote clients follow normal scheduling because the acceptance RPC cannot submit a location. Tutorial and forced-location customers are excluded. Native paths to distant and shared locations, controller operation and multiplayer races still need playtesting. Enable `DebugLogs` in the `OnMyTerms` MelonPreferences category for diagnostics.

## Develop

Use Windows, PowerShell 7, just, Git and a .NET SDK with .NET 8 runtime and net6.0 targeting support (tested with SDK 10.0.405). Install MelonLoader and launch IL2CPP once to generate interop assemblies. Keep matching Mono references from your own game. VS Code with C# Dev Kit and ilspycmd are useful for development.

Copy `example.build.props` to ignored `local.build.props`. Point both deployment roots at the active IL2CPP game if it has both MelonLoader runtime folders. Set `MonoAssembliesPath` to your separate Mono `Managed` folder. Preserve the matching Mono `globalgamemanagers` beside that folder when available for version checking. Alternatively, start without a local file and run `pwsh -NoProfile -File ./setup.ps1 -Il2CppPath "<game>" -MonoManaged "<references>/Managed"`. Setup preserves existing overrides. Automatic deployment is disabled.

Run `just setup` to restore the manifest's S1Interop 0.1.0 tool and stable NuGet dependencies. Open `OnMyTerms.sln` with DualRuntime / Any CPU. `just build` runs `dotnet build ./OnMyTerms.csproj -c DualRuntime`. The project builds Mono and invokes its own IL2CPP pass. See [implementation notes](docs/implementation-notes.md) for paths and validation details.

| Command | Result |
| --- | --- |
| `just` | List recipes |
| `just clean` | Clear DualRuntime intermediates and outputs, retaining distributions |
| `just version` | Read `VERSION` |
| `just bump major`, `minor` or `patch` | Increment that component and reset lower components |
| `just bump minor alpha`, `just bump major beta` | Start a prerelease at the requested increment. Patch works too |
| `just bump alpha` or `just bump beta` | Increment the channel, advance alpha to beta, or start at the next patch from stable |
| `just bump stable` | Remove an existing prerelease suffix |
| `just package` | Build once and refresh both `packages/mods` DLLs and versioned ZIPs |
| `just verify` | Rebuild once and compare existing distributions without rewriting them |
| `just release` | Verify the current version, create an annotated `v<VERSION>` tag and atomically push it with the current branch to origin |

Only stable, alpha.N and beta.N versions are accepted. Bumps edit only `VERSION`. For a release, follow [testing](docs/testing.md), package, verify and review the four distribution files. Commit intended changes separately before an authorized release. The release command requires clean Git state, a branch, one origin push URL, an unused local and remote tag and atomic push support. It never increments, commits or publishes to a mod site. If push fails, inspect the reported local tag and remote refs before retrying.
