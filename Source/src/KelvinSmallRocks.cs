using HarmonyLib;
using SkullStorage.Core;
using Sons.Ai.Vail;
using Sons.Ai.Vail.Inventory;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;
using Sons.Gameplay.GameSetup;
using Sons.Gui;
using Sons.Inventory;
using Sons.Items.Core;
using Sons.Save;
using SonsSdk;
using UnityEngine;
using Object = UnityEngine.Object;
using AiInventory = Sons.Ai.Vail.Inventory.InventoryManager;

namespace SkullStorage;

internal static class KelvinSmallRocks
{
    private sealed record Orders(Robby Robby, RobbyOrderData Data, Robby.RobbyGetOrder SmallOrder, int Index);
    private static readonly Dictionary<IntPtr, Orders> Actors = new();
    private static readonly List<RobbyOrderData> OwnedOrderData = new();
    private static readonly KelvinOwnerTasks OwnerTasks = new();
    private static KelvinSmallRockDiscovery _discovery=new();
    private static readonly HashSet<(int Item, bool SmallTask, bool Stored, bool Allowed)> DecisionProfiles = new();
    private static readonly KelvinRockSources Sources = new();
    private static readonly List<Vector3> SearchCenters = new();
    private static readonly HashSet<(IntPtr Source, bool Valid)> ValidationReports = new();
    private static bool _installed, _session;
    private static int _typeId = -1, _groupId, _maxHeld = 1, _errors, _decisions, _searches;
    private static string _rockType = "";
    private static VailPickupManager.TypeInfo? _pickupInfo;
    private static GameObject? _heldTemplates, _heldPrefab, _droppedPrefab;
    private static float _nextSetup;
    private static IntPtr _configuredManager;
    private static bool _idsReady, _preparing, _registeringIds, _stimuliEnabled;
    private static float _nextTaskRefresh;
    private static float _fpsStart;
    private static int _fpsFrames, _fpsReports;
    private static float _nextWorkReport;
    private static int _workReports, _pickupReports, _depositReports;
    [ThreadStatic] private static Robby? _startingSmallOrder;
    [ThreadStatic] private static AiInventory? _restoringInventory;
    [ThreadStatic] private static AiInventory? _gatheringInventory;
    [ThreadStatic] private static IntPtr _gatheringTarget;
    internal static bool Enabled => _installed && _session;
    internal static bool Installed => _installed;
    internal static int TypeId => _typeId;
    internal static int GroupId => _groupId;
    internal static int MaxHeld => _maxHeld;
    internal static string RockType => _rockType;

    internal static void SetInstalled() => _installed = true;
    internal static void Begin()
    {
        Reset(); _session = GameSetupManager.GetSaveGameType() == SaveGameType.SinglePlayer;
        if (!_session) return;
        try { EnsureTypeIds(); PreparePickupManager(); }
        catch (Exception ex) { Report("AI item type registration", ex); }
    }

    internal static void Reset()
    {
        _session = false; _startingSmallOrder = null; _restoringInventory = null; _gatheringInventory = null; _gatheringTarget = IntPtr.Zero;
        KelvinSmallRockHooks.UninstallWork();
        Sources.Clear(); SearchCenters.Clear();
        foreach (var data in OwnedOrderData) if(data!=null&&data) Object.Destroy(data);
        OwnedOrderData.Clear();
        Actors.Clear();OwnerTasks.Clear();_discovery=new();DecisionProfiles.Clear();
        ValidationReports.Clear();
        _configuredManager = IntPtr.Zero; _idsReady = _preparing = _registeringIds = _stimuliEnabled = false;
        _nextSetup = _nextTaskRefresh = _fpsStart = 0; _fpsFrames = _fpsReports = 0; _errors = _decisions = _searches = 0;
        _nextWorkReport = 0; _workReports = _pickupReports = _depositReports = 0;
        // The global type table and our inactive held template outlive a world.
    }

