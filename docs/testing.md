# Playtest checklist

Use a test save. Run the same checks on IL2CPP and Mono with one mod DLL installed. Record the mod version, game build, runtime and host/client role. For location mismatches, enable `OnMyTerms.DebugLogs` in MelonPreferences and save the relevant lines from `MelonLoader/Latest.log`.

## Startup

- [ ] On IL2CPP, try the same packaged DLL on two installations with independently generated MelonLoader wrappers. Confirm both logs show On My Terms initializing without S1IC040 and the scheduling field appears for the host.

## One deal from start to finish

- [ ] Accept a request without touching the new field. Picking a time should still be the last click.
- [ ] Negotiate a counteroffer. Pick a distant location, change it, then schedule. For example, change Behind the auto shop to Basketball court. Check that the customer’s next reply, quest, map and compass all reference the court.
- [ ] Save and reload before the meeting. Follow the customer to the selected point and complete the deal. Check payment and relationship changes.

## Try to carry a choice into another deal

- [ ] Choose a point, close the list, reopen it and restore **Customer’s Choice**. The original meeting point should return.
- [ ] Cancel scheduling, switch conversations and reopen. Reject a request, let another expire and retry after a failed acceptance. Each new offer should start at its own default.
- [ ] Schedule two customers at the same point. Check each arrival independently. Let one contract expire.
- [ ] Return to the menu, load another save and reconnect. Check for stale choices, duplicate controls and repeated log errors.

## UI and multiplayer

- [ ] Reopen scheduling several times. Check the gap above and below the wheel stays even. Open the field beside the clock. Check that the reset button and named rows appear immediately. Scroll to both ends, then use Previous and Next. Pick a row on the last page and check that the field shows that exact name. Check duplicate names, long labels, clipping and cancel/back at different resolutions and UI scales. Try mouse, keyboard and controller. Opening or dismissing the list must never accept a deal.
- [ ] Check tutorial and fixed-location customers. If a point becomes unavailable before acceptance, the game should keep the original location.
- [ ] Host with the mod and join with and without it. Check that only the host sees the field. Compare destinations after a late join and a reconnect.
- [ ] Schedule different deals simultaneously, then race to accept the same offer. Compare the host’s contract, both players’ markers and the customer’s destination. Repeat with an unmodded host to check vanilla scheduling.
