using FishNet;
using ScheduleOne.DevUtilities;
using ScheduleOne.Economy;
using ScheduleOne.Messaging;
using ScheduleOne.Quests;
using ScheduleOne.UI.Phone.Messages;

namespace OnMyTerms;

internal sealed class Deals
{
    private static Deals? open, submitted, message, creating;
    private readonly Customer customer;
    private readonly ContractInfo offer;
    private readonly MSGConversation conversation;
    private readonly string original;
    private readonly DealWindowSelector window;
    private readonly LocationField field = new();
    private string? choice;
    private EDealWindow time;

    private Deals(Customer owner, DealWindowSelector selector)
    {
        customer = owner;
        offer = owner.OfferedContractInfo;
        conversation = owner.NPC.MSGConversation;
        original = offer.DeliveryLocationGUID;
        window = selector;
    }

    private bool Matches(Customer owner, ContractInfo info) =>
        customer != null && customer == owner && customer.CurrentContract == null &&
        offer == info && customer.OfferedContractInfo == offer && offer.DeliveryLocationGUID == (message == this ? choice : original) &&
        customer.NPC != null && customer.NPC.MSGConversation == conversation &&
        customer.GetComponent<OverrideCustomerDealLocation>() == null && InstanceFinder.IsServer;

    internal static void Open(Customer owner)
    {
        Close();
        try
        {
            if (!InstanceFinder.IsServer)
            {
                Core.Warn("Remote clients use customer locations. The acceptance RPC has no location field.");
                return;
            }
            if (GameManager.IS_TUTORIAL || owner == null || owner.NPC == null || owner.OfferedContractInfo == null) return;
            if (submitted is not null && submitted.customer == owner) submitted = null;
            var app = PlayerSingleton<MessagesApp>.Instance;
            var selector = app.DealWindowSelector;
            if (selector == null || !selector.IsOpen || app.currentConversation == null ||
                app.currentConversation != owner.NPC.MSGConversation) return;
            var deal = new Deals(owner, selector);
            if (!deal.Matches(owner, deal.offer)) return;
            var options = Locations.Discover();
            Core.Trace($"Scheduling {owner.NPC.ID}, offer {deal.offer.GetHashCode()}, original {deal.original}, {options.Count} locations");
            if (options.Count == 0 || Locations.Resolve(deal.original) == null)
            {
                Core.Warn("No usable meeting locations or missing customer location.");
                return;
            }
            open = deal;
            deal.field.Show(selector, options, deal.original, id =>
            {
                if (open != deal) return;
                deal.choice = id;
                Core.Trace($"Selected {id ?? deal.original}");
            });
        }
        catch (Exception error) { Core.Warn("Could not open location selector", error); Close(); }
    }

    internal static void Close(MSGConversation? conversation = null)
    {
        try
        {
            if (open is null || (conversation != null && open.conversation != conversation)) return;
            var old = open;
            open = null;
            old.field.Dispose();
            Core.Trace("Closed scheduling session.");
        }
        catch (Exception error) { Core.Warn("Selector cleanup failed", error); }
    }

    internal static void Select(Customer owner, EDealWindow selected)
    {
        var deal = open;
        Close();
        submitted = null;
        try
        {
            if (deal is null || deal.choice == null || deal.window == null || !deal.window.IsOpen ||
                !owner.IsClientInitialized || !deal.conversation.IsOpen || !deal.Matches(owner, owner.OfferedContractInfo)) return;
            if (Locations.Resolve(deal.choice) == null) { Core.Warn("Meeting point unavailable. Using customer's choice."); return; }

            // The localized confirmation captures the GUID before FishNet queues acceptance.
            message = deal;
            deal.offer.DeliveryLocationGUID = deal.choice;
            deal.time = selected;
            submitted = deal;
            Core.Trace($"Submitted {deal.choice} for {selected}");
        }
        catch (Exception error) { RestoreMessage(); Core.Warn("Could not select meeting point", error); }
    }

    internal static void RestoreMessage()
    {
        var deal = message;
        message = null;
        try
        {
            if (deal is not null && deal.offer.DeliveryLocationGUID == deal.choice)
                deal.offer.DeliveryLocationGUID = deal.original;
        }
        catch (Exception error) { Core.Warn("Could not restore reaction location", error); }
    }

    internal static void Apply(Customer owner, ContractInfo info, Dealer dealer)
    {
        var deal = submitted;
        try
        {
            if (deal is null || deal.customer != owner) return;
            submitted = null;
            if (dealer != null || !deal.Matches(owner, info)) return;
            var times = DealWindowInfo.GetWindowInfo(deal.time);
            if (info.DeliveryWindow.WindowStartTime != times.StartTime || info.DeliveryWindow.WindowEndTime != times.EndTime ||
                Locations.Resolve(deal.choice!) == null) { Core.Warn("Deal changed before acceptance. Keeping native location."); return; }
            creating = deal;
            info.DeliveryLocationGUID = deal.choice;
        }
        catch (Exception error) { Core.Warn("Could not apply location", error); }
    }

    internal static void Created(Contract? result)
    {
        var deal = creating;
        creating = null;
        try
        {
            if (deal is null) return;
            // Local creation and observer serialization have both consumed the GUID.
            deal.offer.DeliveryLocationGUID = deal.original;
            if (result != null) Core.Trace($"Created contract at {result.DeliveryLocation.StaticGUID}");
        }
        catch (Exception error) { Core.Warn("Could not finish location selection", error); }
    }

    internal static void Expired(Customer owner)
    {
        if (open is not null && open.customer == owner) Close();
        if (submitted is not null && submitted.customer == owner) submitted = null;
    }

    internal static void Abort()
    {
        RestoreMessage();
        submitted = null;
    }

    internal static void Reset()
    {
        Close();
        Abort();
        Created(null);
    }
}