    internal static void Update()
    {
        try { UpdateWorld(); }
        catch (Exception ex) { Report("deferred world update", ex); }
    }
    private static void UpdateWorld()
    {
        if (!Enabled || !Mod.RuntimeReady) return;
        if (_fpsReports < 3)
        {
            var now = Time.realtimeSinceStartup;
            if (_fpsStart == 0) _fpsStart = now;
            _fpsFrames++;
            var elapsed = now - _fpsStart;
            if (elapsed >= 5f)
            {
                Mod.Info($"PERFORMANCE: averageFPS={_fpsFrames / elapsed:F1}, kelvinGatherHooks={KelvinSmallRockHooks.WorkInstalled}, activeSmallOrder={_stimuliEnabled}, trackedSmallPickups={Sources.Count}.");
                _fpsStart = now; _fpsFrames = 0; _fpsReports++;
            }
        }
        if (Time.unscaledTime >= _nextSetup)
        {
            _nextSetup = Time.unscaledTime + 2f;
            PreparePickupManager();
            foreach (var entry in Actors.Values) if (entry.Robby != null && entry.Robby) RegisterOwner(entry.Robby);
        }
        if (Time.unscaledTime >= _nextTaskRefresh)
        {
            _nextTaskRefresh = Time.unscaledTime + .25f;
            SearchCenters.Clear();
            foreach (var owner in OwnerTasks.Owners)
            {
                var smallOrder = Actors.TryGetValue(owner, out var entry) && IsLive(entry.Robby) &&
                    IsSmallOrder(entry.Robby._activeOrder?._order);
                OwnerTasks.SetOrder(owner, smallOrder);
                if (smallOrder) SearchCenters.Add(entry!.Robby._actor.Position());
            }
            var active = OwnerTasks.AnySmall;
            if (active) KelvinSmallRockHooks.InstallWork();
            if (active != _stimuliEnabled)
            {
                _stimuliEnabled = active;
                Sources.Advertise(active);
                Mod.Info($"KELVIN WORK: smallOrder={active}, trackedLoosePickups={Sources.Count}; idle pickups do not advertise AI work.");
            }
            if (active) _discovery.Update(true, SearchCenters, Sources.HasNearby(SearchCenters));
        }
        Sources.Prepare(_stimuliEnabled);
        if (_stimuliEnabled && Time.unscaledTime >= _nextWorkReport && _workReports < 12)
        {
            _nextWorkReport = Time.unscaledTime + 10f; _workReports++;
            foreach (var key in OwnerTasks.Owners)
                if (Actors.TryGetValue(key, out var entry) && IsLive(entry.Robby) && IsSmallTask(entry.Robby))
                {
                    var inventory = entry.Robby._actor?._inventoryManager;
                    var target = entry.Robby._dropStimuliInstance?._dropTarget?.TryCast<InWorldLayoutItemGroup>();
                    Mod.Info($"KELVIN TASK: actor='{entry.Robby.name}', tracked={Sources.Count}, heldSmall={inventory?.GetCount(SmallRockKelvinRules.ItemType) ?? -1}, holderItem={target?._itemId ?? -1}, holderCount={target?.GetCurrentCount() ?? -1}.");
                }
        }
    }

    internal static void TrackPickup(PickUp pickup)
    {
        if (Enabled) Sources.Observe(pickup);
    }

    internal static void UntrackPickup(PickUp pickup) => Sources.Remove(pickup);

    internal static void Report(string action, Exception ex)
    { if (_errors++ < 6) Mod.Warn("KELVIN " + action + ": " + ex); }

    internal static void PreparePickupManager()
    {
        if (!Enabled || _preparing || _registeringIds) return;
        try
        {
            var manager = VailPickupManager._instance;
            if (manager != null && manager && _configuredManager == manager.Pointer) return;
            _preparing = true;
            if (EnsurePickupType() && manager != null) _configuredManager = manager.Pointer;
        }
        catch (Exception ex) { Report("AI pickup readiness", ex); }
        finally { _preparing = false; }
    }

