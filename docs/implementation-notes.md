# How scheduling works

Schedule I 0.4.8f10 reads `DeliveryLocationGUID` twice. First, `ContractInfo.ApplyConfirmationMessageReplacements` copies it into the localized reply. Later, the server reads it to create the contract. Changing the GUID only at contract creation leaves the original location in the text message.

## Follow one deal

| When | What On My Terms does |
| --- | --- |
| `Customer.AcceptContractClicked()` returns | [Deals.Open](../Deals.cs) checks the conversation and pending `OfferedContractInfo`. Both incoming requests and accepted counteroffers reach this hook. |
| The player browses | [LocationField](../LocationField.cs) stores the choice on the open session. The offer stays untouched. |
| `Customer.PlayerAcceptedContract(EDealWindow)` runs | `Deals.Select` checks the offer again and sets the chosen GUID for the reply. The postfix restores the original GUID. |
| `QuestManager.ContractAccepted(Customer, ContractInfo, bool, string, Dealer)` runs | `Deals.Apply` consumes a matching submission once. It swaps the GUID while the game creates the contract and sends it to peers. `Deals.Created` restores the original offer field. |

[Patch registration](../Patches.cs) installs the opening hook last. The game owns the accepted contract, NPC route, quest markers and save data.

## Why the host chooses

`Customer.SendContractAccepted` sends a time window and a tracking flag. The server looks up the offer on its own customer object. A remote player’s location choice would never arrive.

The time wheel invokes its callback before closing. The server may process the request later, so closing the field must preserve a submitted choice. Two players accepting the same offer for the same window are indistinguishable at the contract hook. Test that race after networking changes.

## After a game update

- **Missing field** — Check the shared parent of `CurrentTimeLabel` and `MorningButton`. The 0.4.8f10 panel measures 540 × 740. The field sits beside the clock. The dial moves down 26 units while scheduling and returns to its original position on close. The open list covers the wheel with a reset button, six reusable rows and a page indicator.
- **Missing point** — [Locations](../Locations.cs) reads S1API’s customer location registry. Check the localized name, GUID registration, active object, stand point and teleport point. Region and occupancy guide the game’s initial pick.
- **Wrong destination** — Enable `DebugLogs` under `OnMyTerms` in MelonPreferences. Compare the original, submitted and created GUIDs in `MelonLoader/Latest.log`. If the created GUID is right, check the location’s stand point and the native route.
