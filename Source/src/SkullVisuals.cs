using Endnight.Rendering;
using SkullStorage.Core;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace SkullStorage;

internal static class SkullVisuals
{
    internal static ItemData? Data { get; private set; }
    private static AssetReference? _asset;

    internal static void Prepare()
    {
        if (Data != null && Data && _asset != null) return;
        var data = ItemDatabaseManager.ItemById(StorageRules.Skull);
        if (data == null || !data || !data.PickupPrefab)
            throw new InvalidOperationException("The native skull item/pickup is not ready.");
        var source = data.PickupPrefab.GetComponentInChildren<ItemRenderable>(true);
        var reference = source?.GetActiveAssetReference();
        if (reference == null)
            reference = data.PickupPrefab.GetComponentInChildren<AssetReferenceRenderable>(true)?.GetActiveAssetReference();
        if (reference == null) throw new InvalidOperationException("The skull's native visual asset is not ready.");
        Data = data; _asset = reference;
        Mod.Info($"SKULL MODEL: using the native skull pickup's render asset; item={data.Id}.");
    }

    // Touch only content slots inside the private cloned holder. The wooden
    // frame, materials, placement ghost and global skull/rock assets stay native.
    internal static void Configure(InWorldLayoutItem slot)
    {
        if (_asset == null || Data == null) throw new InvalidOperationException("Skull visuals are not prepared.");
        var renderables = slot.GetComponentsInChildren<ItemRenderable>(true).ToArray();
        if (renderables.Length == 0)
        {
            var references = slot.GetComponentsInChildren<AssetReferenceRenderable>(true).ToArray();
            if (references.Length > 0)
            {
                foreach (var reference in references) Bind(reference);
            }
            else
            {
                // Static-mesh layout variants still use the native skull loader.
                foreach (var renderer in slot.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                var child = new GameObject("SkullStorage_Content");
                child.SetActive(false); child.transform.SetParent(slot.transform, false);
                var renderable = child.AddComponent<ItemRenderable>();
                ConfigureItem(renderable); child.SetActive(true);
            }
        }
        else foreach (var renderable in renderables) ConfigureItem(renderable);

        foreach (var pickup in slot.GetComponentsInChildren<PickUp>(true))
            if (pickup._itemId == StorageRules.Rock)
            {
                pickup._itemId = StorageRules.Skull; pickup._itemDataCached = Data;
                if (pickup.ItemInstance?._itemID == StorageRules.Rock) pickup.ItemInstance = null;
            }
    }

    private static void ConfigureItem(ItemRenderable renderable)
    {
        if (renderable._itemId == StorageRules.Skull && renderable._baseRenderable?.Pointer == _asset?.Pointer) return;
        renderable.SetItemId(StorageRules.Skull);
        renderable._hasVariations = false; renderable._useVariations = false;
        renderable._useAnimated = false; renderable._overrideAnimatorController = null; renderable._playOnLoad = false;
        Bind(renderable);
    }

    private static void Bind(AssetReferenceRenderable renderable)
    {
        if (_asset == null || renderable._baseRenderable?.Pointer == _asset.Pointer) return;
        // Cached model references may have been copied with the prefab. Remove
        // only a real child of this owned renderer, never the control root/asset.
        var cached = renderable._cachedLoadedObject;
        if (cached != null && cached && cached.transform.Pointer != renderable.transform.Pointer && cached.transform.IsChildOf(renderable.transform))
            Object.DestroyImmediate(cached);
        renderable._cachedLoadedObject = null;
        renderable._addRigidBody = false;
        renderable._baseRenderable = _asset;
        renderable.SetRenderable(_asset);
    }
}
