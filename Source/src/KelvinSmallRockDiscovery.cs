using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using PathologicalGames;
using SkullStorage.Core;
using Sons.Gameplay;
using Sons.Inventory;
using TheForest.Utils;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkullStorage;

internal sealed class KelvinSmallRockDiscovery
{
    private const int Budget = 8;
    private const int SceneBudget = 32;
    private const float Interval = 0.25f;
    private const float SceneRetry = 12f;
    private int _scatterCursor, _pickupCursor, _worldCursor, _switchCursor, _virtualCursor;
    private int _scatterCount, _pickupCount, _worldCount, _switchCount, _virtualCount, _eligible, _activationRequests;
    private int _sceneCursor, _sceneCount, _sceneMatches, _sceneNearby, _reports, _completedReports, _rejectionReports;
    private float _next, _nextReport, _nextSnapshot;
    private Il2CppReferenceArray<Object>? _snapshot;

    internal void BeginOrder()
    {
        _next = _nextReport = 0;
        _reports = _completedReports = _rejectionReports = 0;
        // A repeated order starts a fresh diagnostic window, but can't force
        // another native snapshot ahead of its cooldown or discard a pass in progress.
    }

    internal void Update(bool active, IReadOnlyList<Vector3> centers, bool hasNearbySource = false)
    {
        if (!active || centers.Count == 0 || Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + Interval;
        try
        {
            var pool = GreeblePlugin.Pool;
            _scatterCount = InspectPool(pool, ref _scatterCursor, centers);
            var pools = PoolManager.Pools;
            _pickupCount = pools != null && pools.TryGetValue(PickUp.PickupsPoolId, out var pickupPool)
                ? InspectPool(pickupPool, ref _pickupCursor, centers) : 0;
        }
        catch (Exception ex) { KelvinSmallRocks.Report("ground pickup pools", ex); }
        try { InspectWorld(centers); }
        catch (Exception ex) { KelvinSmallRocks.Report("saved pickup registry", ex); }
        try { InspectVirtualManager(centers); }
        catch (Exception ex) { KelvinSmallRocks.Report("virtual pickup registry", ex); }
        try { InspectLoadedPickups(centers, hasNearbySource); }
        catch (Exception ex) { KelvinSmallRocks.Report("scene pickups", ex); }
        if (_reports < 12 && Time.unscaledTime >= _nextReport)
        {
            _nextReport = Time.unscaledTime + 10f;
            ++_reports;
            Mod.Info($"KELVIN DISCOVERY: scatterLive={_scatterCount}, pickupPoolLive={_pickupCount}, savedLive={_worldCount}, smallReal={_switchCount}, smallVirtual={_virtualCount}, eligibleVisits={_eligible}, nativeActivationRequests={_activationRequests}, sceneProgress={_sceneCursor}/{_sceneCount}, sceneItem476={_sceneMatches}, sceneLooseNearby={_sceneNearby}.");
        }
    }

    private int InspectPool(SpawnPool? pool, ref int cursor, IReadOnlyList<Vector3> centers)
    {
        var list = pool != null && pool ? pool._spawned : null;
        var count = list?.Count ?? 0;
        for (var n = 0; list != null && n < Math.Min(Budget, count) && list.Count > 0; n++)
        {
            if (cursor >= list.Count) cursor = 0;
            var root = list[cursor++];
            if (root == null || !root || !root.gameObject.activeInHierarchy ||
                !Near(root.position, centers)) continue;
            var pickup = root.GetComponent<PickUp>() ?? root.GetComponentInChildren<PickUp>(true);
            Consider(pickup, centers);
        }
        return count;
    }

    private void InspectWorld(IReadOnlyList<Vector3> centers)
    {
        if (!WorldItemManager.TryGetInstance(out var manager) || manager == null || !manager) return;
        var list = manager._worldItems;
        _worldCount = list?.Count ?? 0;
        for (var n = 0; n < Math.Min(Budget, _worldCount) && list != null && list.Count > 0; n++)
        {
            if (_worldCursor >= list.Count) _worldCursor = 0;
            var saver = list[_worldCursor++];
            if (saver == null || !saver) continue;
            var pickup = saver._pickUpComponent;
            if (pickup == null && saver._itemState?.ItemId == SmallRockRules.ItemId)
                pickup = saver.GetComponent<PickUp>() ?? saver.GetComponentInChildren<PickUp>(true);
            Consider(pickup, centers);
        }
    }

    // Covers unpooled console spawns, authored objects absent from all registries and
    // sleeping interaction triggers. Only this native component type is enumerated.
    private void InspectLoadedPickups(IReadOnlyList<Vector3> centers, bool hasNearbySource)
    {
        if (_snapshot == null)
        {
            if (hasNearbySource || Time.unscaledTime < _nextSnapshot) return;
            _nextSnapshot = Time.unscaledTime + SceneRetry;
            _snapshot = Object.FindObjectsByType(Il2CppType.Of<PickUp>(), FindObjectsInactive.Include, FindObjectsSortMode.None);
            _sceneCount = _snapshot?.Length ?? 0;
            _sceneCursor = _sceneMatches = _sceneNearby = 0;
        }
        if (_snapshot == null) return;
        var end = Math.Min(_sceneCursor + SceneBudget, _sceneCount);
        while (_sceneCursor < end)
        {
            var obj = _snapshot[_sceneCursor++];
            if (obj == null || !obj) continue;
            var pickup = obj.TryCast<PickUp>();
            if (pickup == null || KelvinRockPickup.ItemId(pickup) != SmallRockRules.ItemId) continue;
            _sceneMatches++;
            if (Consider(pickup, centers)) _sceneNearby++;
            else if (_rejectionReports < 2 && Near(pickup.transform.position, centers))
            {
                ++_rejectionReports;
                Mod.Info($"KELVIN SCENE SKIP: '{pickup.name}', parent='{pickup.transform.parent?.name}', active={pickup.gameObject.activeInHierarchy}, collected={pickup._isCollected}, disabled={pickup._forceDisabled}, storedOrCarried={KelvinRockPickup.IsStoredOrCarried(pickup)}.");
            }
        }
        if (_sceneCursor == _sceneCount)
        {
            _snapshot = null;
            if (_completedReports < 4)
            {
                ++_completedReports;
                var center = centers[0];
                Mod.Info($"KELVIN SCENE COMPLETE: checked={_sceneCount}, item476={_sceneMatches}, looseWithinSearchRadius={_sceneNearby}, radius={SmallRockSearchRules.Scale(SmallRockSearchRules.DiscoveryRadius, Config.SearchMultiplier):F1}m, multiplier={Config.SearchMultiplier:F2}, Kelvin=({center.x:F1},{center.y:F1},{center.z:F1}).");
            }
            // A slow pass must not immediately allocate another snapshot.
            _nextSnapshot = Time.unscaledTime + SceneRetry;
        }
    }

    private void InspectVirtualManager(IReadOnlyList<Vector3> centers)
    {
        _switchCount = _virtualCount = 0;
        if (!VirtualPickupManager.TryGetInstance(out var manager) || manager == null || !manager) return;
        var realMap = manager._virtualPickupSwitcherInstances;
        if (realMap != null && realMap.TryGetValue(SmallRockRules.ItemId, out var real) && real != null)
        {
            _switchCount = real.Count;
            for (var n = 0; n < Math.Min(Budget, _switchCount) && real.Count > 0; n++)
            {
                if (_switchCursor >= real.Count) _switchCursor = 0;
                var switcher = real[_switchCursor++];
                if (switcher != null && switcher) Consider(switcher._pickup, centers);
            }
        }
        var virtualMap = manager._virtualPickupInstances;
        if (virtualMap == null || !virtualMap.TryGetValue(SmallRockRules.ItemId, out var virtuals) || virtuals == null) return;
        _virtualCount = virtuals.Count;
        for (var n = 0; n < Math.Min(Budget, _virtualCount) && virtuals.Count > 0; n++)
        {
            if (_virtualCursor >= virtuals.Count) _virtualCursor = 0;
            if (TryActivate(virtuals[_virtualCursor++], centers)) break;
        }
    }

    private bool Consider(PickUp? pickup, IReadOnlyList<Vector3> centers)
    {
        if (pickup == null || !pickup || !Near(pickup.transform.position, centers)) return false;
        if (KelvinRockPickup.LooseRoot(pickup) == null) return false;
        _eligible++;
        KelvinSmallRocks.TrackPickup(pickup);
        return true;
    }

    private bool TryActivate(VirtualPickup? proxy, IReadOnlyList<Vector3> centers)
    {
        if (proxy == null || !proxy || !proxy.isActiveAndEnabled || !proxy.gameObject.activeInHierarchy ||
            proxy._itemIdCached != SmallRockRules.ItemId || proxy._itemInstance?._itemID != SmallRockRules.ItemId) return false;
        var position = proxy.GetTransformPosition();
        if (!Near(position, centers)) return false;
        var viewer = LocalPlayer.Transform;
        if (viewer == null || !viewer) return false;
        var distance = MathF.Sqrt((position - viewer.position).sqrMagnitude);
        if (!float.IsFinite(distance) || distance > SmallRockSearchRules.Scale(SmallRockSearchRules.VirtualViewerRadius, Config.SearchMultiplier)) return false;
        var instance = proxy._itemInstance.Pointer;
        var radius = proxy.GetRadius();
        var activeRadius = proxy.GetActiveRadius();
        try
        {
            var needed = distance + 2f;
            proxy.SetRadius(Math.Max(radius, needed));
            proxy.SetActiveRadius(Math.Max(activeRadius, needed));
            proxy.RefreshShouldBeActive();
            if (!proxy.ShouldBeActive()) return false;
            proxy.MainThreadRefresh();
            _activationRequests++;
            return true;
        }
        finally
        {
            if (proxy && proxy._itemInstance?.Pointer == instance && proxy._itemIdCached == SmallRockRules.ItemId)
            {
                proxy.SetRadius(radius);
                proxy.SetActiveRadius(activeRadius);
            }
        }
    }

    internal static bool Near(Vector3 position, IReadOnlyList<Vector3> centers)
    {
        var radius = SmallRockSearchRules.Scale(SmallRockSearchRules.DiscoveryRadius, Config.SearchMultiplier);
        foreach (var center in centers)
            if ((position - center).sqrMagnitude <= radius * radius) return true;
        return false;
    }
}
