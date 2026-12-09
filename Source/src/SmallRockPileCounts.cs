using SkullStorage.Core;
using Sons.Inventory;

namespace SkullStorage;

internal static class SmallRockPileCounts
{
    // Read actual content-root visibility: native index bookkeeping may already
    // have changed before a withdrawal has hidden its model.
    internal static bool Apply(InWorldLayoutItemGroup group,ref int current,ref int target)
    {
        if(group==null||group._itemId!=SmallRockRules.ItemId||group.GetComponentInParent<SmallRockStorageHolder>(true)==null)return false;
        var slots=group._layoutItems;var manager=group._storage?._itemInstanceManager??group._storage?.GetComponent<ItemInstanceManager>();
        if(slots==null||manager==null)return false;
        current=0;
        for(var i=0;i<slots.Count;i++){var slot=slots[i];if(slot!=null&&slot&&slot.gameObject.activeSelf)current++;}
        current=Math.Clamp(current,0,Math.Min(slots.Count,SmallRockCapacity.VisibleLimit));
        target=SmallRockCapacity.VisibleCount(manager.GetItemCount(SmallRockRules.ItemId),slots.Count);
        return true;
    }
}