    private static void EnsureTypeIds()
    {
        if (!Enabled || _idsReady || _registeringIds) return;
        _registeringIds = true;
        try
        {
        var list = InventoryTypeList.TypeList;
        if (list == null) throw new InvalidOperationException("Kelvin's inventory type table is not ready.");
        _rockType = VailPickupManager.ItemIdToVailItem(StorageRules.Rock);
        if (string.IsNullOrEmpty(_rockType) || _rockType == SmallRockKelvinRules.ItemType)
            throw new InvalidOperationException("The original rock AI type could not be identified.");
        _groupId = InventoryTypeList.GetGroupId(_rockType);
        var used = new List<int>();
        for (var i = 0; i < list.Count; i++)
        {
            var info = list[i]; used.Add(info.TypeId);
            if (info.StringId != SmallRockKelvinRules.ItemType) continue;
            if (_typeId < 0 || info.TypeId != _typeId || info.GroupId != _groupId)
                throw new InvalidOperationException("The Small Rock AI type name is already registered by another system.");
            _idsReady = true; return;
        }
        var next = SmallRockKelvinRules.ReserveTypeId(used, AiInventory.ItemIdMask);
        if (_typeId >= 0 && next != _typeId)
            throw new InvalidOperationException("Kelvin's saved Small Rock type ID is no longer available.");
        _typeId = next;
        // TypeInfo is a native value type represented by a managed wrapper
        // class. This loader's generated List<T>.Add passes its boxed header
        // as the value payload, corrupting StringId in the shared type table.
        // The native IList object overload receives the box and unboxes it
        // inside IL2CPP, using the game's correct struct layout.
        var addedAt = list.System_Collections_IList_Add(new InventoryTypeList.TypeInfo(SmallRockKelvinRules.ItemType, _typeId, _groupId));
        if (addedAt < 0 || addedAt >= list.Count)
            throw new InvalidOperationException("Kelvin's Small Rock type was not appended to the native table.");
        var added = list[addedAt];
        if (added.TypeId != _typeId || added.GroupId != _groupId || added.StringId != SmallRockKelvinRules.ItemType)
            throw new InvalidOperationException("Kelvin's Small Rock type did not retain its native value payload.");
        _idsReady = true;
        bool nativeLookup;
        try { nativeLookup = InventoryTypeList.GetTypeId(SmallRockKelvinRules.ItemType) == _typeId && InventoryTypeList.GetGroupId(SmallRockKelvinRules.ItemType) == _groupId; }
        catch { nativeLookup = false; }
        if (!nativeLookup) KelvinSmallRockHooks.InstallTypeFallback();
        Mod.Info($"KELVIN TYPE: Small Rock AI type={_typeId}, group={_groupId}, native rock type='{_rockType}', nativeTypeLookup={nativeLookup}, registration=boxed IList; native payload verified.");
        }
        finally { _registeringIds = false; }
    }
    internal static bool IsSmallTypeId(int id) => id == _typeId;

