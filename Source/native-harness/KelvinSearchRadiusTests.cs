using Il2CppInterop.Runtime;
using SkullStorage;
using SkullStorage.Core;
using Sons.Ai.Vail;
using Sons.Ai.Vail.StimuliQueries;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;
using UnityEngine;

internal static class KelvinSearchRadiusTests
{
    internal static void Run()
    {
        var checks = 0;
        void Check(bool result, string reason) { checks++; if (!result) throw new Exception(reason); }
        Config.Init();
        KelvinSmallRocks.Enabled = true;
        var actor = new GameObject("Kelvin").AddComponent<VailActor>();
        var otherActor = new GameObject("Other actor").AddComponent<VailActor>();
        KelvinSmallRocks.SmallSearchActor = actor;
        var robby = new Robby { _actor = actor };
        var rockType = Il2CppType.Of<RockPickupStimuli>();
        var holderType = Il2CppType.Of<ItemHolderStimuli>();
        var unrelatedType = Il2CppType.Of<PickUp>();
        var query = new StimuliQueryTargetMonoBehaviour { _stimuliType = rockType };
        var centers = new[] { Vector3.zero };

        Check(Config.SearchMultiplier == 4f && Config.KelvinSmallRockSearchMultiplier.Min == 1f &&
            Config.KelvinSmallRockSearchMultiplier.Max == 20f, "The visible setting lost its 4x default or limits.");
        Check(KelvinSmallRockDiscovery.Near(new(160, 0, 0), centers) &&
            !KelvinSmallRockDiscovery.Near(new(160.1f, 0, 0), centers), "Discovery does not use a 160m radius at 4x.");

        KelvinSmallRocks.ProductionSources = null;
        KelvinSmallRocks.Tracked.Clear();
        GreeblePlugin.Pool = new GameObject("Ground pool").AddComponent<PathologicalGames.SpawnPool>();
        PathologicalGames.PoolManager.Pools.Clear();
        Sons.Inventory.WorldItemManager.Instance = null;
        VirtualPickupManager.Instance = null;
        SmallRockVisuals.Data = null;
        PickUp GroundRock(string name, int id, float x)
        {
            var root = new GameObject(name); root.transform.position = new(x, 0, 0);
            var pickup = root.AddComponent<PickUp>(); pickup._itemId = id;
            GreeblePlugin.Pool._spawned.Add(root.transform);
            return pickup;
        }
        var expandedRock = GroundRock("SmallRockPickup(Clone)", 476, 120f);
        GroundRock("SmallRockPickup(Clone)", 476, 161f);
        GroundRock("RockPickup(Clone)", 393, 120f);
        Time.unscaledTime = 1f;
        new KelvinSmallRockDiscovery().Update(true, centers, true);
        Check(KelvinSmallRocks.Tracked.SetEquals(new[] { expandedRock.Pointer }),
            "The expanded pool search missed the distant small rock or included an out-of-range or different resource.");

        var proxy = new GameObject("Virtual small rock").AddComponent<VirtualPickup>();
        proxy.transform.position = new(150f, 0, 0); proxy._itemIdCached = 476;
        proxy._itemInstance = new() { Id = 476 };
        proxy.OnRefresh = _ => { };
        TheForest.Utils.LocalPlayer.Transform = new GameObject("Viewer").transform;
        VirtualPickupManager.Instance = new GameObject("Virtual manager").AddComponent<VirtualPickupManager>();
        VirtualPickupManager.Instance._virtualPickupInstances.Add(476, new() { proxy });
        new KelvinSmallRockDiscovery().Update(true, centers, true);
        Check(proxy.Activations == 1 && proxy.Radius == 10f && proxy.ActiveRadius == 8f,
            "Virtual resources within the expanded search stayed limited to the earlier viewer radius or retained temporary settings.");

        var radius = 30f;
        using (KelvinSmallRockSearch.BeginQuery(query, actor, ref radius))
        {
            Check(radius == 120f, "The native pickup query was not extended by exactly 4x.");
            var near = 15f; KelvinSmallRockSearch.ActorDistance(actor, ref near);
            Check(near == 60f, "The native near-distance limit still prevents the expanded search.");
            var nestedRadius = radius;
            using (KelvinSmallRockSearch.BeginActorSearch(actor, rockType, ref nestedRadius))
                Check(nestedRadius == 120f, "Nested native query paths multiplied the same radius twice.");
            var otherDistance = 15f; KelvinSmallRockSearch.ActorDistance(otherActor, ref otherDistance);
            Check(otherDistance == 15f, "The search scope changed a different actor's distances.");
            var unrelatedRadius = 30f;
            using (KelvinSmallRockSearch.BeginQuery(new() { _stimuliType = unrelatedType }, actor, ref unrelatedRadius))
            {
                var distance = 15f; KelvinSmallRockSearch.ActorDistance(actor, ref distance);
                Check(unrelatedRadius == 30f && distance == 15f, "An unrelated nested query inherited the Small Rocks multiplier.");
            }
            var restored = 15f; KelvinSmallRockSearch.ActorDistance(actor, ref restored);
            Check(restored == 60f, "The enclosing search context was not restored.");
        }
        var outsideDistance = 15f; KelvinSmallRockSearch.ActorDistance(actor, ref outsideDistance);
        Check(outsideDistance == 15f, "A completed query left a native actor distance extended.");

        radius = -1f;
        using (KelvinSmallRockSearch.BeginQuery(query, actor, ref radius))
        {
            var far = 40f; KelvinSmallRockSearch.ActorDistance(actor, ref far);
            Check(radius == -1f && far == 160f, "Native default-range sentinel handling lost the extended range.");
        }
        radius = 50f;
        using (KelvinSmallRockSearch.BeginQuery(new() { _stimuliType = holderType }, actor, ref radius))
            Check(radius == 200f, "Native holder queries did not receive the same multiplier.");

        using (KelvinSmallRockSearch.BeginHolders(robby, SmallRockKelvinRules.ItemType, false))
        {
            radius = 100f;
            using (KelvinSmallRockSearch.BeginHolderRadius(ref radius))
            {
                Check(radius == 400f, "The holder registry search radius was not extended.");
                var inner = radius;
                using (KelvinSmallRockSearch.BeginHolderRadius(ref inner))
                    Check(inner == 400f, "Nested holder registry searches compounded the multiplier.");
            }
            var anotherPass = 100f;
            using (KelvinSmallRockSearch.BeginHolderRadius(ref anotherPass))
                Check(anotherPass == 400f, "A second holder pass retained the first pass's range state.");
        }
        foreach (var item in new[] { "Stick", SmallRockKelvinRules.LongStickOrderType, "Rock", "Log", "Stone" })
        {
            using (KelvinSmallRockSearch.BeginHolders(robby, item, false))
            {
                radius = 100f;
                using (KelvinSmallRockSearch.BeginHolderRadius(ref radius))
                    Check(radius == 100f, "A different resource holder search changed range.");
            }
        }
        using (KelvinSmallRockSearch.BeginHolders(robby, SmallRockKelvinRules.ItemType, true))
        {
            radius = 100f;
            using (KelvinSmallRockSearch.BeginHolderRadius(ref radius))
                Check(radius == 100f, "A log sled search inherited the small-rock holder range.");
        }

        try
        {
            radius = 40f;
            using (KelvinSmallRockSearch.BeginQuery(query, actor, ref radius))
                throw new InvalidOperationException("Injected native query failure");
        }
        catch (InvalidOperationException) { }
        outsideDistance = 15f; KelvinSmallRockSearch.ActorDistance(actor, ref outsideDistance);
        Check(outsideDistance == 15f, "A failed search leaked its range scope.");

        KelvinSmallRocks.SmallSearchActor = null;
        radius = 40f;
        using (KelvinSmallRockSearch.BeginQuery(query, actor, ref radius))
        {
            var distance = 15f; KelvinSmallRockSearch.ActorDistance(actor, ref distance);
            Check(radius == 40f && distance == 15f, "Cancelling Small Rocks left the previous command's range active.");
        }
        KelvinSmallRocks.SmallSearchActor = actor;
        Config.KelvinSmallRockSearchMultiplier.Value = 1f;
        radius = 40f;
        using (KelvinSmallRockSearch.BeginQuery(query, actor, ref radius))
            Check(radius == 40f && !KelvinSmallRockDiscovery.Near(new(40.1f, 0, 0), centers), "1x did not restore the previous radii.");
        Config.KelvinSmallRockSearchMultiplier.Value = 5f;
        radius = 40f;
        using (KelvinSmallRockSearch.BeginActorSearch(actor, rockType, ref radius))
            Check(radius == 200f && KelvinSmallRockDiscovery.Near(new(200, 0, 0), centers), "A live settings change did not reach native and discovery searches together.");
        Config.KelvinSmallRockSearchMultiplier.Value = float.NaN;
        Check(Config.SearchMultiplier == 4f, "An invalid saved setting did not recover to the default.");
        Config.KelvinSmallRockSearchMultiplier.Value = 0f;
        Check(Config.SearchMultiplier == 1f, "The configured minimum was not enforced.");
        Config.KelvinSmallRockSearchMultiplier.Value = 100f;
        Check(Config.SearchMultiplier == 20f, "The configured maximum was not enforced.");
        Config.Init();
        KelvinSmallRocks.SmallSearchActor = null;
        Console.WriteLine($"PASS {checks} production search-radius assertions with engine stand-ins covering 4x defaults, native pickup and holder queries, nested calls, actor/resource isolation, order cancellation, exception cleanup and live setting changes.");
    }
}
