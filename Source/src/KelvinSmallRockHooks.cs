using System.Reflection;
using HarmonyLib;
using SkullStorage.Core;
using Sons.Ai.Vail;
using Sons.Ai.Vail.Inventory;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Ai.Vail.StimuliQueries;
using UnityEngine;
using AiInventory = Sons.Ai.Vail.Inventory.InventoryManager;

namespace SkullStorage;

internal static class KelvinSmallRockHooks
{
    private sealed record Spec(Type Type, string Method, string? Prefix = null, string? Postfix = null,
        Type[]? Arguments = null, string? Finalizer = null);
    private static HarmonyLib.Harmony? _harmony;
    private static bool _workInstalled, _workFailed, _installingWork, _fallbackInstalled;
    internal static bool WorkInstalled => _workInstalled;
    private static readonly HashSet<string> WorkHooks = new(StringComparer.Ordinal) {
        nameof(RobbyItemQuery), nameof(HolderItemQuery), nameof(HoldersFound), nameof(ValidatePickup), nameof(CanPickup),
        nameof(BeforeWorldPickup), nameof(PickingUp), nameof(InventoryItemQuery),
        nameof(ActorCountQuery), nameof(ActorNeededQuery), nameof(ActorItemQuery),
        nameof(BeforeSearchQuery), nameof(SearchActorDistance), nameof(BeforeActorSearch), nameof(BeforeHolderRadius), nameof(BeforeClosestHolder)
    };
    private static bool Work(Spec spec) => WorkHooks.Contains(spec.Prefix ?? "") || WorkHooks.Contains(spec.Postfix ?? "");
    private static bool TypeFallback(Spec spec) => spec.Prefix is nameof(TypeId) or nameof(GroupId);

