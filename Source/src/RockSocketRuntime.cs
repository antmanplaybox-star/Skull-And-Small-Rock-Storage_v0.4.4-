using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;

namespace SkullStorage;

// Baked placement only: no UI, world discovery, preview models or frame polling.
internal static class RockSocketRuntime
{
    private static RockSocketSession? _session;
    internal static bool Available=>_session!=null;
    internal static RockSocketSession Session=>_session??throw new InvalidOperationException("Baked socket template is not ready.");
    private static bool Owns(SmallRockStorageHolder holder,Component c)=>c.GetComponentInParent<SmallRockStorageHolder>(true)?.Pointer==holder.Pointer;
    internal static void CaptureTemplate(SmallRockStorageHolder holder)
    {
        if(Available){holder.Apply();return;}
        var sources=new List<RockSocketSource>();
        foreach(var pair in Groups(holder).OrderBy(p=>p.Key,StringComparer.Ordinal))
        {
            var slots=BaseSlots(pair.Value,holder);
            for(var i=0;i<slots.Length;i++)
            {
                var t=slots[i].transform;var path=DesignerPath.Of(holder.transform,t);
                sources.Add(new(){Key=pair.Key+"|"+i+"|"+path,GroupKey=pair.Key,SlotPath=path,ParentPath=DesignerPath.Of(holder.transform,t.parent),NativeIndex=i,
                    OriginalCapacity=pair.Value._maxAmount,OriginalPosition=Point(t.localPosition),OriginalRotation=new(t.localRotation.x,t.localRotation.y,t.localRotation.z,t.localRotation.w),OriginalScale=Point(t.localScale)});
            }
        }
        _session=new(sources,ApprovedSmallRockSockets.Load());holder.Apply();
        Mod.Info($"SMALL ROCK STORAGE: approved {Session.Sockets.Length}-socket layout installed; real capacity={SmallRockCapacity.Total}, visible limit={SmallRockCapacity.VisibleLimit}.");
    }
    private static Dictionary<string,InWorldLayoutItemGroup> Groups(SmallRockStorageHolder holder)=>holder.GetComponentsInChildren<InWorldLayoutItemGroup>(true)
        .Where(g=>Owns(holder,g)&&(g._itemId==SmallRockRules.ItemId||g._itemId==StorageRules.Rock)).ToDictionary(g=>DesignerPath.Of(holder.transform,g.transform),StringComparer.Ordinal);
    private static InWorldLayoutItem[] BaseSlots(InWorldLayoutItemGroup group,SmallRockStorageHolder holder)
    {
        var slots=group._layoutItems!=null&&group._layoutItems.Count>0?group._layoutItems.ToArray():group.GetComponentsInChildren<InWorldLayoutItem>(true);
        return slots.Where(s=>s!=null&&s&&Owns(holder,s)&&!s.name.StartsWith(RockSocketBinding.AddedPrefix,StringComparison.Ordinal)&&s.GetComponentInParent<InWorldLayoutItemGroup>(true)?.Pointer==group.Pointer).ToArray();
    }
    internal static RockSocketBinding Bind(SmallRockStorageHolder holder)
    {
        var groups=Groups(holder);var slots=new Dictionary<string,InWorldLayoutItem>(StringComparer.Ordinal);
        foreach(var pair in groups)
        {
            var native=BaseSlots(pair.Value,holder);
            for(var i=0;i<native.Length;i++)slots.Add(pair.Key+"|"+i+"|"+DesignerPath.Of(holder.transform,native[i].transform),native[i]);
        }
        if(Session.Sources.Any(s=>!slots.ContainsKey(s.Key))||slots.Count!=Session.Sources.Length)throw new InvalidOperationException("Native small-rock socket paths differ from the approved layout.");
        return new(holder,slots,groups);
    }
    private static DesignPoint Point(Vector3 p)=>new(p.x,p.y,p.z);
}
