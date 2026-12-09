using HarmonyLib;
using RedLoader;
using SkullStorage.Core;
using Sons.Crafting.Structures;
using Sons.Gameplay.GameSetup;
using Sons.Inventory;
using Sons.Save;
using Sons.Weapon;
using SonsSdk;
using SUI;
using UnityEngine;

namespace SkullStorage;

public sealed class Mod : SonsMod
{
    private static Mod? _instance;
    private bool _singlePlayer, _world, _ready, _hooks;
    private int _attempts, _warnings;
    private float _nextSetup;
    internal static bool RuntimeReady => _instance is { _world: true, _singlePlayer: true, _ready: true };

    protected override void OnInitializeMod()
    {
        _instance = this;
        HarmonyPatchAll = false;
        Config.Init();
        SdkEvents.BeforeLoadSave.Subscribe(BeforeLoadSave);
        SdkEvents.OnWorldExited.Subscribe(WorldExited);
        SdkEvents.OnAfterSpawn.Subscribe(() => { _attempts = 0; _nextSetup = 0; });
        SdkEvents.OnSonsSceneInitialized.Subscribe(scene => { if (scene == ESonsScene.Game) TrySetup(false); });
        GlobalEvents.OnUpdate.Subscribe(UpdateSetup);
    }

    protected override void OnSdkInitialized()
    {
        SettingsRegistry.CreateSettings(this, null, typeof(Config), false, null);
        try { SkullStorageManager.Initialize(); }
        catch (Exception ex) { Warn("Storage component registration: " + ex); }
    }

    private void BeforeLoadSave()
    {
        _singlePlayer = GameSetupManager.GetSaveGameType() == SaveGameType.SinglePlayer;
        if (!_singlePlayer) return;
        try { InstallHooks(); }
        catch (Exception ex) { Warn("Storage hook setup: " + ex); }
        KelvinSmallRocks.Begin();
        TrySetup(true);
    }

    protected override void OnGameStart()
    {
        _singlePlayer = GameSetupManager.GetSaveGameType() == SaveGameType.SinglePlayer;
        _world = true; _ready = false; _attempts = 0; _nextSetup = 0;
        if (_singlePlayer) TrySetup(true);
    }

    private void UpdateSetup()
    {
        KelvinSmallRocks.Update();
        if (!_world || !_singlePlayer || _ready || _attempts >= 30 || Time.unscaledTime < _nextSetup) return;
        _nextSetup = Time.unscaledTime + 1f; _attempts++;
        TrySetup(_attempts is 1 or 30);
    }

    private void TrySetup(bool report)
    {
        if (!_singlePlayer) return;
        try { _ready = SkullStorageManager.Ensure(); }
        catch (Exception ex) { if (report) Warn("Skull storage setup: " + ex); }
    }

    private void WorldExited()
    {
        _world = _singlePlayer = _ready = false; _attempts = 0; _nextSetup = 0;
        SkullStorageManager.WorldExited();
        KelvinSmallRocks.Reset();
    }