    internal static void Install(HarmonyLib.Harmony harmony)
    {
        if (KelvinSmallRocks.Installed) return;
        _harmony = harmony;
        Apply(Specs.Where(spec => !Work(spec) && !TypeFallback(spec)));
        KelvinSmallRocks.SetInstalled();
    }
    internal static void InstallWork()
    {
        if (_workInstalled || _workFailed || _installingWork || _harmony == null) return;
        _installingWork = true;
        try { Apply(Specs.Where(Work)); _workInstalled = true; Mod.Info("KELVIN HOOKS: gathering hooks activated for the first Small Rock task."); }
        catch (Exception ex) { _workFailed = true; KelvinSmallRocks.Report("gathering hook activation", ex); }
        finally { _installingWork = false; }
    }
    internal static void InstallTypeFallback()
    {
        if (_fallbackInstalled || _harmony == null) return;
        Apply(Specs.Where(TypeFallback)); _fallbackInstalled = true;
        Mod.Info("KELVIN TYPE: compatibility lookup hooks required; native lookup probe did not match.");
    }
    internal static void UninstallWork()
    {
        if (_workInstalled && _harmony != null)
            foreach (var spec in Specs.Where(Work))
            {
                var target = AccessTools.Method(spec.Type, spec.Method, spec.Arguments);
                if (target == null) continue;
                foreach (var name in new[] { spec.Prefix, spec.Postfix, spec.Finalizer })
                    if (PatchMethod(name) is { } patch) _harmony.Unpatch(target, patch);
            }
        _workInstalled = _workFailed = _installingWork = false;
    }
    private static readonly Spec[] Specs = {
            new(typeof(Robby), nameof(Robby.Start), Postfix: nameof(PrepareOrders)),
            new(typeof(Robby), nameof(Robby.BuildTactipadUI), Prefix: nameof(PrepareOrders)),
            new(typeof(Robby), nameof(Robby.RestoreSavedOrders), Prefix: nameof(PrepareOrders)),
            new(typeof(Robby), nameof(Robby.PreShowCarousel), Postfix: nameof(DropOptions)),
            new(typeof(Robby), nameof(Robby.RunOrder), Prefix: nameof(BeforeOrder), Finalizer: nameof(AfterOrder)),
            new(typeof(Robby), nameof(Robby.GetItemNeededCount), Prefix: nameof(RobbyItemQuery)),
            new(typeof(Robby), nameof(Robby.FindValidHolders), Prefix: nameof(HolderItemQuery), Postfix: nameof(HoldersFound), Finalizer: nameof(AfterSearch)),
            new(typeof(StimuliQueryTargetMonoBehaviour), nameof(StimuliQueryTargetMonoBehaviour.Evaluate), Prefix: nameof(BeforeSearchQuery), Finalizer: nameof(AfterSearch)),
            new(typeof(VailActor), nameof(VailActor.GetNearDistance), Postfix: nameof(SearchActorDistance)),
            new(typeof(VailActor), nameof(VailActor.GetFarDistance), Postfix: nameof(SearchActorDistance)),
            new(typeof(VailActor), nameof(VailActor.IsStimuliInRange), Prefix: nameof(BeforeActorSearch), Finalizer: nameof(AfterSearch)),
            new(typeof(VailActor), nameof(VailActor.GetClosestValidStimuliInRange), Prefix: nameof(BeforeActorSearch), Finalizer: nameof(AfterSearch)),
            new(typeof(Stimuli), nameof(Stimuli.GetStimuliInRadius), Prefix: nameof(BeforeHolderRadius), Finalizer: nameof(AfterSearch),
                Arguments: new[] { typeof(Vector3), typeof(float), typeof(Il2CppSystem.Collections.Generic.List<Il2CppSystem.Type>) }),
            new(typeof(Stimuli), nameof(Stimuli.GetStimuliInRadius), Prefix: nameof(BeforeHolderRadius), Finalizer: nameof(AfterSearch),
                Arguments: new[] { typeof(Il2CppSystem.Collections.Generic.List<MonoBehaviourStimuli>), typeof(Il2CppSystem.Collections.Generic.List<MonoBehaviourStimuli>), typeof(Vector3), typeof(float) }),
            new(typeof(Stimuli), nameof(Stimuli.GetClosestStimuli), Prefix: nameof(BeforeClosestHolder), Finalizer: nameof(AfterSearch),
                Arguments: new[] { typeof(Vector3), typeof(float), typeof(Il2CppSystem.Type) }),
            new(typeof(PickupStimuli), nameof(PickupStimuli.Validate), Prefix: nameof(ValidatePickup), Postfix: nameof(ValidatedPickup), Arguments: new[] { typeof(VailActor) }),
            new(typeof(AiInventory), nameof(AiInventory.CanPickup), Prefix: nameof(CanPickup)),
            new(typeof(AiInventory), nameof(AiInventory.Pickup), Prefix: nameof(BeforeWorldPickup),
                Arguments: new[] { typeof(VailPickup) }, Finalizer: nameof(AfterWorldPickup)),
            new(typeof(AiInventory), nameof(AiInventory.Pickup), Prefix: nameof(PickingUp), Postfix: nameof(PickedUp),
                Arguments: new[] { typeof(string), typeof(Vector3), typeof(Quaternion), typeof(VailPickup) }),
            new(typeof(AiInventory), nameof(AiInventory.SetInitialCarry), Prefix: nameof(BeforeRestoreCarry), Finalizer: nameof(AfterRestoreCarry)),
            new(typeof(AiInventory), nameof(AiInventory.GetCount), Prefix: nameof(InventoryItemQuery)),
            new(typeof(AiInventory), nameof(AiInventory.IsHolding), Prefix: nameof(InventoryItemQuery)),
            new(typeof(AiInventory), nameof(AiInventory.IsFull), Prefix: nameof(InventoryItemQuery)),
            new(typeof(AiInventory), nameof(AiInventory.ShowAttachedPickup), Prefix: nameof(InventoryItemQuery)),
            new(typeof(VailActor), nameof(VailActor.GetInventoryCount), Prefix: nameof(ActorCountQuery)),
            new(typeof(VailActor), nameof(VailActor.GetNeededCount), Prefix: nameof(ActorNeededQuery)),
            new(typeof(VailActor), nameof(VailActor.PickupItem), Prefix: nameof(ActorItemQuery)),
            new(typeof(VailActor), nameof(VailActor.ShowPickupItem), Prefix: nameof(ActorItemQuery)),
            new(typeof(AiInventory), nameof(AiInventory.SetCarryParam), Prefix: nameof(CarryType)),
            new(typeof(VailPickupManager), nameof(VailPickupManager.VailItemToItemId), Prefix: nameof(ItemId)),
            new(typeof(VailPickupManager), nameof(VailPickupManager.ItemIdToVailItem), Prefix: nameof(ItemType)),
            new(typeof(VailPickupManager), nameof(VailPickupManager.GetTypeInfo), Prefix: nameof(PrepareTypeInfo)),
            new(typeof(VailPickupManager), nameof(VailPickupManager.GetMaxHeld), Prefix: nameof(MaxHeld)),
            new(typeof(VailPickupManager), nameof(VailPickupManager.ShouldDropHeldItem), Prefix: nameof(ShouldDrop)),
            new(typeof(InventoryTypeList), nameof(InventoryTypeList.GetTypeId), Prefix: nameof(TypeId)),
            new(typeof(InventoryTypeList), nameof(InventoryTypeList.GetGroupId), Prefix: nameof(GroupId)),
            new(typeof(InventoryTypeList), nameof(InventoryTypeList.TypeIdToString), Prefix: nameof(TypeName)),
            new(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.Sons_Ai_Vail_Inventory_IVailDropTarget_GetItemType), Prefix: nameof(HolderType)),
            new(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.Sons_Ai_Vail_Inventory_IVailDropTarget_TryAddItem), Prefix: nameof(HolderDeposit), Postfix: nameof(Deposited)),
            new(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.Sons_Ai_Vail_Inventory_IVailDropTarget_ItemNeededCount), Prefix: nameof(HolderNeeded)),
            new(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.Sons_Ai_Vail_Inventory_IVailDropTarget_IsFull), Prefix: nameof(HolderFull)),
            new(typeof(PickUp), nameof(PickUp.OnEnable), Postfix: nameof(PickupEnabled), Arguments: Type.EmptyTypes),
            new(typeof(PickUp), nameof(PickUp.SetItemInstance), Postfix: nameof(PickupEnabled), Arguments: new[] { typeof(ItemInstance), typeof(bool) })
        };
    private static void Apply(IEnumerable<Spec> specs)
    {
        var harmony = _harmony ?? throw new InvalidOperationException("Kelvin hook owner is not ready.");
        var resolved = specs.Select(spec => (
            Target: AccessTools.Method(spec.Type, spec.Method, spec.Arguments) ?? throw new MissingMethodException(spec.Type.FullName, spec.Method),
            Prefix: PatchMethod(spec.Prefix), Postfix: PatchMethod(spec.Postfix), Finalizer: PatchMethod(spec.Finalizer))).ToArray();
        var applied = new List<(MethodInfo Target, MethodInfo? Prefix, MethodInfo? Postfix, MethodInfo? Finalizer)>();
        try
        {
            foreach (var spec in resolved)
            {
                applied.Add(spec);
                harmony.Patch(spec.Target, spec.Prefix == null ? null : new HarmonyMethod(spec.Prefix),
                    spec.Postfix == null ? null : new HarmonyMethod(spec.Postfix),
                    finalizer: spec.Finalizer == null ? null : new HarmonyMethod(spec.Finalizer));
            }
        }
        catch
        {
            foreach (var spec in applied)
                foreach (var patch in new[] { spec.Prefix, spec.Postfix, spec.Finalizer })
                    if (patch != null) harmony.Unpatch(spec.Target, patch);
            throw;
        }
    }

    private static MethodInfo? PatchMethod(string? name) => name == null ? null :
        AccessTools.Method(typeof(KelvinSmallRockHooks), name) ?? throw new MissingMethodException(typeof(KelvinSmallRockHooks).FullName, name);

    public static void PrepareOrders(Robby __instance) => KelvinSmallRocks.EnsureOrders(__instance);
    public static void DropOptions(Robby __instance, int carouselId)
    {
        try { KelvinSmallRocks.ShowDropOptions(__instance, carouselId); }
        catch (Exception ex) { KelvinSmallRocks.Report("notebook options", ex); }
    }
    public static void BeforeOrder(Robby __instance, Robby.RobbyOrder order, out KelvinSmallRocks.OrderScope? __state)
    {
        if(KelvinSmallRocks.Enabled)KelvinSmallRocks.EnsureOrders(__instance);
        __state = KelvinSmallRocks.Enabled ? new KelvinSmallRocks.OrderScope(__instance, order) : null;
    }
    public static Exception? AfterOrder(KelvinSmallRocks.OrderScope? __state, Exception? __exception)
    { __state?.Dispose(); return __exception; }
    public static void RobbyItemQuery(Robby __instance, ref string itemType)
    { if (KelvinSmallRocks.Enabled) itemType = SmallRockKelvinRules.ForOrder(itemType, KelvinSmallRocks.RockType, KelvinSmallRocks.IsSmallTask(__instance)); }
    public static void HolderItemQuery(Robby __instance, ref string vailItemType, bool logSled,
        out KelvinSmallRockSearch.SearchScope? __state)
    {
        if (KelvinSmallRocks.Enabled) vailItemType = SmallRockKelvinRules.ForOrder(vailItemType, KelvinSmallRocks.RockType, KelvinSmallRocks.IsSmallTask(__instance));
        __state = KelvinSmallRockSearch.BeginHolders(__instance, vailItemType, logSled);
    }
    public static void BeforeSearchQuery(StimuliQueryTargetMonoBehaviour __instance, VailActor actor,
        ref float maxDistance, out KelvinSmallRockSearch.SearchScope? __state) =>
        __state = KelvinSmallRockSearch.BeginQuery(__instance, actor, ref maxDistance);

    public static void SearchActorDistance(VailActor __instance, ref float __result) =>
        KelvinSmallRockSearch.ActorDistance(__instance, ref __result);

    public static void BeforeActorSearch(VailActor __instance, Il2CppSystem.Type stimuliType,
        ref float maxDistance, out KelvinSmallRockSearch.SearchScope? __state) =>
        __state = KelvinSmallRockSearch.BeginActorSearch(__instance, stimuliType, ref maxDistance);

    public static void BeforeHolderRadius(ref float radius, out KelvinSmallRockSearch.SearchScope? __state) =>
        __state = KelvinSmallRockSearch.BeginHolderRadius(ref radius);

    public static void BeforeClosestHolder(ref float maxRadius, out KelvinSmallRockSearch.SearchScope? __state) =>
        __state = KelvinSmallRockSearch.BeginHolderRadius(ref maxRadius);

    public static Exception? AfterSearch(KelvinSmallRockSearch.SearchScope? __state, Exception? __exception)
    {
        __state?.Dispose();
        return __exception;
    }
    public static void HoldersFound(Robby __instance, bool __result)
    {
        try { KelvinSmallRocks.HolderSearch(__instance, __result); }
        catch (Exception ex) { KelvinSmallRocks.Report("holder diagnostic", ex); }
    }
    public static bool ValidatePickup(PickupStimuli __instance, VailActor vailActor, ref bool __result)
    {
        if (!KelvinSmallRocks.Enabled) return true;
        try
        {
            if (!KelvinSmallRocks.IsSmallTask(vailActor))
            {
                if (!KelvinSmallRocks.OwnsStimulus(__instance)) return true;
                __result = false;
                return false;
            }
            if (KelvinSmallRocks.AllowPickup(vailActor, __instance.GetPickupTarget()) == false)
            { __result = false; return false; }
        }
        catch (Exception ex) { KelvinSmallRocks.Report("pickup validation", ex); }
        return true;
    }
    public static bool CanPickup(AiInventory __instance, VailPickup item, ref bool __result)
    {
        if (!KelvinSmallRocks.Enabled) return true;
        try
        {
            if (KelvinSmallRocks.AllowPickup(__instance, item) == false) { __result = false; return false; }
        }
        catch (Exception ex) { KelvinSmallRocks.Report("inventory pickup validation", ex); }
        return true;
    }
    public static void ValidatedPickup(PickupStimuli __instance, VailActor vailActor, bool __result)
    {
        try { KelvinSmallRocks.ValidateResult(__instance, vailActor, __result); }
        catch (Exception ex) { KelvinSmallRocks.Report("pickup result diagnostic", ex); }
    }
    public static void PickedUp(AiInventory __instance, string itemType, VailPickup worldItem)
    {
        try { KelvinSmallRocks.PickupResult(__instance, itemType); }
        catch (Exception ex) { KelvinSmallRocks.Report("carried-item diagnostic", ex); }
    }
    public static void Deposited(InWorldLayoutItemGroup __instance, int itemId, int __result)
    {
        try { KelvinSmallRocks.DepositResult(__instance, itemId, __result); }
        catch (Exception ex) { KelvinSmallRocks.Report("holder deposit diagnostic", ex); }
    }
    public static bool PickingUp(AiInventory __instance, ref string itemType, VailPickup worldItem)
    {
        if (!KelvinSmallRocks.Enabled) return true;
        try
        {
            if (KelvinSmallRocks.ConfirmPickup(__instance, worldItem) == false) return false;
            if (worldItem is not null && KelvinSmallRocks.Gathering(__instance, worldItem))
            {
                itemType = SmallRockKelvinRules.ItemType;
                return true;
            }
            if (KelvinSmallRocks.IsSmallTask(__instance) &&
                (itemType == KelvinSmallRocks.RockType || itemType == SmallRockKelvinRules.ItemType))
            {
                if (worldItem == null || !worldItem)
                {
                    if (!KelvinSmallRocks.Gathering(__instance) &&
                        !(itemType == SmallRockKelvinRules.ItemType && KelvinSmallRocks.Restoring(__instance))) return false;
                    itemType = SmallRockKelvinRules.ItemType; return true;
                }
                if (worldItem._itemType != SmallRockKelvinRules.ItemType) return false;
                itemType = SmallRockKelvinRules.ItemType;
            }
        }
        catch (Exception ex) { KelvinSmallRocks.Report("gathering Small Rock", ex); return false; }
        return true;
    }
    public static bool BeforeWorldPickup(AiInventory __instance, VailPickup worldItem, out KelvinSmallRocks.GatherScope? __state)
    {
        __state = null;
        if (!KelvinSmallRocks.Enabled) return true;
        try
        {
            if (KelvinSmallRocks.ConfirmPickup(__instance, worldItem) == false) return false;
            if (KelvinSmallRocks.IsSmallTask(__instance) && worldItem != null &&
                (worldItem._itemType == SmallRockKelvinRules.ItemType || worldItem._itemType == KelvinSmallRocks.RockType))
            {
                if (worldItem == null || !worldItem || worldItem._itemType != SmallRockKelvinRules.ItemType) return false;
                __state = new KelvinSmallRocks.GatherScope(__instance, worldItem);
            }
        }
        catch (Exception ex) { KelvinSmallRocks.Report("world pickup", ex); return false; }
        return true;
    }
    public static Exception? AfterWorldPickup(VailPickup worldItem, KelvinSmallRocks.GatherScope? __state, Exception? __exception)
    { __state?.Dispose(); return __exception; }
    public static void BeforeRestoreCarry(AiInventory __instance, string itemName, out KelvinSmallRocks.RestoreScope? __state)
    {
        __state = null;
        if (!KelvinSmallRocks.Enabled || itemName != SmallRockKelvinRules.ItemType) return;
        KelvinSmallRockHooks.InstallWork(); KelvinSmallRocks.ConfigureCarryAliases(__instance);
        __state = new KelvinSmallRocks.RestoreScope(__instance);
    }
    public static Exception? AfterRestoreCarry(KelvinSmallRocks.RestoreScope? __state, Exception? __exception)
    { __state?.Dispose(); return __exception; }
    public static void InventoryItemQuery(AiInventory __instance, ref string itemType)
    { if (KelvinSmallRocks.Enabled && itemType == KelvinSmallRocks.RockType && KelvinSmallRocks.IsSmallTask(__instance)) itemType = SmallRockKelvinRules.ItemType; }
    public static void ActorCountQuery(VailActor __instance, ref string itemNameId)
    { if (KelvinSmallRocks.Enabled) itemNameId = SmallRockKelvinRules.ForOrder(itemNameId, KelvinSmallRocks.RockType, KelvinSmallRocks.IsSmallTask(__instance)); }
    public static void ActorNeededQuery(VailActor __instance, ref string itemName)
    { if (KelvinSmallRocks.Enabled) itemName = SmallRockKelvinRules.ForOrder(itemName, KelvinSmallRocks.RockType, KelvinSmallRocks.IsSmallTask(__instance)); }
    public static void ActorItemQuery(VailActor __instance, ref string itemType)
    { if (KelvinSmallRocks.Enabled) itemType = SmallRockKelvinRules.ForOrder(itemType, KelvinSmallRocks.RockType, KelvinSmallRocks.IsSmallTask(__instance)); }
    public static void CarryParent(ref string itemName)
    { if (KelvinSmallRocks.Enabled) itemName = SmallRockKelvinRules.ForCarryAnimation(itemName, KelvinSmallRocks.RockType); }
    public static void CarryType(ref string itemType)
    { if (KelvinSmallRocks.Enabled) itemType = SmallRockKelvinRules.ForCarryAnimation(itemType, KelvinSmallRocks.RockType); }
    public static bool ItemId(string vailItemName, ref int __result)
    {
        if (!KelvinSmallRocks.Enabled || vailItemName != SmallRockKelvinRules.ItemType) return true;
        __result = SmallRockRules.ItemId; return false;
    }
    public static bool ItemType(int itemId, ref string __result)
    {
        if (!KelvinSmallRocks.Enabled || itemId != SmallRockRules.ItemId) return true;
        __result = SmallRockKelvinRules.ItemType; return false;
    }
    public static bool MaxHeld(string itemType, ref int __result)
    {
        if (!KelvinSmallRocks.Enabled || itemType != SmallRockKelvinRules.ItemType) return true;
        KelvinSmallRocks.PreparePickupManager();
        __result = KelvinSmallRocks.MaxHeld; return false;
    }
    public static void PrepareTypeInfo(string itemType)
    { if (KelvinSmallRocks.Enabled && itemType == SmallRockKelvinRules.ItemType) KelvinSmallRocks.PreparePickupManager(); }
    public static bool ShouldDrop(string itemType, ref bool __result)
    {
        if (!KelvinSmallRocks.Enabled || itemType != SmallRockKelvinRules.ItemType) return true;
        __result = VailPickupManager.ShouldDropHeldItem(KelvinSmallRocks.RockType); return false;
    }
    public static bool TypeId(string itemType, ref int __result)
    {
        if (!KelvinSmallRocks.Enabled || KelvinSmallRocks.TypeId < 0 || itemType != SmallRockKelvinRules.ItemType) return true;
        __result = KelvinSmallRocks.TypeId; return false;
    }
    public static bool GroupId(string itemType, ref int __result)
    {
        if (!KelvinSmallRocks.Enabled || KelvinSmallRocks.TypeId < 0 || itemType != SmallRockKelvinRules.ItemType) return true;
        __result = KelvinSmallRocks.GroupId; return false;
    }
    public static bool TypeName(int typeId, ref string __result)
    {
        if (!KelvinSmallRocks.Enabled || KelvinSmallRocks.TypeId < 0 || !KelvinSmallRocks.IsSmallTypeId(typeId)) return true;
        __result = SmallRockKelvinRules.ItemType; return false;
    }
    public static bool HolderType(InWorldLayoutItemGroup __instance, ref string __result)
    {
        if (!KelvinSmallRocks.IsSmallHolder(__instance)) return true;
        __result = SmallRockKelvinRules.ItemType; return false;
    }
    public static bool HolderDeposit(InWorldLayoutItemGroup __instance, int itemId, ref int __result)
    {
        if (!KelvinSmallRocks.IsSmallHolder(__instance) || itemId == SmallRockRules.ItemId) return true;
        __result = 0; return false;
    }
    public static bool HolderNeeded(InWorldLayoutItemGroup __instance,ref int __result)
    {
        if(!KelvinSmallRocks.IsSmallHolder(__instance))return true;
        __result=KelvinSmallRocks.HolderSpace(__instance);return false;
    }
    public static bool HolderFull(InWorldLayoutItemGroup __instance,ref bool __result)
    {
        if(!KelvinSmallRocks.IsSmallHolder(__instance))return true;
        __result=KelvinSmallRocks.HolderSpace(__instance)<=0;return false;
    }
    public static void PickupEnabled(PickUp __instance)
    {
        if (!KelvinSmallRocks.Enabled) return;
        try { KelvinSmallRocks.TrackPickup(__instance); }
        catch(Exception ex){KelvinSmallRocks.Report("small-rock source registration",ex);}
    }
}