    private static bool EnsurePickupType()
    {
        EnsureTypeIds();
        var manager = VailPickupManager._instance;
        var data = SmallRockVisuals.Data;
        if (manager == null || !manager || manager._pickupTypes == null || data?.PickupPrefab == null) return false;
        VailPickupManager.TypeInfo? placeholder = null;
        for (var i = 0; i < manager._pickupTypes.Count; i++)
        {
            var existing = manager._pickupTypes[i];
            if (existing.itemType != SmallRockKelvinRules.ItemType) continue;
            if (_pickupInfo != null && existing.Pointer == _pickupInfo.Pointer) return true;
            if (existing.heldPrefab == null && existing.droppedPrefab == null) { placeholder = existing; break; }
            if (_heldPrefab != null && existing.heldPrefab?.Pointer == _heldPrefab.Pointer &&
                existing.droppedPrefab?.Pointer == _droppedPrefab?.Pointer)
            { _pickupInfo = existing; return true; }
            throw new InvalidOperationException("Small Rock AI pickup prefabs are already registered by another system.");
        }
        var original = manager.GetTypeInfo(_rockType);
        if (original == null || original.heldPrefab == null) return false;
        _maxHeld = Math.Max(1, original.maxHeld);
        if (_heldPrefab == null || !_heldPrefab)
        {
            _heldTemplates = new GameObject("SkullStorage_KelvinTemplates");
            _heldTemplates.SetActive(false); Object.DontDestroyOnLoad(_heldTemplates);
            _heldPrefab = Object.Instantiate(original.heldPrefab, _heldTemplates.transform, false);
            _heldPrefab.name = "SkullStorage_KelvinHeld";
            foreach (var pickup in _heldPrefab.GetComponentsInChildren<PickUp>(true))
            {
                pickup._itemId = SmallRockRules.ItemId; pickup._itemDataCached = data; pickup.ItemInstance = null;
            }
            // Keep the rock carrying rig, replacing its private model with the
            // native small-rock appearance. Shared item assets stay unchanged.
            ConfigurePickup(_heldPrefab, false);
            SmallRockVisuals.ConfigureHeld(_heldPrefab);
            _heldPrefab.SetActive(true); // Parent remains inactive.
        }
        if(_droppedPrefab==null||!_droppedPrefab)
        {
            _droppedPrefab=Object.Instantiate(data.PickupPrefab.gameObject,_heldTemplates!.transform,false);
            _droppedPrefab.name="SkullStorage_KelvinDropped";
            ConfigurePickup(_droppedPrefab);
            _droppedPrefab.SetActive(true); // Private template parent remains inactive.
        }
        _pickupInfo = placeholder ?? new VailPickupManager.TypeInfo();
        _pickupInfo.itemType = SmallRockKelvinRules.ItemType; _pickupInfo.maxHeld = _maxHeld;
        _pickupInfo.heldPrefab = _heldPrefab; _pickupInfo.droppedPrefab = _droppedPrefab;
        if (placeholder == null) manager._pickupTypes.Add(_pickupInfo);
        Mod.Info($"KELVIN PICKUPS: private Small Rock held/dropped prefabs, native rock carrying limit={_maxHeld}.");
        return true;
    }

    internal static void ConfigurePickup(GameObject owner, bool worldPickup = true)
    {
        var pickup = owner.GetComponentInChildren<VailPickup>(true);
        if (pickup == null)
        {
            pickup = owner.AddComponent<VailPickup>();
            pickup._root = owner.transform; pickup._pickupTransform = owner.transform;
            pickup._rigidbody = owner.GetComponentInChildren<Rigidbody>(true);
            pickup._colliders = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider>(
                owner.GetComponentsInChildren<Collider>(true).ToArray());
            pickup._enabledOnDrop = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<GameObject>(0);
        }
        foreach (var aiPickup in owner.GetComponentsInChildren<VailPickup>(true))
        {
            aiPickup._itemType = SmallRockKelvinRules.ItemType; aiPickup._root = owner.transform;
            aiPickup._pickupTransform = owner.transform;
        }
        var stimuli = owner.GetComponentsInChildren<PickupStimuli>(true);
        if (!worldPickup)
        { foreach (var stimulus in stimuli) stimulus.enabled = false; return; }
        if (stimuli.Length == 0)
        {
            var stimulus = owner.AddComponent<RockPickupStimuli>();
            stimulus._target = pickup; stimulus._isValid = true;
            stimulus._transform = owner.transform; stimulus.SetStaticPosition(false);
            stimulus.enabled = false;
        }
        else foreach (var stimulus in stimuli)
        { stimulus._target = pickup; stimulus._transform = stimulus.transform; stimulus._isValid = true; stimulus.enabled = false; }
    }

