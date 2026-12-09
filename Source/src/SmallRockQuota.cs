using SkullStorage.Core;
using Sons.Inventory;

namespace SkullStorage;

internal static class SmallRockQuota
{
    internal static void Configure(ItemInstanceManager? manager,int capacity)
    {
        if(manager==null||capacity<=0)return;var map=manager._itemsMap;if(map==null)return;
        if(!map.ContainsKey(SmallRockRules.ItemId))map.Add(SmallRockRules.ItemId,new ItemInstanceManager.Items
        {Count=0,MaxCount=capacity,UniqueInstances=new Il2CppSystem.Collections.Generic.List<ItemInstance>()});
        manager.SetItemMaxCount(SmallRockRules.ItemId,capacity);
    }
}
