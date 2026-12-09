using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;
using Vec=System.Numerics.Vector3;

namespace SkullStorage;

internal static class SkullPlacement
{
    internal readonly record struct Target(Transform Transform,Vector3 Position,Quaternion Rotation);
    internal static Target[]? Bind(SkullStorageHolder holder)
    {
        var slots=new Dictionary<string,InWorldLayoutItem>(StringComparer.Ordinal);
        var native=new List<NativeSocket>();var groups=new List<InWorldLayoutItemGroup>();var seen=new HashSet<IntPtr>();
        foreach(var group in holder.GetComponentsInChildren<InWorldLayoutItemGroup>(true))
        {
            if(group._itemId!=StorageRules.Skull||!Owns(holder,group))continue;
            groups.Add(group);var groupKey=PathOf(holder.transform,group.transform);
            var items=group._layoutItems!=null&&group._layoutItems.Count>0?group._layoutItems.ToArray():
                group.GetComponentsInChildren<InWorldLayoutItem>(true)
                    .Where(s=>s.GetComponentInParent<InWorldLayoutItemGroup>(true)?.Pointer==group.Pointer)
                    .OrderBy(s=>PathOf(holder.transform,s.transform),StringComparer.Ordinal).ToArray();
            for(var index=0;index<items.Length;index++)
            {
                var slot=items[index];if(slot==null||!slot||!Owns(holder,slot)||!seen.Add(slot.Pointer))continue;
                var key=groupKey+"|"+index+"|"+PathOf(holder.transform,slot.transform);
                var p=slot.transform.localPosition;
                slots.Add(key,slot);native.Add(new(key,group._maxAmount,new Vec(p.x,p.y,p.z)));
            }
        }
        if(!SkullLayoutData.Compatible(native))
        {
            Mod.Warn("The native skull socket layout differs from the calibrated template; current positions were retained on this holder.");
            return null;
        }
        var targets=SkullLayoutData.Sockets.Select(p=>new Target(slots[p.Key].transform,
            new(p.Position.X,p.Position.Y,p.Position.Z),new(p.Rotation.X,p.Rotation.Y,p.Rotation.Z,p.Rotation.W))).ToArray();
        // These poses were calibrated with spawn rotation disabled in the
        // editor. Restrict that change to these validated cloned skull groups.
        foreach(var group in groups)group._allowRandomSpawnRotation=false;
        return targets;
    }
    internal static void Apply(Target[] targets)
    {
        foreach(var target in targets)
        {
            var t=target.Transform;if(t==null||!t)continue;
            // Absolute local poses make repeated deposits/reloads idempotent.
            if((t.localPosition-target.Position).sqrMagnitude>1e-10f)t.localPosition=target.Position;
            if(Quaternion.Angle(t.localRotation,target.Rotation)>.001f)t.localRotation=target.Rotation;
        }
    }
    private static bool Owns(SkullStorageHolder holder,Component component)=>
        component.GetComponentInParent<SkullStorageHolder>(true)?.Pointer==holder.Pointer;
    private static string PathOf(Transform root,Transform target)
    {
        var parts=new List<string>();var t=target;
        while(t!=null&&t.Pointer!=root.Pointer&&parts.Count<64)
        {parts.Add(t.GetSiblingIndex().ToString("D3",System.Globalization.CultureInfo.InvariantCulture)+":"+t.name);t=t.parent;}
        if(t==null)throw new InvalidOperationException("Skull socket is outside its holder.");
        parts.Reverse();return parts.Count==0?".":string.Join("/",parts);
    }
}