    internal static void EnsureOrders(Robby robby)
    {
        if (!Enabled || robby == null || !robby) return;
        try
        {
            RegisterOwner(robby);
            if (Actors.TryGetValue(robby.Pointer, out var current) && robby._orderData?.Pointer == current.Data.Pointer &&
                current.Index<robby._orderData._getItemOrders.Count&&robby._orderData._getItemOrders[current.Index]?._itemType==SmallRockKelvinRules.ItemType)return;
            EnsureTypeIds(); PreparePickupManager();
            var table = LocalizationTools.RobbyTable;
            if (table != null) table.AddEntry(SmallRockKelvinRules.OrderKey, SmallRockKelvinRules.OrderLabel);
            var original = robby._orderData;
            if (original?._getItemOrders == null) return;
            var registration=KelvinNotebookOrders.Ensure(original,_rockType);
            if(registration.OwnsData)OwnedOrderData.Add(registration.Data);
            robby._orderData=registration.Data;
            Actors[robby.Pointer]=new(robby,registration.Data,registration.Order,registration.Index);
            Mod.Info($"KELVIN MENU: Get > Small Rocks > Fill Holders ready at order index {registration.Index}; vanilla/Long Stick commands retained.");
        }
        catch (Exception ex) { Report("notebook setup", ex); }
    }

    internal static void ShowDropOptions(Robby robby, int carousel)
    {
        if (!Enabled || carousel != (int)Robby.CarouselName.DropLocation ||
            !Actors.TryGetValue(robby.Pointer, out var entry)) return;
        var ui = robby._tactiPad;
        if (ui == null || ui.GetSelection((int)Robby.CarouselName.GetItem) != entry.Index) return;
        ui.ClearSubMenu((int)Robby.CarouselName.DropLocation);
        ui.AddMenuItem((int)Robby.CarouselName.DropLocation, (int)Robby.DropLocationType.FillHolder,
            "FILL HOLDERS", (int)Robby.CarouselName.None);
    }

    private static bool IsSmallOrder(Robby.RobbyOrder? order) =>
        order?.TryCast<Robby.RobbyGetOrder>()?._itemType == SmallRockKelvinRules.ItemType;
    internal static bool IsSmallTask(Robby? robby) => Enabled && robby is not null &&
        (_startingSmallOrder?.Pointer == robby.Pointer || robby._actor!=null&&OwnerTasks.IsSmallActor(robby._actor.Pointer));
    private static bool IsLive(Robby? robby)=>robby!=null&&robby&&robby.gameObject.scene.IsValid()&&
        robby._actor!=null&&robby._actor&&robby._actor.gameObject.activeInHierarchy;
    private static void RegisterOwner(Robby robby,bool force=false)
    {
        if(!IsLive(robby))return;
        var actor = robby._actor;
        var inventory = actor._inventoryManager;
        var previous=OwnerTasks.OwnerForActor(actor.Pointer);
        var previousLive=Actors.TryGetValue(previous,out var current)&&IsLive(current.Robby);
        if(!OwnerTasks.Bind(actor.Pointer,inventory?.Pointer??IntPtr.Zero,robby.Pointer,force||!previousLive))return;
        OwnerTasks.SetOrder(robby.Pointer,IsSmallOrder(robby._activeOrder?._order));
        if (inventory != null && inventory) ConfigureCarryAliases(inventory);
    }
    internal static void ConfigureCarryAliases(AiInventory inventory)
    {
        if (inventory?._carryAttachments != null)
            foreach (var attachment in inventory._carryAttachments)
            {
                var types = attachment?._itemTypes;
                if (types == null || !types.Contains(_rockType) || types.Contains(SmallRockKelvinRules.ItemType)) continue;
                var copy = new Il2CppSystem.Collections.Generic.List<string>();
                foreach (var type in types) copy.Add(type);
                copy.Add(SmallRockKelvinRules.ItemType); attachment!._itemTypes = copy;
            }
    }
    internal static bool IsSmallTask(VailActor? actor) => actor is not null &&
        Enabled&&OwnerTasks.IsSmallActor(actor.Pointer);
    internal static bool IsSmallTask(AiInventory inventory) => Enabled && inventory is not null &&
        OwnerTasks.IsSmallInventory(inventory.Pointer);

