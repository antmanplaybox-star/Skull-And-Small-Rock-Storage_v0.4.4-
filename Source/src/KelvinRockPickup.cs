using PathologicalGames;
using SkullStorage.Core;
using Sons.Ai.Vail;
using Sons.Gameplay;
using Sons.Inventory;
using TheForest.Utils;
using UnityEngine;

namespace SkullStorage;

internal static class KelvinRockPickup
{
    // Reading the existing instance does not create one or change the player's pickup.
    internal static int ItemId(PickUp? pickup)
    {
        if (pickup == null || !pickup) return -1;
        var instanceId = pickup.ItemInstance?._itemID ?? 0;
        if (instanceId > 0) return instanceId;
        if (pickup._itemId > 0) return pickup._itemId;
        var data = pickup._itemDataCached;
        if (data != null && data && data.Id > 0) return data.Id;
        var renderable = pickup._itemRenderable;
        if (renderable != null && renderable && renderable.ItemId > 0) return renderable.ItemId;
        var prefab = SmallRockVisuals.Data?.PickupPrefab;
        if (prefab != null && prefab && pickup.GetComponentInParent<PoolLink>(true)?._prefabPool?.prefab?.Pointer == prefab.Pointer)
            return SmallRockRules.ItemId;
        return -1;
    }

    // The interaction trigger can sleep while the physical pickup remains on the ground.
    // Only an individual item's verified root can host a gathering target.
    internal static Transform? LooseRoot(PickUp pickup)
    {
        if (ItemId(pickup) != SmallRockRules.ItemId || pickup._isCollected ||
            pickup._isBeingDestroyed || pickup._pendingDestroyThroughBolt || pickup._forceDisabled || !pickup.gameObject.scene.IsValid()) return null;
        if (IsStoredOrCarried(pickup)) return null;

        var self = pickup.transform;
        var prefab = SmallRockVisuals.Data?.PickupPrefab;
        var link = pickup.GetComponentInParent<PoolLink>(true);
        if (prefab != null && prefab && link != null && link &&
            link._prefabPool?.prefab?.Pointer == prefab.Pointer)
            return Active(link.transform);

        var switcher = pickup.GetComponentInParent<VirtualPickupSwitcher>(true);
        if (switcher != null && switcher && switcher._pickup?.Pointer == pickup.Pointer &&
            switcher._rootTransform != null && switcher._rootTransform && self.IsChildOf(switcher._rootTransform))
            return Active(switcher._rootTransform);

        // Unpooled native clones may have neither a pool link nor a destroy target.
        // The prefab name only locates their root after item identity has been verified.
        if (prefab != null && prefab)
        {
            var name = prefab.name;
            var node = self;
            for (var depth = 0; depth < 6 && node != null && node; depth++, node = node.parent)
            {
                if (node.gameObject.activeInHierarchy && MatchesPrefab(node.name, name)) return node;
            }
        }
        var destroyTarget = pickup._destroyTarget;
        if (destroyTarget != null && destroyTarget && destroyTarget.transform.Pointer != self.Pointer &&
            self.IsChildOf(destroyTarget.transform) && destroyTarget.GetComponent<SpawnPool>() == null)
        {
            // A shared scene/group parent must never be offered to the native item removal code.
            var pickups = destroyTarget.GetComponentsInChildren<PickUp>(true);
            if (pickups.Length == 1 && pickups[0].Pointer == pickup.Pointer)
                return Active(destroyTarget.transform);
        }
        return Active(self);
    }

    internal static bool IsStoredOrCarried(PickUp pickup)
    {
        var player = LocalPlayer.Transform;
        return (player != null && player && pickup.transform.IsChildOf(player)) ||
            pickup.GetComponentInParent<InWorldLayoutItemGroup>(true) != null ||
            pickup.GetComponentInParent<StructureStorage>(true) != null ||
            pickup.GetComponentInParent<InventoryLayoutItemGroup>(true) != null ||
            pickup.GetComponentInParent<VailActor>(true) != null ||
            pickup.GetComponentInParent<Sons.Gameplay.ItemHookPoint>(true) != null;
    }

    private static Transform? Active(Transform root) => root.gameObject.activeInHierarchy ? root : null;

    private static bool MatchesPrefab(string instance, string prefab)
    {
        if (string.IsNullOrEmpty(prefab) || !instance.StartsWith(prefab, StringComparison.Ordinal)) return false;
        var suffix = instance.AsSpan(prefab.Length);
        if (suffix.IsEmpty) return true;
        const string clone = "(Clone)";
        if (!suffix.StartsWith(clone, StringComparison.Ordinal)) return false;
        foreach (var c in suffix[clone.Length..])
            if (c < '0' || c > '9') return false;
        return true;
    }
}
