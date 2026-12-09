using SkullStorage;
using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;

internal static class RockSocketBindingTests
{
    internal static void Run()
    {
        var checks=0;void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
        var holderGo=new GameObject("OwnedSmallRockHolder");var holder=holderGo.AddComponent<SmallRockStorageHolder>();
        var groupGo=new GameObject("RockLayoutGroup");groupGo.transform.SetParent(holderGo.transform,false);
        var group=groupGo.AddComponent<InWorldLayoutItemGroup>();var storage=holderGo.AddComponent<StructureStorage>();var inventory=holderGo.AddComponent<ItemInstanceManager>();
        storage._itemInstanceManager=inventory;group._storage=storage;
        inventory._itemsMap.Add(476,new(){Count=17,MaxCount=17});inventory._itemsMap.Add(393,new(){Count=3,MaxCount=17});
        var sources=new List<RockSocketSource>();var native=new Dictionary<string,InWorldLayoutItem>(StringComparer.Ordinal);
        var mesh=new Mesh{vertexCount=24,name="SmallRockMesh"};var material=new Material{name="NativeRock"};
        for(var i=0;i<17;i++)
        {
            var go=new GameObject("NativeSocket_"+i);go.transform.SetParent(groupGo.transform,false);go.transform.localPosition=new(i*.02f,.25f,0);
            var slot=go.AddComponent<InWorldLayoutItem>();slot._ItemInstance_k__BackingField=new(){Id=476};
            var pickup=go.AddComponent<Sons.Gameplay.PickUp>();pickup._itemId=476;pickup.ItemInstance=slot._ItemInstance_k__BackingField;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{material};
            var key="native-"+i;native.Add(key,slot);group._layoutItems.Add(slot);group._layoutItemIndexesUsed.Add(i);
            sources.Add(new(){Key=key,GroupKey="group",SlotPath="slot/"+i,ParentPath="group",NativeIndex=i,OriginalCapacity=17,
                OriginalPosition=new(i*.02f,.25f,0),OriginalRotation=new(),OriginalScale=new(1,1,1)});
        }
        var groups=new Dictionary<string,InWorldLayoutItemGroup>{{"group",group}};
        var session=new RockSocketSession(sources);var binding=new RockSocketBinding(holder,native,groups);binding.Apply(session);
        Check(group._layoutItems.Count==17&&group._maxAmount==360&&inventory._itemsMap[476].MaxCount==360,"Baseline binding did not install the 360-item limit.");
        var sourceInstance=native["native-4"]._ItemInstance_k__BackingField;
        var pose=session.Get("original-4")!;pose.PositionOffset=new(.1f,.2f,.3f);pose.RotationOffset=new(15,30,45);pose.Scale=new(.5f,1.5f,2);session.Set(pose);
        var id=session.Duplicate(pose.Id)!;binding.Apply(session);
        Check(group._maxAmount==360&&group._layoutItems.Count==18&&inventory._itemsMap[476].MaxCount==360,"Production adapter did not expand real native quota and socket list together.");
        Check(inventory.GetItemCount(476)==17&&inventory._itemsMap[393].Count==3&&inventory._itemsMap[393].MaxCount==17,"Expansion changed item counts or another item's limit.");
        Check(group._availableLayoutItemIndexes.SequenceEqual(new[]{17})&&group._layoutItemIndexesUsed.SequenceEqual(Enumerable.Range(0,17)),"Full holder's existing index state was lost.");
        var added=binding.Slots[id];Check(added.name==RockSocketBinding.AddedPrefix+id&&added.transform.parent.Pointer==native[pose.SourceKey].transform.parent.Pointer,"New socket has wrong identity/parent.");
        Check(added._ItemInstance_k__BackingField==null&&!added._isInitialized&&ReferenceEquals(native[pose.SourceKey]._ItemInstance_k__BackingField,sourceInstance),"Cloning copied a stored item instance or modified its source.");
        Check(added.GetComponent<Sons.Gameplay.PickUp>()!.ItemInstance==null&&ReferenceEquals(native[pose.SourceKey].GetComponent<Sons.Gameplay.PickUp>()!.ItemInstance,sourceInstance),"Cloned pickup kept a reference to a stored item.");
        Check(!added.gameObject.activeSelf&&native.Values.All(s=>s.gameObject.activeSelf),"Creating a socket fabricated an active stored item.");
        Check(ReferenceEquals(added.GetComponent<MeshFilter>()!.sharedMesh,mesh)&&ReferenceEquals(added.GetComponent<MeshRenderer>()!.sharedMaterials[0],material),"Source mesh/material assets were changed.");
        var expected=new Vector3(.08f+.1f,.25f+.2f,.3f);
        Check((added.transform.localPosition-expected).sqrMagnitude<1e-10f&&added.transform.localRotation==Quaternion.Euler(new(15,30,45))&&added.transform.localScale==new Vector3(.5f,1.5f,2),"Added socket lost its transformed pose.");
        var layout=group._layoutItems;binding.Apply(session);
        Check(ReferenceEquals(layout,group._layoutItems)&&group.GetComponentsInChildren<InWorldLayoutItem>(true).Length==18,"Repeated application duplicated sockets or replaced a stable list.");
        // Rebinding an instantiated/streamed holder must reuse persisted IDs.
        var rebound=new RockSocketBinding(holder,native,groups);rebound.Apply(session);
        Check(ReferenceEquals(rebound.Slots[id],added)&&group.GetComponentsInChildren<InWorldLayoutItem>(true).Length==18,"Rebinding created another copy of an existing socket.");
        inventory._itemsMap[476].Count=18;group._layoutItemIndexesUsed.Add(17);group._availableLayoutItemIndexes.Clear();
        var second=session.Duplicate(id)!;rebound.Apply(session);
        Check(group._maxAmount==360&&inventory._itemsMap[476].MaxCount==360&&inventory.GetItemCount(476)==18,"Growing a filled expanded holder lost stored contents.");
        Check(group._availableLayoutItemIndexes.SequenceEqual(new[]{18})&&group._layoutItemIndexesUsed.Count==18,"Second expansion used an occupied index.");
        var copy=rebound.Slots[second];Check(copy.transform.parent.Pointer==native[pose.SourceKey].transform.parent.Pointer,"Duplicate-of-duplicate nested sockets or compounded its transform.");
        var moved=session.Get(second)!;moved.PositionOffset=new(-.2f,.15f,.4f);session.Set(moved);rebound.Apply(session);
        Check((copy.transform.localPosition-new Vector3(.08f-.2f,.25f+.15f,.4f)).sqrMagnitude<1e-10f,"Moving a duplicated socket compounded offsets.");
        Check(inventory.GetItemCount(476)==18&&group._layoutItems.Count==19,"Moving changed capacity or items.");
        rebound.RefreshNative();Check(group.Refreshes==1&&!group._allowRandomSpawnRotation,"Native layout refresh/random rotation state was not updated.");
        var restored=new RockSocketSession(sources,session.Snapshot());var restoredBinding=new RockSocketBinding(holder,native,groups);restoredBinding.Apply(restored);
        Check(restored.Capacity==19&&group._layoutItems.Count==19&&ReferenceEquals(restoredBinding.Slots[second],copy),"Profile reload lost expansion or stable native IDs.");
        // Quota creation and resizing preserve existing data, including counts
        // loaded before the editor finishes attaching its layout.
        var other=new GameObject("OtherManager").AddComponent<ItemInstanceManager>();other._itemsMap.Add(393,new(){Count=8,MaxCount=17});
        SmallRockQuota.Configure(other,42);Check(other._itemsMap[476].MaxCount==42&&other.GetItemCount(476)==0&&other.GetItemCount(393)==8,"Creating a missing small-rock quota changed existing items.");
        other._itemsMap[476].Count=35;SmallRockQuota.Configure(other,50);Check(other.GetItemCount(476)==35&&other._itemsMap[476].MaxCount==50,"Resizing quota reset loaded items.");
        Console.WriteLine($"PASS {checks} production socket-assembly/native-quota assertions: fixed 360-item capacity with existing socket growth, existing inventory preservation, available indexes, inactive instance-free clones, transform independence, stable rebind/reload and native refresh. Engine APIs are stand-ins.");
    }
}