    internal sealed class OrderScope : IDisposable
    {
        private readonly Robby? _previous;
        private bool _disposed;
        internal OrderScope(Robby robby, Robby.RobbyOrder order)
        {
            _previous = _startingSmallOrder;
            RegisterOwner(robby,true);
            _startingSmallOrder = IsSmallOrder(order) ? robby : null;
            OwnerTasks.SetOrder(robby.Pointer,_startingSmallOrder!=null);
            if (_startingSmallOrder != null)
            {
                _discovery.BeginOrder();
                KelvinSmallRockHooks.InstallWork(); _workReports = 0; _nextWorkReport = 0;
                _fpsStart = 0; _fpsFrames = _fpsReports = 0;
                Mod.Info($"KELVIN ORDER: gathering Small Rocks for Small Rock Storage; searchMultiplier={Config.SearchMultiplier:F2}x, discoveryRadius={SmallRockSearchRules.Scale(SmallRockSearchRules.DiscoveryRadius, Config.SearchMultiplier):F1}m.");
            }
        }
        public void Dispose() { if (!_disposed) { _startingSmallOrder = _previous; _disposed = true; } }
    }

    internal sealed class RestoreScope : IDisposable
    {
        private readonly AiInventory? _previous;
        private bool _disposed;
        internal RestoreScope(AiInventory inventory) { _previous = _restoringInventory; _restoringInventory = inventory; }
        public void Dispose() { if (!_disposed) { _restoringInventory = _previous; _disposed = true; } }
    }
    internal static bool Restoring(AiInventory inventory) => _restoringInventory?.Pointer == inventory.Pointer;
    internal sealed class GatherScope : IDisposable
    {
        private readonly AiInventory? _previous;
        private bool _disposed;
        private readonly IntPtr _previousTarget;
        internal GatherScope(AiInventory inventory, VailPickup target)
        {
            _previous = _gatheringInventory; _previousTarget = _gatheringTarget;
            _gatheringInventory = inventory; _gatheringTarget = target.Pointer;
        }
        public void Dispose()
        {
            if (_disposed) return;
            _gatheringInventory = _previous; _gatheringTarget = _previousTarget; _disposed = true;
        }
    }
    internal static bool Gathering(AiInventory inventory) => _gatheringInventory?.Pointer == inventory.Pointer;
    internal static bool Gathering(AiInventory inventory, VailPickup target) =>
        Gathering(inventory) && _gatheringTarget == target.Pointer;

    internal static bool? AllowPickup(VailActor? actor, VailPickup? item)
    {
        if (!Enabled || actor is null) return null;
        if (!Actors.TryGetValue(OwnerTasks.OwnerForActor(actor.Pointer),out var owner)) return null;
        var robby=owner.Robby;
        if (item == null || !item) return null;
        var type = item._itemType;
        if (type != _rockType && type != SmallRockKelvinRules.ItemType) return null;
        var smallTask = IsSmallTask(robby);
        if (type == _rockType)
        {
            LogDecision(StorageRules.Rock, smallTask, false, !smallTask);
            return smallTask ? false : null;
        }
        if (!smallTask) { LogDecision(SmallRockRules.ItemId, false, false, false); return false; }
        var allowed = Sources.IsLooseTarget(item);
        LogDecision(SmallRockRules.ItemId, true, false, allowed);
        return allowed ? null : false;
    }
    private static void LogDecision(int id, bool smallTask, bool stored, bool allowed)
    {
        if (_decisions >= 20 || !smallTask && id != SmallRockRules.ItemId || !DecisionProfiles.Add((id, smallTask, stored, allowed))) return;
        _decisions++;
        Mod.Info($"KELVIN SOURCE: item={id}, smallOrder={smallTask}, stored={stored}, allowed={allowed}.");
    }

