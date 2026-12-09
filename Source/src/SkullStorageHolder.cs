using Il2CppInterop.Runtime.Attributes;
using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;

namespace SkullStorage;

public sealed class SkullStorageHolder : MonoBehaviour
{
    private bool _applying;
    private SkullPlacement.Target[]? _placement;
    private IntPtr _placementOwner;
    private bool _placementChecked;
    private float _nextPlacementCheck;
    public SkullStorageHolder(IntPtr pointer) : base(pointer) { }
    public void Awake() => ApplySafely();
    public void OnEnable() => ApplySafely();
    public void Start() => ApplySafely();
    public void LateUpdate()
    {
        if(Time.unscaledTime<_nextPlacementCheck)return;
        _nextPlacementCheck=Time.unscaledTime+.25f;
        try{if(_placement!=null&&_placementOwner==Pointer)SkullPlacement.Apply(_placement);}
        catch(Exception ex){Mod.Warn("Skull placement refresh: "+ex.Message);}
    }

    [HideFromIl2Cpp]
    private void ApplySafely()
    {
        try { Apply(); }
        catch (Exception ex) { Mod.Warn("Skull holder setup: " + ex); }
    }

    [HideFromIl2Cpp]
    public void Apply()
    {
        if (_applying) return;
        _applying = true;
        try
        {
            var data = SkullVisuals.Data;
            if (data == null || !data) return;
            var groups = GetComponentsInChildren<InWorldLayoutItemGroup>(true).Where(Owns).ToArray();
            var storages = ResolveSlots(groups);
            if (groups.Length == 0 || storages.Count == 0) throw new InvalidOperationException("The holder has no native rock storage slots.");
            foreach (var group in groups)
            {
                if (group._itemId is not StorageRules.Rock and not StorageRules.Skull) continue;
                if (group._maxAmount <= 0) throw new InvalidOperationException("The source holder's capacity is not ready.");
                group._itemId = StorageRules.Skull; group._itemData = data;
                group._transferAmount = 1; group._forceEquip = false;
                // Keep native capacity and content conversion; the calibrated
                // poses are applied after all owned slots have been resolved.
                foreach (var slot in group.GetComponentsInChildren<InWorldLayoutItem>(true).Where(Owns))
                    SkullVisuals.Configure(slot);
            }
            foreach (var storage in storages)
            {
                var capacity = StorageRules.NativeLimit(groups.Where(g => g._storage?.Pointer == storage.Pointer).Select(g => g._maxAmount));
                ConfigureManager(storage._itemInstanceManager ?? storage.GetComponent<ItemInstanceManager>(), capacity);
            }
            ApplyPlacement();
        }
        finally { _applying = false; }
    }

    [HideFromIl2Cpp]
    private void ApplyPlacement()
    {
        if(_placementOwner!=Pointer){_placementOwner=Pointer;_placementChecked=false;_placement=null;}
        if(!_placementChecked){_placement=SkullPlacement.Bind(this);_placementChecked=true;}
        if(_placement!=null)SkullPlacement.Apply(_placement);
    }

    [HideFromIl2Cpp]
    public int CapacityFor(ItemInstanceManager manager)
    {
        var groups = GetComponentsInChildren<InWorldLayoutItemGroup>(true).Where(Owns).ToArray();
        foreach (var storage in ResolveSlots(groups))
        {
            var candidate = storage._itemInstanceManager ?? storage.GetComponent<ItemInstanceManager>();
            if (candidate != null && candidate.Pointer == manager.Pointer)
                return StorageRules.NativeLimit(groups.Where(g => g._storage?.Pointer == storage.Pointer).Select(g => g._maxAmount));
        }
        return 0;
    }

    [HideFromIl2Cpp]
    private List<StructureStorage> ResolveSlots(InWorldLayoutItemGroup[] groups)
    {
        var all = GetComponentsInChildren<StructureStorage>(true).Where(Owns).ToArray();
        var result = new List<StructureStorage>();
        foreach (var group in groups)
        {
            if (group._itemId is not StorageRules.Rock and not StorageRules.Skull) continue;
            var storage = group._storage;
            if (storage == null || !Owns(storage))
                storage = group.GetComponentInParent<StructureStorage>(true) ?? (all.Length == 1 ? all[0] : null);
            if (storage == null || !Owns(storage)) throw new InvalidOperationException("No matching cloned native storage slot.");
            group._storage = storage;
            if (!result.Any(s => s.Pointer == storage.Pointer)) result.Add(storage);
        }
        return result;
    }

    [HideFromIl2Cpp]
    private bool Owns(Component component) =>
        (component.transform.Pointer == transform.Pointer || component.transform.IsChildOf(transform)) &&
        component.GetComponentInParent<SkullStorageHolder>(true)?.Pointer == Pointer;

    [HideFromIl2Cpp]
    private static void ConfigureManager(ItemInstanceManager? manager, int capacity)
    {
        if (manager == null || capacity <= 0) return;
        var map = manager._itemsMap;
        if (map == null) return;
        if (!map.ContainsKey(StorageRules.Skull))
            map.Add(StorageRules.Skull, new ItemInstanceManager.Items {
                Count = 0, MaxCount = capacity, UniqueInstances = new Il2CppSystem.Collections.Generic.List<ItemInstance>()
            });
        manager.SetItemMaxCount(StorageRules.Skull, capacity);
    }

    [HideFromIl2Cpp]
    internal static int TotalCapacity(GameObject prefab)
    {
        var slots = new Dictionary<IntPtr, int>();
        foreach (var group in prefab.GetComponentsInChildren<InWorldLayoutItemGroup>(true))
        {
            if (group._itemId is not StorageRules.Rock and not StorageRules.Skull) continue;
            var storage = group._storage ?? group.GetComponentInParent<StructureStorage>(true);
            if (storage == null) continue;
            slots.TryGetValue(storage.Pointer, out var previous);
            slots[storage.Pointer] = Math.Max(previous, group._maxAmount);
        }
        return slots.Values.Sum();
    }
}
