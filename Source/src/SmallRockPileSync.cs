using SkullStorage.Core;
using Sons.Inventory;
using UnityEngine;

namespace SkullStorage;

// One instance per private holder. Native slot indexes alone do not prove a
// model was hidden, so reconcile actual content roots after native transfers.
internal sealed class SmallRockPileSync
{
    private IntPtr _group, _manager, _layout;
    private GameObject[] _objects = Array.Empty<GameObject>();
    private int _stored = int.MinValue;
    private bool _syncing;

    internal bool Refresh(InWorldLayoutItemGroup group, bool force = false)
    {
        if (_syncing || group == null || !group || group._itemId != SmallRockRules.ItemId ||
            group.GetComponentInParent<SmallRockStorageHolder>(true) == null) return false;
        var manager = group._storage?._itemInstanceManager ?? group._storage?.GetComponent<ItemInstanceManager>();
        var layout = group._layoutItems;
        if (manager == null || !manager || layout == null || layout.Count != SmallRockCapacity.VisibleLimit) return false;
        var stored = manager.GetItemCount(SmallRockRules.ItemId);
        var rebound = _group != group.Pointer || _manager != manager.Pointer ||
                      _layout != layout.Pointer || _objects.Length != layout.Count;
        if (!force && !rebound && stored == _stored) return false;
        _syncing = true;
        try
        {
            if (rebound)
            {
                var objects = new GameObject[layout.Count];
                for (var i = 0; i < objects.Length; i++)
                {
                    var slot = layout[i];
                    if (slot == null || !slot) return false;
                    objects[i] = slot.gameObject;
                }
                _objects = objects;
            }
            var visible = SmallRockCapacity.VisibleCount(stored, _objects.Length);
            var used = group._layoutItemIndexesUsed;
            if (used == null) group._layoutItemIndexesUsed = used = new Il2CppSystem.Collections.Generic.List<int>();
            var available = group._availableLayoutItemIndexes;
            if (available == null) group._availableLayoutItemIndexes = available = new Il2CppSystem.Collections.Generic.List<int>();
            var indexesMatch = used.Count == visible && available.Count == _objects.Length - visible;
            if (indexesMatch)
            {
                for (var i = 0; i < used.Count && indexesMatch; i++) indexesMatch = used[i] == i;
                for (var i = 0; i < available.Count && indexesMatch; i++) indexesMatch = available[i] == i + visible;
            }
            if (!indexesMatch)
            {
                used.Clear(); available.Clear();
                for (var i = 0; i < _objects.Length; i++)
                    if (i < visible) used.Add(i); else available.Add(i);
            }
            for (var i = 0; i < _objects.Length; i++)
            {
                var content = _objects[i];
                if (content != null && content && content.activeSelf != (i < visible))
                    content.SetActive(i < visible);
            }
            _group = group.Pointer; _manager = manager.Pointer; _layout = layout.Pointer; _stored = stored;
            return true;
        }
        finally { _syncing = false; }
    }
}
