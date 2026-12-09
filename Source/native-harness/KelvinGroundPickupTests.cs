using PathologicalGames;
using SkullStorage;
using SkullStorage.Core;
using Sons.Ai.Vail;
using Sons.Ai.Vail.Inventory;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class KelvinGroundPickupTests
{
    internal static void Run()
    {
        var checks = 0;
        void Check(bool result, string reason)
        {
            ++checks;
            if (!result) throw new Exception(reason);
        }

        var centers = new[] { Vector3.zero };
        var sources = new KelvinRockSources();
        var discovery = new KelvinSmallRockDiscovery();

        void Reset()
        {
            Config.Init(); Config.KelvinSmallRockSearchMultiplier.Value = 1f;
            sources.Clear();
            Object.SceneComponents.Clear();
            Object.SceneQueries = 0;
            GreeblePlugin.Pool = null;
            PoolManager.Pools.Clear();
            WorldItemManager.Instance = null;
            VirtualPickupManager.Instance = null;
            SmallRockVisuals.Data = new ItemData { Id = 476, PickupPrefab = new GameObject("SmallRockPickup").transform };
            SmallRockVisuals.Data.PickupPrefab.gameObject.scene.Valid = false;
            TheForest.Utils.LocalPlayer.Transform = new GameObject("Player").transform;
            KelvinSmallRocks.ProductionSources = sources;
            KelvinSmallRocks.Enabled = true;
            Time.unscaledTime = 1;
            discovery = new KelvinSmallRockDiscovery();
        }
        (GameObject root, PickUp trigger) Rock(string name, int raw = 476, int instance = 0, bool sleeping = false)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector3(2, 0, 1);
            var child = new GameObject("PickupTrigger");
            child.transform.SetParent(root.transform, false);
            var pickup = child.AddComponent<PickUp>();
            pickup._itemId = raw;
            pickup._destroyTarget = root;
            if (instance != 0) pickup.ItemInstance = new ItemInstance { Id = instance };
            child.SetActive(!sleeping);
            return (root, pickup);
        }

        Reset();
        // Equivalent to the v0.4.2 trace: no eligible scatter/saved/virtual rows.
        var scatter = new GameObject("Greebles").AddComponent<SpawnPool>();
        GreeblePlugin.Pool = scatter;
        for (var i = 0; i < 202; ++i) scatter._spawned.Add(Rock("RockPickup", 393).root.transform);
        var pool = new GameObject("PickUps").AddComponent<SpawnPool>();
        PoolManager.Pools.Add(PickUp.PickupsPoolId, pool);
        var spawned = Rock("SmallRockPickup(Clone)002", 393, 476, sleeping: true);
        spawned.root.AddComponent<PoolLink>()._prefabPool = new PrefabPool { prefab = SmallRockVisuals.Data.PickupPrefab };
        var existingAi = spawned.root.AddComponent<VailPickup>();
        existingAi._itemType = "Rock";
        existingAi._root = spawned.trigger.transform;
        existingAi._pickupTransform = spawned.root.transform;
        var existingColliders = existingAi._colliders = new(0);
        pool._spawned.Add(spawned.root.transform);
        // No scene sweep needed for this case: the ordinary item pool alone must find it.
        discovery.Update(true, centers, hasNearbySource: true);
        sources.Prepare(true);
        Check(Object.SceneQueries == 0 && sources.Count == 1, "Console/world item in PickUps pool was missed or duplicated.");
        var ai = spawned.root.GetComponent<VailPickup>();
        var stimulus = spawned.root.GetComponentInChildren<RockPickupStimuli>(true);
        Check(ai != null && stimulus != null && sources.IsLooseTarget(ai), "Discovered rock did not reach the actual AI target registry.");
        Check(stimulus!.isActiveAndEnabled && stimulus.ReadyWhenEnabled && stimulus._target.Pointer == ai!.Pointer,
            "Target was inactive or wasn't fully configured when Vail could first see it.");
        Check(ai!._root.Pointer == spawned.root.transform.Pointer && ai._pickupTransform.Pointer == spawned.trigger.transform.Pointer &&
            ai._itemType == SmallRockKelvinRules.ItemType, "Native pickup is aimed at the trigger, another object or the wrong item type.");
        Check(!spawned.trigger.gameObject.activeSelf && spawned.trigger._itemId == 393 && spawned.trigger.ItemInstance!.Id == 476,
            "Advertising a real rock activated the sleeping player trigger or rewrote native identity.");
        Check(sources.HasNearby(centers) && sources.ForStimulus(stimulus.Pointer)?.Item.Pointer == spawned.trigger.Pointer,
            "A live nearby rock cannot be selected by identity.");
        sources.Advertise(false);
        Check(!stimulus.isActiveAndEnabled && spawned.root.activeSelf && !sources.HasNearby(centers), "Changing order hid the real item or left work active.");
        sources.Advertise(true);
        Check(stimulus.isActiveAndEnabled && sources.HasNearby(centers), "Giving Small Rocks again did not restore the target.");
        var marker = spawned.root.GetComponent<KelvinSmallRockSource>();
        marker.OnDisable();
        Check(sources.Count == 0 && !sources.IsLooseTarget(ai) && !stimulus.isActiveAndEnabled,
            "A retired world item remained collectible.");
        marker.OnEnable(); sources.Prepare(true);
        Check(sources.Count == 1 && spawned.root.GetComponentsInChildren<RockPickupStimuli>(true).Length == 1 &&
            sources.IsLooseTarget(ai), "Pooled reactivation duplicated the target or lost its sleeping child.");
        spawned.trigger.ItemInstance.Id = 393;
        sources.Observe(spawned.trigger);
        Check(sources.Count == 0 && !sources.IsLooseTarget(ai), "Pool reuse with another item ID retained a small-rock target.");
        Check(existingAi._itemType=="Rock" && existingAi._root.Pointer==spawned.trigger.transform.Pointer &&
            existingAi._pickupTransform.Pointer==spawned.root.transform.Pointer && ReferenceEquals(existingAi._colliders,existingColliders),
            "Pool reuse changed the original native AI attachment/collider settings.");

        Reset();
        var far = Rock("Far", 476);
        far.root.transform.position = new Vector3(100,0,0);
        var holder = new GameObject("SmallRockHolder");
        holder.AddComponent<InWorldLayoutItemGroup>();
        holder.AddComponent<StructureStorage>();
        var stored = Rock("Stored"); stored.root.transform.SetParent(holder.transform,false);
        var inventory = Rock("Inventory"); inventory.root.AddComponent<InventoryLayoutItemGroup>();
        var carried = Rock("Carried"); carried.root.AddComponent<VailActor>();
        var player = Rock("PlayerHeld"); player.root.transform.SetParent(TheForest.Utils.LocalPlayer.Transform,false);
        var removed = Rock("Removed"); removed.trigger._isCollected = true;
        var inactive = Rock("PooledInactive"); inactive.root.SetActive(false);
        var forbidden = Rock("Disabled"); forbidden.trigger._forceDisabled = true;
        var pending = Rock("DespawnRequested"); pending.trigger._pendingDestroyThroughBolt = true;
        var wrong = Rock("SmallRockPickup(Clone)", 476, 393);
        var namesake = Rock("SmallRockPickup(Clone)", 0);
        var hook = Rock("HangingItem"); hook.root.AddComponent<ItemHookPoint>();
        for (var i=0; i<50; ++i) Rock("WrongRock", 393);
        var unpooled = Rock("SmallRockPickup(Clone)", 0, 476, sleeping: true);
        unpooled.trigger._destroyTarget = null;
        var sleeper = Rock("AuthoredSource", 0, sleeping:true);
        sleeper.trigger._itemDataCached = new ItemData{Id=476};
        var visualId = Rock("PhysicalSource",0);
        visualId.trigger._itemRenderable = visualId.root.AddComponent<ItemRenderable>();
        visualId.trigger._itemRenderable.ItemId = 476;
        var poolOnly = Rock("PoolLinkIdentity",0,sleeping:true);
        poolOnly.root.AddComponent<PoolLink>()._prefabPool = new PrefabPool{prefab=SmallRockVisuals.Data.PickupPrefab};
        var nested = Rock("ArbitraryDecoration", 476, sleeping:true);
        nested.trigger._destroyTarget = null;
        var alternate = Rock("VirtualSwitcherRoot",476,sleeping:true);
        var switcher = alternate.root.AddComponent<VirtualPickupSwitcher>();
        alternate.trigger._destroyTarget=null;
        switcher._pickup=alternate.trigger;switcher._rootTransform=alternate.root.transform;
        var shared = new GameObject("SceneContainer");
        var one = Rock("One",476,sleeping:true); one.root.transform.SetParent(shared.transform,false); one.trigger._destroyTarget=shared;
        var two = Rock("Two",476,sleeping:true); two.root.transform.SetParent(shared.transform,false); two.trigger._destroyTarget=shared;
        Check(KelvinRockPickup.LooseRoot(one.trigger) == null && KelvinRockPickup.LooseRoot(two.trigger) == null,
            "A shared scene parent was selected for consumption.");
        discovery.Update(false, centers);
        Check(Object.SceneQueries==0 && sources.Count==0, "Scene polling ran while idle.");
        discovery.BeginOrder(); discovery.Update(true, centers);
        sources.Prepare(true);
        Check(Object.SceneQueries==1 && sources.Count==0, "Fallback did not use a bounded first processing slice.");
        for (var i=0;i<4;++i)
        {
            Time.unscaledTime += .25f;
            discovery.Update(true, centers, sources.HasNearby(centers));
            sources.Prepare(true);
        }
        var accepted = new[]{unpooled,sleeper,visualId,poolOnly,alternate};
        foreach(var valid in accepted)
        {
            var target=valid.root.GetComponent<VailPickup>();
            Check(target!=null && sources.IsLooseTarget(target) && target._root.Pointer==valid.root.transform.Pointer,
                $"Real source {valid.root.name} was missed or targeted by the wrong root.");
        }
        foreach(var invalid in new[]{far,stored,inventory,carried,player,removed,inactive,forbidden,pending,wrong,namesake,hook,nested,one,two})
            Check(invalid.root.GetComponentInChildren<RockPickupStimuli>(true)==null, $"Excluded source was advertised: {invalid.root.name}.");
        Check(sources.Count==accepted.Length && Object.SceneQueries==1, "Scene pass lost an item, double-counted, or repeated the snapshot.");
        Time.unscaledTime += 14;
        discovery.Update(true, centers, sources.HasNearby(centers));
        Check(Object.SceneQueries==1, "A completed scan reran while a live source was available.");

        Reset();
        discovery.Update(true,centers); sources.Prepare(true);
        var late = Rock("SmallRockPickup(Clone)007",476,sleeping:true);
        late.trigger._destroyTarget=null;
        discovery.BeginOrder(); Time.unscaledTime+=1; discovery.Update(true,centers); sources.Prepare(true);
        Check(Object.SceneQueries==1 && sources.Count==0, "Repeated order forced an expensive new snapshot.");
        Time.unscaledTime+=12; discovery.Update(true,centers); sources.Prepare(true);
        Check(Object.SceneQueries==2 && sources.Count==1, "A late unpooled spawn was missed after an initially empty search.");
        late.root.AddComponent<VailActor>();
        Check(!sources.IsLooseTarget(late.root.GetComponent<VailPickup>()) && !sources.HasNearby(centers),
            "A source which became carried after discovery still passed the actual pickup gate.");
        sources.Clear(); KelvinSmallRocks.ProductionSources=null;
        Check(sources.Count==0 && !late.root.GetComponentInChildren<RockPickupStimuli>(true).isActiveAndEnabled, "World exit retained an AI target.");
        Console.WriteLine($"PASS {checks} pickup pool/scene-to-Vail assertions with engine stand-ins: real identities, sleeping triggers, pre-existing and late spawns, bounded fallback, exclusions, initial activation, consumption root, pool reuse and cancellation.");
    }
}