    internal static bool? AllowPickup(AiInventory inventory, VailPickup? item) =>
        Actors.TryGetValue(OwnerTasks.OwnerForInventory(inventory.Pointer),out var entry)&&entry.Robby!=null&&entry.Robby?AllowPickup(entry.Robby._actor,item):null;

    // Full identity/storage verification belongs to the actual pickup, not each
    // candidate considered by every AI query.
    internal static bool? ConfirmPickup(AiInventory inventory, VailPickup? item)
    {
        if (!Enabled || item == null || !item || !Actors.TryGetValue(OwnerTasks.OwnerForInventory(inventory.Pointer),out var entry)) return null;
        // ClearWorldItem can pool the source while the native outer pickup call is still on the stack.
        // Its nested carry update must be able to finish for that exact, already-validated source.
        if (Gathering(inventory, item)) return null;
        var type = item._itemType;
        if (type != _rockType && type != SmallRockKelvinRules.ItemType) return null;
        if (!IsSmallTask(entry.Robby)) return type == SmallRockKelvinRules.ItemType ? false : null;
        return type == SmallRockKelvinRules.ItemType && Sources.IsLooseTarget(item) ? null : false;
    }

    internal static void HolderSearch(Robby robby, bool found)
    {
        if (IsSmallTask(robby) && _searches++ < 16)
            Mod.Info($"KELVIN HOLDER: found={found}, target='{robby._dropStimuliInstance?._dropTarget?.name ?? "none"}'.");
    }
    internal static bool IsSmallHolder(InWorldLayoutItemGroup group) => Enabled && group._itemId == SmallRockRules.ItemId &&
        group._storage != null && SkullStorageManager.SmallHolderFor(group) != null;

    internal static int HolderSpace(InWorldLayoutItemGroup group)
    {
        var storage=group._storage;var manager=storage?._itemInstanceManager??storage?.GetComponent<ItemInstanceManager>();
        return manager==null?0:SmallRockCapacity.Available(manager.GetItemCount(SmallRockRules.ItemId));
    }

    internal static bool OwnsStimulus(PickupStimuli stimulus) => Sources.ForStimulus(stimulus.Pointer) != null;

    internal static void ValidateResult(PickupStimuli stimulus, VailActor actor, bool result)
    {
        if (!Enabled || !IsSmallTask(actor) || ValidationReports.Count >= 24 ||
            Sources.ForStimulus(stimulus.Pointer) is not { } source || !ValidationReports.Add((stimulus.Pointer, result))) return;
        Mod.Info($"KELVIN VALIDATE: source='{source.Item.name}', nativeValid={result}, stimulusValid={stimulus.IsValid()}, targetLocal={stimulus._target?.Pointer == source.Ai.Pointer}.");
    }
    internal static void PickupResult(AiInventory inventory, string itemType)
    {
        if (!Enabled || itemType != SmallRockKelvinRules.ItemType || _pickupReports++ >= 24) return;
        Mod.Info($"KELVIN PICKUP: carriedSmall={inventory.GetCount(SmallRockKelvinRules.ItemType)}, carriedTotal={inventory.GetCountAll()}.");
    }
    internal static void DepositResult(InWorldLayoutItemGroup group, int itemId, int added)
    {
        if (!IsSmallHolder(group) || _depositReports++ >= 24) return;
        Mod.Info($"KELVIN DEPOSIT: requestedItem={itemId}, added={added}, stored={SmallRockCapacity.Total-HolderSpace(group)}, slotCapacity={group._maxAmount}.");
    }
}
