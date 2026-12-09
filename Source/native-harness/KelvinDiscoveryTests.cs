using SkullStorage;
using Sons.Gameplay;
using Sons.Inventory;
using UnityEngine;

internal static class KelvinDiscoveryTests
{
    internal static void Run()
    {
        var checks=0;void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
        var centers=new[]{Vector3.zero};
        void Reset()
        {
            Config.Init(); Config.KelvinSmallRockSearchMultiplier.Value = 1f;
            GreeblePlugin.Pool=null;WorldItemManager.Instance=null;VirtualPickupManager.Instance=null;
            PathologicalGames.PoolManager.Pools.Clear();UnityEngine.Object.SceneComponents.Clear();UnityEngine.Object.SceneQueries=0;
            KelvinSmallRocks.ProductionSources=null;SmallRockVisuals.Data=null;
            KelvinSmallRocks.Tracked.Clear();KelvinSmallRocks.TrackCalls=KelvinSmallRocks.Reports=0;
            KelvinSmallRocks.ThrowOnTrack=KelvinSmallRocks.ThrowOnUntrack=false;
            Time.unscaledTime=1;TheForest.Utils.LocalPlayer.Transform=new GameObject("Viewer").transform;
        }
        PickUp Pickup(string name,int id,Vector3 position)
        {var root=new GameObject(name);root.transform.position=position;var p=root.AddComponent<PickUp>();p._itemId=id;return p;}
        VirtualPickup Proxy(int id,Vector3 position)
        {
            var root=new GameObject("ExistingVirtualPickup");root.transform.position=position;
            var p=root.AddComponent<VirtualPickup>();p._itemIdCached=id;p._itemInstance=new(){Id=id};return p;
        }
        Reset();GreeblePlugin.Pool=new();
        var existing=new List<PickUp>();
        for(var i=0;i<20;i++){var p=Pickup("PreExistingSmallRock"+i,476,new(i,0,0));p.enabled=false;existing.Add(p);GreeblePlugin.Pool._spawned.Add(p.transform);}
        var discovery=new KelvinSmallRockDiscovery();discovery.Update(false,centers);
        Check(KelvinSmallRocks.TrackCalls==0,"Idle commands scanned/registered pickups.");
        discovery.Update(true,Array.Empty<Vector3>());
        Check(KelvinSmallRocks.TrackCalls==0,"Discovery ran without a live Kelvin location.");
        discovery.Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.TrackCalls==8&&KelvinSmallRocks.Tracked.Count==8,"Existing pooled pickups were missed or per-pass budget exceeded.");
        Check(existing.Take(8).All(p=>KelvinSmallRocks.Tracked.Contains(p.Pointer)),"Pre-existing pickup components missed by enable hooks were not found.");
        discovery.Update(true,centers,hasNearbySource:true);Check(KelvinSmallRocks.TrackCalls==8,"Discovery rescanned before its interval elapsed.");
        Time.unscaledTime+=.25f;discovery.Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.TrackCalls==16,"Pool cursor did not advance through a bounded batch.");
        Time.unscaledTime+=.25f;discovery.Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.Tracked.Count==20&&KelvinSmallRocks.TrackCalls==24,"Pool cursor did not wrap or discover all existing small rocks.");

        Reset();GreeblePlugin.Pool=new();
        var valid=Pickup("ValidSmallRock",476,new(2,0,0));var wrong=Pickup("NormalRock",393,new(2,0,0));
        var stored=Pickup("StoredSmallRock",476,new(2,0,0));var holder=new GameObject("Holder");holder.AddComponent<InWorldLayoutItemGroup>();stored.transform.SetParent(holder.transform,true);
        var hidden=Pickup("InactiveSmallRock",476,new(2,0,0));hidden.gameObject.SetActive(false);
        var collected=Pickup("CollectedSmallRock",476,new(2,0,0));collected._isCollected=true;
        var far=Pickup("DistantSmallRock",476,new(100,0,0));
        foreach(var p in new[]{valid,wrong,stored,hidden,collected,far})GreeblePlugin.Pool._spawned.Add(p.transform);
        new KelvinSmallRockDiscovery().Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.Tracked.SetEquals(new[]{valid.Pointer}),"Wrong, stored, inactive, collected or distant pickup was advertised.");

        Reset();WorldItemManager.Instance=new GameObject("WorldItemManager").AddComponent<WorldItemManager>();
        var authored=Pickup("PreLoadedSceneSmallRock",476,new(3,0,0));var saver=authored.gameObject.AddComponent<WorldItemSaver>();saver._pickUpComponent=authored;
        WorldItemManager.Instance._worldItems.Add(saver);
        var fallback=Pickup("SceneSmallRockWithoutCachedPickup",476,new(4,0,0));var saver2=fallback.gameObject.AddComponent<WorldItemSaver>();saver2._itemState=new(){ItemId=476};
        WorldItemManager.Instance._worldItems.Add(saver2);
        new KelvinSmallRockDiscovery().Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.Tracked.SetEquals(new[]{authored.Pointer,fallback.Pointer}),"Saved-world registry or uncached-pickup fallback was missed.");

        Reset();VirtualPickupManager.Instance=new GameObject("VirtualPickupManager").AddComponent<VirtualPickupManager>();
        var real=Pickup("RealSmallRockInVirtualManager",476,new(5,0,0));var switcher=real.gameObject.AddComponent<VirtualPickupSwitcher>();switcher._pickup=real;
        VirtualPickupManager.Instance._virtualPickupSwitcherInstances.Add(476,new(){switcher});
        new KelvinSmallRockDiscovery().Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.Tracked.Contains(real.Pointer),"Existing real pickup in virtual-manager registry was missed.");

        var virtuals=new Il2CppSystem.Collections.Generic.List<VirtualPickup>{Proxy(476,new(2,0,0)),Proxy(476,new(3,0,0))};
        VirtualPickupManager.Instance._virtualPickupInstances.Add(476,virtuals);
        discovery=new();discovery.Update(true,centers,hasNearbySource:true);
        Check(virtuals.Sum(p=>p.Activations)==1,"Virtual activation skipped a nearby stock resource or exceeded one request per pass.");
        Time.unscaledTime+=.25f;discovery.Update(true,centers,hasNearbySource:true);
        Check(virtuals.Sum(p=>p.Activations)==2,"Next stock virtual source was not activated.");
        Time.unscaledTime+=.25f;discovery.Update(true,centers,hasNearbySource:true);
        Check(virtuals.Sum(p=>p.Activations)==2,"An already-repooled virtual source was activated twice.");

        Reset();VirtualPickupManager.Instance=new GameObject("VirtualPickupManager").AddComponent<VirtualPickupManager>();
        var blocked=Proxy(476,new(20,0,0));blocked.CanActivate=false;
        var wrongProxy=Proxy(393,new(1,0,0));var distant=Proxy(476,new(100,0,0));
        VirtualPickupManager.Instance._virtualPickupInstances.Add(476,new(){blocked,wrongProxy,distant});
        discovery=new();discovery.Update(true,centers,hasNearbySource:true);
        Check(blocked.Activations==0&&blocked.RefreshChecks==1&&blocked.Radius==10&&blocked.ActiveRadius==8,"Native activation rejection was bypassed or temporary distances were not restored.");
        Check(wrongProxy.RefreshChecks==0&&distant.RefreshChecks==0,"Wrong/distant virtual resource was activated.");
        blocked.CanActivate=true;blocked.ThrowOnRefresh=true;Time.unscaledTime+=.25f;discovery.Update(true,centers,hasNearbySource:true);
        Check(KelvinSmallRocks.Reports==1&&blocked.Radius==10&&blocked.ActiveRadius==8,"Managed activation failure escaped or left temporary range changes.");
        blocked.ThrowOnRefresh=false;blocked.OnRefresh=p=>{p._itemIdCached=640;p._itemInstance=new(){Id=640};p.Radius=777;p.ActiveRadius=778;};
        Time.unscaledTime+=.25f;discovery.Update(true,centers,hasNearbySource:true);
        Check(blocked._itemIdCached==640&&blocked.Radius==777&&blocked.ActiveRadius==778,"Reused proxy was modified after activation changed its resource identity.");
        Check(wrong._itemId==393&&stored._itemId==476&&existing.Count==20,"Discovery changed item identity or constructed substitute resources.");
        Console.WriteLine($"PASS {checks} production pickup discovery regressions: pre-existing/disabled pickups, scan budgets, source scope, scene/virtual registries, native activation rejection, pooling reuse and no duplicate activation. Engine APIs are stand-ins.");
    }
}
