using Il2CppInterop.Runtime.Attributes;
using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;

namespace SkullStorage;

public sealed class SmallRockStorageHolder:MonoBehaviour
{
    private bool _applying,_configured;
    private RockSocketBinding? _binding;
    private SmallRockPileSync? _pile;
    private InWorldLayoutItemGroup[] _groups=Array.Empty<InWorldLayoutItemGroup>();
    private StructureStorage[] _storages=Array.Empty<StructureStorage>();
    public SmallRockStorageHolder(IntPtr pointer):base(pointer){}
    public void Awake()=>ApplySafely();
    public void OnEnable()=>ApplySafely();
    public void Start()=>ApplySafely();
    [HideFromIl2Cpp]private void ApplySafely(){try{Apply();}catch(Exception ex){Mod.Warn("Small rock holder setup: "+ex);}}
    [HideFromIl2Cpp]public void Apply()
    {
        if(_applying)return;_applying=true;
        try
        {
            var data=SmallRockVisuals.Data;if(data==null||!data)return;
            if(!_configured)
            {
                _groups=GetComponentsInChildren<InWorldLayoutItemGroup>(true).Where(g=>Owns(g)&&(g._itemId==StorageRules.Rock||g._itemId==SmallRockRules.ItemId)).ToArray();
                _storages=ResolveSlots(_groups);
                if(_groups.Length!=1||_storages.Length!=1)throw new InvalidOperationException("Expected the approved single small-rock storage group.");
                foreach(var group in _groups){group._itemId=SmallRockRules.ItemId;group._itemData=data;group._transferAmount=1;group._forceEquip=false;group._allowRandomSpawnRotation=false;group._isOneToOneCollection=false;}
                if(RockSocketRuntime.Available)
                {
                    _binding??=RockSocketRuntime.Bind(this);_binding.Apply(RockSocketRuntime.Session);
                    foreach(var group in _groups)foreach(var slot in group._layoutItems)SmallRockVisuals.Configure(slot);
                    _configured=true;
                }
                else foreach(var group in _groups)foreach(var slot in group.GetComponentsInChildren<InWorldLayoutItem>(true).Where(Owns))SmallRockVisuals.Configure(slot);
            }
            foreach(var group in _groups)
            {
                if(_configured)group._maxAmount=SmallRockCapacity.Total;
                group._allowRandomSpawnRotation=false;group._isOneToOneCollection=false;
                var manager=group._storage?._itemInstanceManager??group._storage?.GetComponent<ItemInstanceManager>();
                SmallRockQuota.Configure(manager,group._maxAmount);
                if(_configured)RefreshPile(group,true);
            }
        }
        finally{_applying=false;}
    }
    [HideFromIl2Cpp]public int CapacityFor(ItemInstanceManager manager)
    {
        if(!_configured)Apply();
        foreach(var storage in _storages)
        {
            var candidate=storage._itemInstanceManager??storage.GetComponent<ItemInstanceManager>();
            if(candidate!=null&&candidate.Pointer==manager.Pointer)return _configured?SmallRockCapacity.Total:StorageRules.NativeLimit(_groups.Select(g=>g._maxAmount));
        }
        return 0;
    }
    [HideFromIl2Cpp]public void ApplyPlacement()=>_binding?.ApplyPoses();
    [HideFromIl2Cpp]public void RefreshPile(InWorldLayoutItemGroup group,bool force=false)
    {
        if(!_configured||!Owns(group))return;
        if((_pile??=new SmallRockPileSync()).Refresh(group,force))ApplyPlacement();
    }
    [HideFromIl2Cpp]private StructureStorage[] ResolveSlots(InWorldLayoutItemGroup[] groups)
    {
        var all=GetComponentsInChildren<StructureStorage>(true).Where(Owns).ToArray();var result=new List<StructureStorage>();
        foreach(var group in groups)
        {
            var storage=group._storage;
            if(storage==null||!Owns(storage))storage=group.GetComponentInParent<StructureStorage>(true)??(all.Length==1?all[0]:null);
            if(storage==null||!Owns(storage))throw new InvalidOperationException("No matching owned native storage slot.");
            group._storage=storage;if(!result.Any(s=>s.Pointer==storage.Pointer))result.Add(storage);
        }
        return result.ToArray();
    }
    [HideFromIl2Cpp]private bool Owns(Component c)=>c.GetComponentInParent<SmallRockStorageHolder>(true)?.Pointer==Pointer;
    [HideFromIl2Cpp]internal static int TotalCapacity(GameObject prefab)
    {
        var counts=new Dictionary<IntPtr,int>();
        foreach(var group in prefab.GetComponentsInChildren<InWorldLayoutItemGroup>(true))
        {
            if(group._itemId is not StorageRules.Rock and not SmallRockRules.ItemId)continue;
            var storage=group._storage??group.GetComponentInParent<StructureStorage>(true);if(storage==null)continue;
            counts.TryGetValue(storage.Pointer,out var previous);counts[storage.Pointer]=Math.Max(previous,group._maxAmount);
        }
        return counts.Values.Sum();
    }
}