    private void InstallHooks()
    {
        if (_hooks) { KelvinSmallRockHooks.Install(HarmonyInstance); return; }
        Patch(typeof(ScrewStructureManager), nameof(ScrewStructureManager.OnBeforeLoad), nameof(Hooks.BeforeStructureLoad));
        Patch(typeof(BlueprintBookController), nameof(BlueprintBookController.Initialize), nameof(Hooks.BeforeBook));
        Patch(typeof(BlueprintBookController), nameof(BlueprintBookController.UpdatePageLocalization), postfix: nameof(Hooks.BookLabels));
        Patch(typeof(StructureStorage), nameof(StructureStorage.ValidateItemPlacement), nameof(Hooks.ValidateStorage));
        Patch(typeof(ItemInstanceManager), nameof(ItemInstanceManager.TryAddItems), nameof(Hooks.AddItems));
        Patch(typeof(ItemInstanceManager), nameof(ItemInstanceManager.TryAddItem), nameof(Hooks.AddInstance), arguments: new[] { typeof(ItemInstance), typeof(bool) });
        Patch(typeof(ItemInstanceManager), nameof(ItemInstanceManager.DeserializeItemsFromExternalData), postfix: nameof(Hooks.Deserialized));
        Patch(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.Sons_Ai_Vail_Inventory_IVailDropTarget_TryAddItem), nameof(Hooks.AiDeposit));
        Patch(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.GetNonUniqueCollectionValues), postfix: nameof(Hooks.SmallRockVisualCounts));
        Patch(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.RefreshItems), postfix: nameof(Hooks.SmallRockPositions), arguments: Type.EmptyTypes);
        Patch(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.Update), postfix: nameof(Hooks.SmallRockReadout));
        Patch(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.TryAddItem), postfix: nameof(Hooks.SmallRockContentsChanged), arguments: new[] { typeof(ItemInstance), typeof(int), typeof(int) });
        Patch(typeof(InWorldLayoutItemGroup), nameof(InWorldLayoutItemGroup.TryRemoveItem), postfix: nameof(Hooks.SmallRockContentsChanged), arguments: new[] { typeof(ItemInstance), typeof(int), typeof(int) });
        _hooks = true;
        KelvinSmallRockHooks.Install(HarmonyInstance);
    }

    private void Patch(Type type, string method, string? prefix = null, string? postfix = null, Type[]? arguments = null)
    {
        var target = AccessTools.Method(type, method, arguments) ?? throw new MissingMethodException(type.FullName, method);
        HarmonyInstance.Patch(target,
            prefix == null ? null : new HarmonyMethod(typeof(Hooks), prefix),
            postfix == null ? null : new HarmonyMethod(typeof(Hooks), postfix));
    }

    internal static void Info(string message) => RLog.Msg("[SkullStorage 0.4.4] " + message);
    internal static void Warn(string message) { if (_instance == null || _instance._warnings++ < 20) RLog.Warning("[SkullStorage] " + message); }

    private static class Hooks
    {
        public static void BeforeStructureLoad() => _instance?.TrySetup(true);
        public static void BeforeBook() => _instance?.TrySetup(true);
        public static void BookLabels(BlueprintBookController __instance)
        {
            try { StorageBookArt.Refresh(__instance); StorageBookLabels.Refresh(__instance); }
            catch (Exception ex) { Warn("Book caption: " + ex.Message); }
        }
        public static bool ValidateStorage(StructureStorage __instance, ItemInstance itemInstanceData, ref bool __result)
        {
            try
            {
                var holder = SkullStorageManager.HolderFor(__instance);
                if (holder == null)
                {
                    var small=SkullStorageManager.SmallHolderFor(__instance);
                    if(small==null)return true;
                    small.Apply();
                    if(itemInstanceData?._itemID==SmallRockRules.ItemId)return true;
                }
                else
                {
                    holder.Apply();
                    if(itemInstanceData?._itemID==StorageRules.Skull)return true;
                }
                __result = false; return false;
            }
            catch (Exception ex) { Warn("Storage validation: " + ex.Message); __result = false; return false; }
        }
        public static bool AddItems(ItemInstanceManager __instance, int itemId, int count, ref bool __result)
        {
            try { if (SkullStorageManager.AllowDeposit(__instance, itemId, count)) return true; }
            catch (Exception ex) { Warn("Storage deposit: " + ex.Message); }
            __result = false; return false;
        }
        public static bool AddInstance(ItemInstanceManager __instance, ItemInstance item, ref bool __result)
        {
            try { if (SkullStorageManager.AllowDeposit(__instance, item?._itemID ?? -1, 1)) return true; }
            catch (Exception ex) { Warn("Storage item deposit: " + ex.Message); }
            __result = false; return false;
        }
        public static void Deserialized(ItemInstanceManager __instance)
        {
            try { SkullStorageManager.HolderFor(__instance)?.Apply();
                SkullStorageManager.SmallHolderFor(__instance)?.Apply(); }
            catch (Exception ex) { Warn("Restoring storage configuration: " + ex.Message); }
        }
        public static void SmallRockVisualCounts(InWorldLayoutItemGroup __instance,ref int outCurrentVisualCount,ref int outFinalVisualCount)
        {
            try{SmallRockPileCounts.Apply(__instance,ref outCurrentVisualCount,ref outFinalVisualCount);}
            catch(Exception ex){Warn("Small-rock visible pile: "+ex.Message);}
        }
        public static void SmallRockPositions(InWorldLayoutItemGroup __instance)
        {
            try
            {
                var holder=SkullStorageManager.SmallHolderFor(__instance);
                holder?.RefreshPile(__instance,true);holder?.ApplyPlacement();
            }
            catch(Exception ex){Warn("Small-rock pose refresh: "+ex.Message);}
        }
        public static void SmallRockContentsChanged(InWorldLayoutItemGroup __instance)
        {
            if(__instance._itemId!=SmallRockRules.ItemId)return;
            try{SkullStorageManager.SmallHolderFor(__instance)?.RefreshPile(__instance,true);}
            catch(Exception ex){Warn("Small-rock pile transfer refresh: "+ex.Message);}
        }
        public static void SmallRockReadout(InWorldLayoutItemGroup __instance)
        {
            if(__instance._itemId!=SmallRockRules.ItemId)return;
            try
            {
                SkullStorageManager.SmallHolderFor(__instance)?.RefreshPile(__instance);
                SmallRockCountReadout.Refresh(__instance);
            }
            catch (Exception ex) { Warn("Small-rock count readout: " + ex.Message); }
        }
        public static bool AiDeposit(InWorldLayoutItemGroup __instance, int itemId, ref int itemCount, ref int __result)
        {
            try
            {
                var skull=SkullStorageManager.HolderFor(__instance);
                var small=SkullStorageManager.SmallHolderFor(__instance);
                if(skull==null&&small==null)return true;
                if(small!=null&&itemId==SmallRockRules.ItemId)
                {
                    small.Apply();
                    var storage=__instance._storage;
                    var manager=storage?._itemInstanceManager??storage?.GetComponent<ItemInstanceManager>();
                    if(manager!=null)
                    {
                        itemCount=SmallRockKelvinRules.DepositCount(itemId,itemCount,manager.GetItemCount(SmallRockRules.ItemId));
                        if(itemCount>0)return true;
                    }
                }
                else if(small==null&&itemId==StorageRules.Skull)return true;
            }
            catch (Exception ex) { Warn("AI holder deposit validation: " + ex.Message); }
            __result = 0; return false;
        }
    }
}
