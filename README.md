# On My Terms

[![CI](https://github.com/sxmxc/OnMyTerms/actions/workflows/ci.yml/badge.svg)](https://github.com/sxmxc/OnMyTerms/actions/workflows/ci.yml)
[![Release](https://github.com/sxmxc/OnMyTerms/actions/workflows/release.yml/badge.svg)](https://github.com/sxmxc/OnMyTerms/actions/workflows/release.yml)

Pick where to meet a customer in Schedule I. A **Meeting Location** field appears beside the clock when you accept a request or finish negotiating a counteroffer.

The field starts with the customer’s suggested location. Pick a time to accept it, or open the field and use the mouse wheel or **Previous** and **Next** to browse. Choose a spot, then pick a time. **Customer’s Choice** at the top restores the original location. Canceling the window resets the choice.

## Install

On My Terms targets **Schedule I 0.4.8**. Both runtime builds use game references from 0.4.8f10.

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) and start the game once. The mod was built with 0.7.5.
2. Extract [S1API.Forked 3.3.0](https://github.com/ifBars/S1API/releases/tag/v3.3.0) into the game folder. Include `Mods`, `Plugins` and `UserLibs`. IL2CPP needs `UserLibs/S1Interop.Runtime.dll`.
3. Find **Game Type** in `MelonLoader/Latest.log`. Download **one** ZIP for the [current version](VERSION) from [packages](packages/) using the table below.
4. Close the game. In **Vortex**, replace any older version with the new ZIP, enable it and deploy. For a **manual install**, remove any older `OnMyTerms_*.dll` from `Mods` and extract the ZIP beside `Schedule I.exe`.

| Game Type | Steam branch | ZIP ending |
| --- | --- | --- |
| Il2cpp | Default | `-Il2cpp.zip` |
| Mono | Alternate | `-Mono.zip` |

## Where’s the selector?

Only the host or a solo player can change the location. Players joining a game can still accept deals normally. The field also stays hidden during the tutorial and for customers with a fixed meeting point.

If a normal request has no selector, search `MelonLoader/Latest.log` for `[On_My_Terms]`. A successful startup logs `Meeting location selector initialized.` When reporting a problem, include your game version, runtime, whether you hosted, and what you clicked.

---

[Build and release guide](docs/operator-guide.md) · [How scheduling works](docs/implementation-notes.md) · [Playtest checklist](docs/testing.md)
