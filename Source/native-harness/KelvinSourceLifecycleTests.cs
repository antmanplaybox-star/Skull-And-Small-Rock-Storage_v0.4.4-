using SkullStorage;
using Sons.Gameplay;
using UnityEngine;

internal static class KelvinSourceLifecycleTests
{
    internal static void Run()
    {
        var checks=0;void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
        KelvinSmallRocks.Tracked.Clear();KelvinSmallRocks.TrackCalls=KelvinSmallRocks.UntrackCalls=KelvinSmallRocks.Reports=0;
        var root=new GameObject("LooseSmallRock");var pickup=root.AddComponent<PickUp>();pickup._itemId=476;
        var source=new KelvinSmallRockSource(new IntPtr(1)){gameObject=root};
        KelvinSmallRocks.Enabled=false;source.OnEnable();
        Check(KelvinSmallRocks.TrackCalls==0,"Source activation ran outside a world session.");
        KelvinSmallRocks.Enabled=true;source.OnEnable();
        Check(KelvinSmallRocks.Tracked.Contains(pickup.Pointer)&&KelvinSmallRocks.TrackCalls==1,"Own activation did not register its local pickup.");
        source.OnDisable();
        Check(!KelvinSmallRocks.Tracked.Contains(pickup.Pointer)&&KelvinSmallRocks.UntrackCalls==1,"Pool disable did not remove the source.");
        source.OnDestroy();
        Check(KelvinSmallRocks.Tracked.Count==0&&KelvinSmallRocks.UntrackCalls==2,"Repeated disable/destroy cleanup was not safe.");
        source.OnEnable();
        Check(KelvinSmallRocks.Tracked.Count==1&&KelvinSmallRocks.TrackCalls==2,"Pooled source reuse was not registered.");
        KelvinSmallRocks.Enabled=false;source.OnDisable();
        Check(KelvinSmallRocks.Tracked.Count==0,"World-exit cleanup depended on an active session.");
        var empty=new KelvinSmallRockSource(new IntPtr(2)){gameObject=new GameObject("NoPickup")};
        KelvinSmallRocks.Enabled=true;empty.OnEnable();empty.OnDisable();empty.OnDestroy();
        Check(KelvinSmallRocks.TrackCalls==2&&KelvinSmallRocks.Reports==0,"Missing local pickup caused an invalid callback.");
        KelvinSmallRocks.ThrowOnTrack=true;source.OnEnable();KelvinSmallRocks.ThrowOnTrack=false;
        Check(KelvinSmallRocks.Reports==1,"Managed activation failure escaped its own Unity callback.");
        KelvinSmallRocks.ThrowOnUntrack=true;source.OnDisable();KelvinSmallRocks.ThrowOnUntrack=false;
        Check(KelvinSmallRocks.Reports==2,"Managed cleanup failure escaped its own Unity callback.");
        Check(root.activeSelf&&pickup._itemId==476,"Source lifecycle changed pickup identity or visibility.");
        Console.WriteLine($"PASS {checks} production own-source lifecycle assertions: activation, disabled session, pooled reuse, idempotent cleanup, missing pickup and managed error containment. Engine APIs are stand-ins.");
    }
}
