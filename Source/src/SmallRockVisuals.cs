using Endnight.Rendering;
using SkullStorage.Core;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace SkullStorage;

internal static class SmallRockVisuals
{
    internal static ItemData? Data { get; private set; }
    private static AssetReference? _asset;
    private static Transform? _staticSource;
    internal static AssetReference? NativeAsset=>_asset;

    internal static void Prepare()
    {
        if (Data != null && Data && (_asset != null||_staticSource!=null&&_staticSource)) return;
        var data = ItemDatabaseManager.ItemById(SmallRockRules.ItemId);
        if (data == null || !data || !data.PickupPrefab)
            throw new InvalidOperationException("The native small rock item/pickup is not ready.");
        var source = data.PickupPrefab.GetComponentInChildren<ItemRenderable>(true);
        var reference = source?.GetActiveAssetReference();
        if (reference == null)
            reference = data.PickupPrefab.GetComponentInChildren<AssetReferenceRenderable>(true)?.GetActiveAssetReference();
        if(reference==null)
        {
            if(data.PickupPrefab.GetComponentsInChildren<MeshFilter>(true).Length==0)throw new InvalidOperationException("The small rock's native visual asset is not ready.");
            Data=data;_staticSource=data.PickupPrefab;Mod.Info("SMALL ROCK MODEL: render-only meshes from the native pickup.");return;
        }
        Data = data; _asset = reference;
        Mod.Info($"SMALL ROCK MODEL: using the native small rock pickup's render asset; item={data.Id}.");
    }

    // Touch only content slots inside the private cloned holder. The wooden
    // frame, materials, placement ghost and global small rock/rock assets stay native.
    internal static void Configure(InWorldLayoutItem slot)
        =>ConfigureOwnedObject(slot.gameObject);

    internal static void ConfigureHeld(GameObject held)=>ConfigureOwnedObject(held);

    private static void ConfigureOwnedObject(GameObject owner)
    {
        if(Data==null)throw new InvalidOperationException("Small rock visuals are not prepared.");
        if(_asset==null){ConfigureStatic(owner);return;}
        var renderables = owner.GetComponentsInChildren<ItemRenderable>(true).ToArray();
        if (renderables.Length == 0)
        {
            var references = owner.GetComponentsInChildren<AssetReferenceRenderable>(true).ToArray();
            if (references.Length > 0)
            {
                foreach (var reference in references) Bind(reference);
            }
            else
            {
                // Static-mesh layout variants still use the native small rock loader.
                foreach (var renderer in owner.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                var child = new GameObject("SmallRockStorage_Content");
                child.SetActive(false); child.transform.SetParent(owner.transform, false);
                var renderable = child.AddComponent<ItemRenderable>();
                ConfigureItem(renderable); child.SetActive(true);
            }
        }
        else foreach (var renderable in renderables) ConfigureItem(renderable);

        foreach (var pickup in owner.GetComponentsInChildren<PickUp>(true))
            if (pickup._itemId == StorageRules.Rock)
            {
                pickup._itemId = SmallRockRules.ItemId; pickup._itemDataCached = Data;
                if (pickup.ItemInstance?._itemID == StorageRules.Rock) pickup.ItemInstance = null;
            }
    }

    private static void ConfigureItem(ItemRenderable renderable)
    {
        if (renderable._itemId == SmallRockRules.ItemId && renderable._baseRenderable?.Pointer == _asset?.Pointer) return;
        renderable.SetItemId(SmallRockRules.ItemId);
        renderable._hasVariations = false; renderable._useVariations = false;
        renderable._useAnimated = false; renderable._overrideAnimatorController = null; renderable._playOnLoad = false;
        Bind(renderable);
    }

    private static void ConfigureStatic(GameObject owner)
    {
        if (_staticSource == null || !_staticSource) throw new InvalidOperationException("The native small rock mesh is unavailable.");
        const string contentName = "SmallRockStorage_StaticContent";
        var existing = owner.transform.Find(contentName);
        foreach (var renderable in owner.GetComponentsInChildren<AssetReferenceRenderable>(true))
            renderable.enabled = false;
        foreach (var renderer in owner.GetComponentsInChildren<Renderer>(true))
            if (existing == null || !renderer.transform.IsChildOf(existing)) renderer.enabled = false;

        if (existing == null)
        {
            var content = new GameObject(contentName);
            content.SetActive(false);
            content.transform.SetParent(owner.transform, false);
            var transforms = new Dictionary<IntPtr, Transform> { [_staticSource.Pointer] = content.transform };
            Transform CopyTransform(Transform source)
            {
                if (transforms.TryGetValue(source.Pointer, out var found)) return found;
                if (source.parent == null) throw new InvalidOperationException("Small rock mesh is outside its pickup prefab.");
                var parent = CopyTransform(source.parent);
                var copy = new GameObject(source.name);
                copy.transform.SetParent(parent, false);
                copy.transform.localPosition = source.localPosition;
                copy.transform.localRotation = source.localRotation;
                copy.transform.localScale = source.localScale;
                transforms.Add(source.Pointer, copy.transform);
                return copy.transform;
            }
            var lower = new HashSet<IntPtr>();
            var high = new HashSet<IntPtr>();
            foreach (var lod in _staticSource.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = lod.GetLODs();
                if (levels.Length > 0) foreach (var r in levels[0].renderers) if (r != null) high.Add(r.Pointer);
                for (var i = 1; i < levels.Length; i++) foreach (var r in levels[i].renderers) if (r != null) lower.Add(r.Pointer);
            }
            lower.ExceptWith(high);
            foreach (var filter in _staticSource.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null || lower.Contains(renderer.Pointer)) continue;
                var target = CopyTransform(filter.transform).gameObject;
                target.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                target.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            }
            content.SetActive(true);
        }
        foreach (var pickup in owner.GetComponentsInChildren<PickUp>(true))
            if (pickup._itemId == StorageRules.Rock)
            {
                pickup._itemId = SmallRockRules.ItemId;
                pickup._itemDataCached = Data;
                if (pickup.ItemInstance?._itemID == StorageRules.Rock) pickup.ItemInstance = null;
            }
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
