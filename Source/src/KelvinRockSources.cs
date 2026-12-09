using SkullStorage.Core;
using Sons.Ai.Vail.Inventory;
using Sons.Gameplay;
using UnityEngine;

namespace SkullStorage;

// All mutations happen on the game thread. Unity can call the lifecycle marker
// synchronously while we attach/disable components, so publish and retire by identity.
internal sealed class KelvinRockSources
{
    private const int PreparationBudget = 4;
    private readonly Queue<PickUp> _queue = new();
    private readonly HashSet<IntPtr> _queued = new();
    private readonly Dictionary<IntPtr, KelvinRockTarget> _byItem = new();
    private readonly Dictionary<IntPtr, KelvinRockTarget> _byRoot = new();
    private readonly Dictionary<IntPtr, KelvinRockTarget> _byAi = new();
    private readonly Dictionary<IntPtr, KelvinRockTarget> _byStimulus = new();
    private int _reports;

    internal int Count => _byItem.Count;
    internal KelvinRockTarget? ForStimulus(IntPtr stimulus) => _byStimulus.GetValueOrDefault(stimulus);
    internal bool IsLooseTarget(VailPickup ai) => _byAi.TryGetValue(ai.Pointer, out var source) && source.IsLoose;

    internal void Observe(PickUp pickup)
    {
        if (pickup == null || !pickup) return;
        var key = pickup.Pointer;
        var isSmall = KelvinRockPickup.ItemId(pickup) == SmallRockRules.ItemId;
        if (_byItem.ContainsKey(key))
        {
            if (!isSmall) Remove(pickup);
            return;
        }
        // An enable/identity callback can fire before parenting is finished.
        // Inspect the hierarchy on the next main-thread preparation pass.
        if (isSmall && _queued.Add(key)) _queue.Enqueue(pickup);
    }

    internal void Prepare(bool active)
    {
        for (var i = 0; i < PreparationBudget && _queue.Count > 0; i++)
        {
            var item = _queue.Dequeue();
            var key = item.Pointer;
            try
            {
                if (!_queued.Contains(key) || !item || _byItem.ContainsKey(key)) continue;
                var root = KelvinRockPickup.LooseRoot(item);
                if (root == null || _byRoot.ContainsKey(root.Pointer)) continue;
                var target = KelvinRockTarget.Create(item, root);
                var marker = root.GetComponent<KelvinSmallRockSource>() ?? root.gameObject.AddComponent<KelvinSmallRockSource>();
                marker.Bind(item);
                _byRoot.Add(root.Pointer, target);
                _byItem.Add(key, target);
                _byStimulus[target.Stimulus.Pointer] = target;
                _byAi[target.Ai.Pointer] = target;
                target.Advertise(active);
                if (_reports < 12)
                {
                    _reports++;
                    Mod.Info($"KELVIN TRACK: '{root.name}', item={KelvinRockPickup.ItemId(item)}, legacyId={item._itemId}, triggerActive={item.gameObject.activeInHierarchy}, targetActive={target.Stimulus.isActiveAndEnabled}, tracked={Count}.");
                }
            }
            catch (Exception ex)
            {
                Remove(item);
                KelvinSmallRocks.Report("preparing loose small rock", ex);
            }
            finally { _queued.Remove(key); }
        }
    }

    internal bool HasNearby(IReadOnlyList<Vector3> centers)
    {
        foreach (var source in _byItem.Values)
            if (source.Root && source.Stimulus && source.Stimulus.isActiveAndEnabled &&
                KelvinSmallRockDiscovery.Near(source.Root.position, centers) && source.IsLoose) return true;
        return false;
    }

    internal void Advertise(bool active)
    {
        foreach (var source in _byItem.Values.ToArray()) source.Advertise(active);
    }

    internal void Remove(PickUp item)
    {
        if (ReferenceEquals(item, null)) return;
        _queued.Remove(item.Pointer);
        if (!_byItem.Remove(item.Pointer, out var source)) return;
        _byRoot.Remove(source.Root.Pointer);
        _byAi.Remove(source.Ai.Pointer);
        _byStimulus.Remove(source.Stimulus.Pointer);
        source.Retire();
    }

    internal void Clear()
    {
        foreach (var source in _byItem.Values.ToArray()) source.Retire();
        _queue.Clear();
        _queued.Clear();
        _byItem.Clear();
        _byRoot.Clear();
        _byAi.Clear();
        _byStimulus.Clear();
        _reports = 0;
    }
}
