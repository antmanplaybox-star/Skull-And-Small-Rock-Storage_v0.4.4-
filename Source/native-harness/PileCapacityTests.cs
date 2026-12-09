using SkullStorage;
using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;

internal static class PileCapacityTests
{
    internal static void Run()
    {
        var checks=0;void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
        var profile=ApprovedSmallRockSockets.Load();var session=new RockSocketSession(profile.Sources,profile);
        var root=new GameObject("CompletedSmallRockStorage");var holder=root.AddComponent<SmallRockStorageHolder>();
        var frame=new GameObject("Renderables");frame.transform.SetParent(root.transform,false);
        var groupGo=new GameObject("RockLayoutGroup");groupGo.transform.SetParent(root.transform,false);var group=groupGo.AddComponent<InWorldLayoutItemGroup>();
        var manager=root.AddComponent<ItemInstanceManager>();manager._itemsMap.Add(476,new(){Count=350,MaxCount=17});
        var storage=root.AddComponent<StructureStorage>();storage._itemInstanceManager=manager;group._storage=storage;
        var mesh=new Mesh{name="NativeSmallRock",vertexCount=24};var material=new Material{name="NativeRock"};
        var originals=new Dictionary<string,InWorldLayoutItem>(StringComparer.Ordinal);
        foreach(var source in profile.Sources)
        {
            var name=source.SlotPath.Split('/')[^1].Split(':',2)[1];var go=new GameObject(name);go.transform.SetParent(groupGo.transform,false);go.SetActive(false);
            go.transform.localPosition=StorageTransforms.Vector(source.OriginalPosition);go.transform.localRotation=new(source.OriginalRotation.X,source.OriginalRotation.Y,source.OriginalRotation.Z,source.OriginalRotation.W);go.transform.localScale=StorageTransforms.Vector(source.OriginalScale);
            var slot=go.AddComponent<InWorldLayoutItem>();go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{material};
            originals.Add(source.Key,slot);group._layoutItems.Add(slot);group._availableLayoutItemIndexes.Add(group._layoutItems.Count-1);
        }
        var binding=new RockSocketBinding(holder,originals,new(){{profile.Sources[0].GroupKey,group}});binding.Apply(session);
        Check(group._layoutItems.Count==256&&binding.Slots.Count==256&&group.GetComponentsInChildren<InWorldLayoutItem>(true).Length==256,"Native setup created hidden extra slots/models beyond 256.");
        Check(group._maxAmount==360&&manager._itemsMap[476].MaxCount==360&&manager.GetItemCount(476)==350,"Baked setup failed to preserve loaded overflow contents with the 360 quota.");
        Check(!group._isOneToOneCollection,"Non-unique visual mapping was not selected.");
        Check(group._availableLayoutItemIndexes.Count==256&&group._layoutItemIndexesUsed.Count==0,"Initial native index pools are outside the 256-slot domain.");
        foreach(var socket in profile.Sockets)
        {
            var native=binding.Slots[socket.Id];var source=profile.Sources.Single(s=>s.Key==socket.SourceKey);
            var expected=StorageTransforms.Vector(new(source.OriginalPosition.X+socket.PositionOffset.X,source.OriginalPosition.Y+socket.PositionOffset.Y,source.OriginalPosition.Z+socket.PositionOffset.Z));
            Check((native.transform.localPosition-expected).sqrMagnitude<1e-10f,"Production setup changed an approved rock position.");
        }
        var occupied=0;var sync=new SmallRockPileSync();
        foreach(var count in Enumerable.Range(0,361).Concat(Enumerable.Range(0,361).Reverse()))
        {
            manager._itemsMap[476].Count=count;
            var current=-99;var target=-99;
            Check(SmallRockPileCounts.Apply(group,ref current,ref target),"The real count hook skipped custom Small Rock Storage.");
            Check(current==occupied&&target==Math.Min(count,256),"The real count hook uses scaled storage quantity or exceeds visual slots.");
            Check(manager.GetItemCount(476)==count&&manager._itemsMap[476].MaxCount==360,"Visual calculation changed inventory data.");
            // Execute the production visual reconciler rather than assuming
            // native index changes necessarily toggle the model roots.
            Check(sync.Refresh(group,true),"The production pile reconciler skipped a completed holder.");
            Check(group._layoutItems.Select((slot,i)=>slot.gameObject.activeSelf==(i<target)).All(ok=>ok),"Visible rock roots do not match the actual stored count.");
            Check(group._layoutItemIndexesUsed.SequenceEqual(Enumerable.Range(0,target))&&
                group._availableLayoutItemIndexes.SequenceEqual(Enumerable.Range(target,256-target)),"Native pools disagree with the actual visible roots.");
            var writes=group._layoutItems.Sum(slot=>slot.gameObject.ActiveWrites);
            Check(!sync.Refresh(group)&&group._layoutItems.Sum(slot=>slot.gameObject.ActiveWrites)==writes,"Idle frames retoggled or rescanned the pile.");
            occupied=target;
        }
        var vanilla=new GameObject("VanillaRockHolder");var vanillaGroup=vanilla.AddComponent<InWorldLayoutItemGroup>();vanillaGroup._itemId=393;
        var a=7;var b=9;Check(!SmallRockPileCounts.Apply(vanillaGroup,ref a,ref b)&&a==7&&b==9,"Vanilla holder visual counts were overridden.");
        group._itemId=430;Check(!SmallRockPileCounts.Apply(group,ref a,ref b)&&a==7&&b==9,"Skull/foreign-item counts were overridden.");group._itemId=476;
        var before=group.GetComponentsInChildren<InWorldLayoutItem>(true).Length;binding.Apply(session);
        Check(group.GetComponentsInChildren<InWorldLayoutItem>(true).Length==before,"Repeated native setup grows the visual pile.");
        Console.WriteLine($"PASS {checks} production baked-layout/visible-pile assertions: 256 actual roots, 360 quota, every fill/withdraw boundary, actual activation/deactivation, exact positions and idle caching. Engine APIs are stand-ins.");
    }
}
