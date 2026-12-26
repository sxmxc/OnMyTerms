using HarmonyLib;
using ScheduleOne.Economy;
using ScheduleOne.Messaging;
using ScheduleOne.Quests;
using ScheduleOne.UI.Phone.Messages;

namespace OnMyTerms;

internal static class Patches
{
    // Install the UI hook last. A missing dependency leaves vanilla scheduling active.
    internal static void Install(HarmonyLib.Harmony harmony)
    {
        void Hook(Type owner, string method, Type[] parameters, string? before, string? after, string? cleanup = null)
        {
            var target = AccessTools.Method(owner, method, parameters)
                ?? throw new MissingMethodException(owner.FullName, method);
            harmony.Patch(target,
                before == null ? null : new HarmonyMethod(typeof(Patches), before),
                after == null ? null : new HarmonyMethod(typeof(Patches), after),
                finalizer: cleanup == null ? null : new HarmonyMethod(typeof(Patches), cleanup));
        }
        Hook(typeof(DealWindowSelector), "SetIsOpen", new[] { typeof(bool) }, null, nameof(Closed));
        Hook(typeof(MSGConversation), "SetOpen", new[] { typeof(bool) }, null, nameof(Conversation));
        Hook(typeof(QuestManager), "ContractAccepted",
            new[] { typeof(Customer), typeof(ContractInfo), typeof(bool), typeof(string), typeof(Dealer) },
            nameof(Creating), nameof(Created), nameof(CreationFailed));
        Hook(typeof(Customer), "PlayerAcceptedContract", new[] { typeof(EDealWindow) }, nameof(Selecting), nameof(Selected), nameof(SelectionFailed));
        Hook(typeof(Customer), "ExpireOffer", Type.EmptyTypes, null, nameof(Expired));
        Hook(typeof(Customer), "AcceptContractClicked", Type.EmptyTypes, null, nameof(Opened));
    }

    private static void Opened(Customer __instance) => Deals.Open(__instance);
    private static void Closed(bool __0) { if (!__0) Deals.Close(); }
    private static void Conversation(MSGConversation __instance, bool __0)
    {
        if (!__0) Deals.Close(__instance);
    }
    private static void Selecting(Customer __instance, EDealWindow __0) => Deals.Select(__instance, __0);
    private static void Expired(Customer __instance) => Deals.Expired(__instance);
    private static void SelectionFailed(Exception? __exception)
    {
        if (__exception != null) Deals.Abort();
    }
    private static void CreationFailed(Exception? __exception)
    {
        if (__exception != null) Deals.Created(null);
    }
    private static void Selected() => Deals.RestoreMessage();
    private static void Creating(Customer __0, ContractInfo __1, Dealer __4) => Deals.Apply(__0, __1, __4);
    private static void Created(Contract __result) => Deals.Created(__result);
}
