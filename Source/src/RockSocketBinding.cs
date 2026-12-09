using SkullStorage.Core;
using Sons.Inventory;
using Sons.Gameplay;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SkullStorage;

internal sealed class RockSocketBinding
{
    internal const string AddedPrefix="SmallRockSocket_";
    internal readonly SmallRockStorageHolder Holder;
    internal readonly Dictionary<string,InWorldLayoutItem> Sources;
    internal readonly Dictionary<string,InWorldLayoutItemGroup> Groups;
    internal readonly Dictionary<string,InWorldLayoutItem> Slots=new(StringComparer.Ordinal);
    private int _topology=-1,_revision=-1;
    private (Transform Transform,Vector3 Position,Quaternion Rotation,Vector3 Scale)[] _poses=Array.Empty<(Transform,Vector3,Quaternion,Vector3)>();
    internal bool Alive=>Holder!=null&&Holder&&Holder.gameObject.activeInHierarchy;
    internal RockSocketBinding(SmallRockStorageHolder holder,Dictionary<string,InWorldLayoutItem> sources,Dictionary<string,InWorldLayoutItemGroup> groups)
    {Holder=holder;Sources=sources;Groups=groups;}
    internal void Apply(RockSocketSession session)
    {
        var records=session.Sockets;var definitions=session.Sources.ToDictionary(s=>s.Key,StringComparer.Ordinal);
        if(_topology!=session.TopologyRevision)
        {
            var staged=new List<GameObject>();
            var existingByGroup=Groups.ToDictionary(p=>p.Key,p=>p.Value.GetComponentsInChildren<InWorldLayoutItem>(true)
                .Where(s=>s!=null&&s&&s.name.StartsWith(AddedPrefix,StringComparison.Ordinal)&&Owns(s)).ToDictionary(s=>s.name,StringComparer.Ordinal),StringComparer.Ordinal);
            try
            {
                foreach(var record in records)
                {
                    var definition=definitions[record.SourceKey];
                    if(record.Id.StartsWith("original-",StringComparison.Ordinal)){Slots[record.Id]=Sources[record.SourceKey];continue;}
                    if(Slots.TryGetValue(record.Id,out var existing)&&existing)continue;
                    var group=Groups[definition.GroupKey];
                    if(existingByGroup[definition.GroupKey].TryGetValue(AddedPrefix+record.Id,out var found)){Slots[record.Id]=found;continue;}
                    var source=Sources[record.SourceKey];
                    if(source.GetComponentInChildren<StructureStorage>(true)!=null||source.GetComponentInChildren<InWorldLayoutItemGroup>(true)!=null)
                        throw new InvalidOperationException("A content socket unexpectedly contains storage controls.");
                    var staging=new GameObject("SmallRockDesigner_SocketStaging");staging.SetActive(false);staging.transform.SetParent(Holder.transform,false);
                    GameObject? copy=null;
                    try
                    {
                        copy=Object.Instantiate(source.gameObject,staging.transform,false);copy.SetActive(false);copy.name=AddedPrefix+record.Id;
                        var slot=copy.GetComponent<InWorldLayoutItem>()??throw new InvalidOperationException("Cloned socket has no native layout item.");
                        slot._ItemInstance_k__BackingField=null;slot._isInitialized=false;slot._goldPlatingPending=false;slot._fadeGoldPlating=false;slot._isGoldPlated=false;
                        foreach(var pickup in slot.GetComponentsInChildren<PickUp>(true)){pickup.ItemInstance=null;pickup._itemId=SmallRockRules.ItemId;}
                        copy.transform.SetParent(source.transform.parent,false);
                        SmallRockVisuals.Configure(slot);Slots.Add(record.Id,slot);staged.Add(copy);
                    }
                    catch{if(copy!=null)Object.Destroy(copy);throw;}
                    finally{Object.Destroy(staging);}
                }
                foreach(var pair in Groups)
                {
                    var group=pair.Value;var members=records.Where(r=>definitions[r.SourceKey].GroupKey==pair.Key).Select(r=>Slots[r.Id]).ToArray();
                    var old=group._layoutItems;var changed=old==null||old.Count!=members.Length||members.Where((s,i)=>i>=old.Count||old[i].Pointer!=s.Pointer).Any();
                    group._maxAmount=SmallRockCapacity.Total;group._allowRandomSpawnRotation=false;group._isOneToOneCollection=false;
                    var inventory=group._storage?._itemInstanceManager??group._storage?.GetComponent<ItemInstanceManager>();
                    SmallRockQuota.Configure(inventory,group._maxAmount);
                    if(changed)
                    {
                        var oldCount=old?.Count??0;var manager=group._storage?._itemInstanceManager??group._storage?.GetComponent<ItemInstanceManager>();
                        var stored=manager!=null?manager.GetItemCount(SmallRockRules.ItemId):0;
                        var indexes=RockSocketRules.ExpandIndexes(oldCount,members.Length,group._availableLayoutItemIndexes?.ToArray(),group._layoutItemIndexesUsed?.ToArray(),stored);
                        var items=new Il2CppSystem.Collections.Generic.List<InWorldLayoutItem>();foreach(var slot in members)items.Add(slot);
                        var available=new Il2CppSystem.Collections.Generic.List<int>();foreach(var index in indexes.Available)available.Add(index);
                        var used=new Il2CppSystem.Collections.Generic.List<int>();foreach(var index in indexes.Used)used.Add(index);
                        group._layoutItems=items;group._availableLayoutItemIndexes=available;group._layoutItemIndexesUsed=used;
                    }
                }
                _topology=session.TopologyRevision;
            }
            catch
            {
                foreach(var copy in staged){foreach(var id in Slots.Where(p=>p.Value.gameObject.Pointer==copy.Pointer).Select(p=>p.Key).ToArray())Slots.Remove(id);Object.Destroy(copy);}throw;
            }
        }
        if(_revision!=session.Revision)
        {
            _poses=records.Select(record=>
            {
                var source=definitions[record.SourceKey];var slot=Slots[record.Id];
                return(slot.transform,StorageTransforms.Vector(new(source.OriginalPosition.X+record.PositionOffset.X,source.OriginalPosition.Y+record.PositionOffset.Y,source.OriginalPosition.Z+record.PositionOffset.Z)),
                    new Quaternion(source.OriginalRotation.X,source.OriginalRotation.Y,source.OriginalRotation.Z,source.OriginalRotation.W)*Quaternion.Euler(StorageTransforms.Vector(record.RotationOffset)),
                    Vector3.Scale(StorageTransforms.Vector(source.OriginalScale),StorageTransforms.Vector(record.Scale)));
            }).ToArray();_revision=session.Revision;
        }
        ApplyPoses();
    }
    internal void ApplyPoses()
    {
        foreach(var pose in _poses)
        {
            var t=pose.Transform;if(t==null||!t)continue;
            if((t.localPosition-pose.Position).sqrMagnitude>1e-10f)t.localPosition=pose.Position;
            if(Quaternion.Angle(t.localRotation,pose.Rotation)>.001f)t.localRotation=pose.Rotation;
            if((t.localScale-pose.Scale).sqrMagnitude>1e-10f)t.localScale=pose.Scale;
        }
    }
    internal void RefreshNative()
    {foreach(var group in Groups.Values)group.RefreshLayout();ApplyPoses();}
    private bool Owns(Component value)=>value.GetComponentInParent<SmallRockStorageHolder>(true)?.Pointer==Holder.Pointer;
}
