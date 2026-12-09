using SkullStorage;
using Sons.Inventory;
using UnityEngine;

internal static class PileWithdrawalTests
{
    internal static void Run()
    {
        var checks=0;
        void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
        var root=new GameObject("CompletedSmallRockStorage");root.AddComponent<SmallRockStorageHolder>();
        var frame=new GameObject("WoodenFrame");frame.transform.SetParent(root.transform,false);
        var groupGo=new GameObject("Contents");groupGo.transform.SetParent(root.transform,false);
        var group=groupGo.AddComponent<InWorldLayoutItemGroup>();group._itemId=476;group._maxAmount=360;
        var manager=root.AddComponent<ItemInstanceManager>();manager._itemsMap.Add(476,new(){Count=10,MaxCount=360});
        var storage=root.AddComponent<StructureStorage>();storage._itemInstanceManager=manager;group._storage=storage;
        for(var i=0;i<256;i++)
        {
            var go=new GameObject("ApprovedSocket"+i);go.transform.SetParent(group.transform,false);go.SetActive(false);
            go.transform.localPosition=new(i,0,0);group._layoutItems.Add(go.AddComponent<InWorldLayoutItem>());
        }
        var sync=new SmallRockPileSync();Check(sync.Refresh(group),"Initial loaded count was not applied.");
        Check(group._layoutItems.Count(s=>s.gameObject.activeSelf)==10,"Initial loaded holder has wrong visible root count.");
        // Reproduce the reported failure: inventory/index bookkeeping changes
        // but native code has left the removed rock's model active.
        manager._itemsMap[476].Count=9;
        group._layoutItemIndexesUsed.RemoveAt(9);group._availableLayoutItemIndexes.Insert(0,9);
        var current=-1;var target=-1;
        Check(SmallRockPileCounts.Apply(group,ref current,ref target)&&current==10&&target==9,
            "Visual delta trusted already-decremented native indexes instead of the still-visible model.");
        Check(sync.Refresh(group,true)&&!group._layoutItems[9].gameObject.activeSelf&&
            group._layoutItems.Count(s=>s.gameObject.activeSelf)==9,"Taking one did not actually hide one visible rock.");
        Check(manager.GetItemCount(476)==9&&manager._itemsMap[476].MaxCount==360,"Visual withdrawal correction changed inventory/quota.");
        manager._itemsMap[476].Count=360;sync.Refresh(group,true);
        foreach(var count in new[]{359,300,257,256})
        {
            manager._itemsMap[476].Count=count;
            group._layoutItems[255].gameObject.SetActive(false); // Native overflow removal must not thin the full pile.
            Check(sync.Refresh(group,true)&&group._layoutItems.All(s=>s.gameObject.activeSelf),"Overflow withdrawal hid a rock before count fell below 256.");
        }
        manager._itemsMap[476].Count=255;
        Check(sync.Refresh(group,true)&&!group._layoutItems[255].gameObject.activeSelf&&group._layoutItems[254].gameObject.activeSelf,
            "Crossing 256 to 255 did not remove the final visible rock.");
        for(var count=254;count>=0;count--)
        {
            manager._itemsMap[476].Count=count;
            Check(sync.Refresh(group)&&group._layoutItems.Count(s=>s.gameObject.activeSelf)==count,
                "Cached update fallback did not remove exactly one rock through empty.");
        }
        Check(group._layoutItems.All(s=>!s.gameObject.activeSelf)&&group._layoutItemIndexesUsed.Count==0&&
            group._availableLayoutItemIndexes.SequenceEqual(Enumerable.Range(0,256)),"Empty holder retains a visible model or used index.");
        Check(frame.activeSelf&&root.activeSelf&&groupGo.activeSelf,"Synchronizing contents hid the frame or interaction root.");
        Check(group._layoutItems.Select((s,i)=>s.transform.localPosition==new Vector3(i,0,0)).All(ok=>ok),"Sync changed approved socket transforms.");

        manager._itemsMap[476].Count=5;sync.Refresh(group,true);
        group._layoutItems[250].gameObject.SetActive(true);
        group._layoutItemIndexesUsed.Add(250);group._availableLayoutItemIndexes.Remove(250);
        Check(sync.Refresh(group,true)&&!group._layoutItems[250].gameObject.activeSelf&&group._layoutItemIndexesUsed.Count==5,
            "Forced post-refresh correction ignored stale visual/pool data at unchanged quantity.");
        var newLayout=new Il2CppSystem.Collections.Generic.List<InWorldLayoutItem>();newLayout.AddRange(group._layoutItems);group._layoutItems=newLayout;
        Check(sync.Refresh(group),"A native layout-list replacement was missed by the cache.");
        var rebound=new GameObject("ReboundManager").AddComponent<ItemInstanceManager>();rebound._itemsMap.Add(476,new(){Count=7,MaxCount=360});
        storage._itemInstanceManager=rebound;
        Check(sync.Refresh(group)&&group._layoutItems.Count(s=>s.gameObject.activeSelf)==7,"Native item-manager replacement was missed by the cache.");
        var foreign=new GameObject("ForeignHolder").AddComponent<InWorldLayoutItemGroup>();foreign._itemId=476;foreign._storage=storage;foreign._layoutItems=newLayout;
        Check(!sync.Refresh(foreign,true),"A foreign small-rock holder was modified.");
        group._itemId=430;Check(!sync.Refresh(group,true),"Skull Storage was modified.");
        group._itemId=393;Check(!sync.Refresh(group,true),"Vanilla rock holder was modified.");group._itemId=476;
        group._storage=null;Check(!sync.Refresh(group,true),"Missing storage was not handled.");group._storage=storage;
        group._layoutItems=new();Check(!sync.Refresh(group,true),"An incomplete native layout was modified.");group._layoutItems=newLayout;
        var writes=group._layoutItems.Sum(s=>s.gameObject.ActiveWrites);
        Check(!sync.Refresh(group)&&group._layoutItems.Sum(s=>s.gameObject.ActiveWrites)==writes,"Idle synchronization changed the models.");
        Check(rebound.GetItemCount(476)==7&&rebound._itemsMap[476].MaxCount==360&&group._layoutItems.Count==256,
            "Synchronization altered contents, capacity or physical slot count.");
        Console.WriteLine($"PASS {checks} production withdrawal regressions: stale native indexes, actual hidden roots, 360-to-zero withdrawal, overflow boundary, empty pile, frame/pose preservation, cache rebind and scope. Engine APIs are stand-ins.");
    }
}
