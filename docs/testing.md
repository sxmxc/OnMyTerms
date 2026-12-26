# Validation checklist

## Automated and static

- Run `just setup` twice. Confirm local.build.props is unchanged and ignored. Verify the game build and provenance of Mono references. Re-run setup after reference changes.
- Run `just clean`, `dotnet build OnMyTerms.sln`, `just build`, then `just package` for intentional updates. Run `just verify` against existing artifacts before release. It rebuilds with deterministic metadata and checks the actual outputs against both staged files and the single exact ZIP entries. Repeated builds matched byte for byte here.
- Expect `bin/DualRuntime/Mono/netstandard2.1/OnMyTerms_Mono.dll` and `bin/DualRuntime/Il2Cpp/net6.0/OnMyTerms_Il2cpp.dll`. Review only these mod DLLs under `packages/mods` and the corresponding `packages/OnMyTerms-<version>-<runtime>.zip` archives. Each must contain just `mods/<runtime DLL>`.
- Version tests and isolated package corruption tests run through verify. The Git release path was exercised with a disposable repository and bare remote, mocked verification, an annotated tag, atomic push and duplicate rejection. Never run a release against this project as a test.
- Static inspection and generated DLLs establish signatures and compilation. No automated test simulates Unity objects, Harmony detours or FishNet timing.

## In-game checks still required

Run each pass on IL2CPP first, then Mono, using a test save. Record the exact game, loader and S1API versions. Check Latest.log for initialization, patch errors and repeated exceptions. Enable DebugLogs to compare the original, selected and final locations.

- [ ] Ignore the selector and accept with vanilla click count. Negotiate and schedule a counteroffer. Reject a request and receive another.
- [ ] Open, dismiss, scroll, select, change repeatedly and restore Customer's Choice. Test duplicate names, shared and distant locations. Check unavailable points, expired and replaced offers, forced locations and tutorial fallback.
- [ ] Cancel, reopen, switch conversations and schedule consecutive deals with different customers. Ensure choices never leak or apply twice. Simulate failed acceptance and confirm recovery.
- [ ] Verify authoritative location, acceptance text, quest, map and compass. Follow the NPC to arrival, complete the deal and check normal payment and relationship changes. Let another deal expire.
- [ ] Save and reload an accepted deal. Compare destination, markers and completion. Return to menu, load another save and reconnect without stale controls or destroyed references.
- [ ] Repeat phone open/close and back/cancel. Check clipping, hover, scrolling, long localized labels, different resolutions and UI scales, keyboard and controller navigation. Check for duplicate controls, callbacks and accidental acceptance. Custom field controller focus remains unverified.
- [ ] With a modded host, join with modded and unmodded clients. Test simultaneous different and same-customer scheduling, disconnect, reconnect and late join. Compare destinations and authoritative GUIDs. Confirm remote clients retain vanilla behavior including with an unmodded host.
