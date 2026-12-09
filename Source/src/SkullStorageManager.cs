using Bolt;
using Endnight.Types;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.Injection;
using SkullStorage.Core;
using Sons.Crafting;
using Sons.Crafting.Structures;
using Sons.Gameplay;
using Sons.Gameplay.GameSetup;
using Sons.Inventory;
using Sons.Items.Core;
using Sons.Save;
using Sons.Weapon;
using SonsSdk;
using SonsSdk.Networking;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkullStorage;

internal static class SkullStorageManager
{
    private static bool _registeredType, _building;
    private static StructureRecipe? _recipe,_smallRecipe;
    private static GameObject? _templates;
    private static bool _reported;

    internal static void Initialize()
    {
        if (_registeredType) return;
        ClassInjector.RegisterTypeInIl2Cpp<SkullStorageHolder>();
        ClassInjector.RegisterTypeInIl2Cpp<SmallRockStorageHolder>();
        ClassInjector.RegisterTypeInIl2Cpp<KelvinSmallRockSource>();
        _registeredType = true;
    }

    internal static bool Ensure()
    {
        if (_building || GameSetupManager.GetSaveGameType() != SaveGameType.SinglePlayer) return false;
        var manager = SingletonBehaviour<ScrewStructureManager>._instance;
        var crafting = SingletonBehaviour<StructureCraftingSystem>._instance;
        if (manager == null || !manager || manager._database?._recipes == null || crafting == null || !crafting || crafting._recipeDatabase == null)
            return false;
        if (ItemDatabaseManager._itemsCache == null || ItemDatabaseManager._instance == null) return false;
        _building = true;
        try
        {
            Initialize();
            SkullVisuals.Prepare();
            SmallRockVisuals.Prepare();
            if (_recipe == null || !_recipe)
            {
                var source = FindSource(manager._database);
                if (source == null) return false;
                EnsureFreeRecipeId(manager._database);
                EnsureFreeRecipeId(crafting._recipeDatabase);
                EnsureFreePrefabId(StorageRules.BuiltPrefabId, null);
                EnsureFreePrefabId(StorageRules.GhostPrefabId, null);
                _recipe=Create(source,false);
            }
            if(_smallRecipe==null||!_smallRecipe)
            {
                var source=FindSource(manager._database);if(source==null)return false;
                EnsureFreeRecipeId(manager._database,SmallRockRules.RecipeId,null);
                EnsureFreeRecipeId(crafting._recipeDatabase,SmallRockRules.RecipeId,null);
                EnsureFreePrefabId(SmallRockRules.BuiltPrefabId,null);EnsureFreePrefabId(SmallRockRules.GhostPrefabId,null);
                _smallRecipe=Create(source,true);
            }
            AddRecipe(manager._database,_smallRecipe!);AddRecipe(crafting._recipeDatabase,_smallRecipe!);
            RegisterEntity(_smallRecipe!._builtPrefab,SmallRockRules.BuiltPrefabId);RegisterEntity(_smallRecipe!._structureNodePrefab,SmallRockRules.GhostPrefabId);
            AddRecipe(manager._database, _recipe!);
            AddRecipe(crafting._recipeDatabase, _recipe!);
            RegisterEntity(_recipe!._builtPrefab, StorageRules.BuiltPrefabId);
            RegisterEntity(_recipe!._structureNodePrefab, StorageRules.GhostPrefabId);
            var hasPage = EnsureBookPage();
            if (hasPage && !_reported)
            {
                _reported = true;
                Mod.Info($"BOOK: {StorageRules.Name} added. Separate native blueprint {StorageRules.RecipeId}; native capacity={SkullStorageHolder.TotalCapacity(_recipe!._builtPrefab)} skulls; same holder model and build ingredients as the source.");
            }
            return hasPage;
        }
        finally { _building = false; }
    }

    private static StructureRecipe? FindSource(StructureRecipeDatabase database)
    {
        StructureRecipe? best = null; var bestScore = -1;
        foreach (var candidate in database._recipes)
        {
            if (candidate == null || candidate.Id == StorageRules.RecipeId || candidate._builtPrefab == null || candidate._structureNodePrefab == null) continue;
            var groups = candidate._builtPrefab.GetComponentsInChildren<InWorldLayoutItemGroup>(true);
            if (!StorageRules.IsRockOnly(groups.Select(group => group._itemId)) || candidate._builtPrefab.GetComponentInChildren<ScrewStructureWithStorage>(true) == null) continue;
            var score = candidate.Id == StorageRules.OriginalBlueprint ? 1000 : System.Math.Max(StorageRules.SourceScore(candidate.name), StorageRules.SourceScore(candidate.DisplayName));
            if (score > bestScore) { bestScore = score; best = candidate; }
        }
        return best;
    }

    private static StructureRecipe Create(StructureRecipe source,bool small)
    {
        var prefix=small?"SmallRockStorage":"SkullStorage";
        var recipeId=small?SmallRockRules.RecipeId:StorageRules.RecipeId;
        var builtId=small?SmallRockRules.BuiltPrefabId:StorageRules.BuiltPrefabId;
        var ghostId=small?SmallRockRules.GhostPrefabId:StorageRules.GhostPrefabId;
        var holder = new GameObject(prefix+"_Prefabs");
        holder.SetActive(false); Object.DontDestroyOnLoad(holder);
        StructureRecipe? recipe = null;
        try
        {
            recipe = Object.Instantiate(source);
            recipe.name = prefix+"_Recipe";
            recipe._id = recipeId;
            recipe._displayName = small?SmallRockRules.Name:StorageRules.Name;
            recipe._localizationId = small?SmallRockRules.RecipeKey:StorageBookLabels.RecipeKey;
            recipe._isDiscovered = true;
            recipe._isDiscoveredInCreative = true;
            recipe._boltPrefabId = ghostId;
            recipe._relocateRecipeOverride = null;
            recipe._dynamicParentRecipeOverride = null;
            recipe._screwParentRecipeOverride = null;
            recipe._freeformParentRecipeOverride = null;
            recipe._ingredients = new Il2CppSystem.Collections.Generic.List<StructureCraftingRecipeIngredient>();
            foreach (var ingredient in source._ingredients)
                recipe._ingredients.Add(new StructureCraftingRecipeIngredient { ItemId = ingredient.ItemId, Count = ingredient.Count });

            var built = Object.Instantiate(source._builtPrefab, holder.transform, false);
            built.name = prefix+"_Built";
            var ghost = Object.Instantiate(source._structureNodePrefab, holder.transform, false);
            ghost.name = prefix+"_Ghost";
            var structure = built.GetComponentInChildren<ScrewStructureWithStorage>(true)
                ?? throw new InvalidOperationException("The cloned holder has no native storage structure.");
            structure._recipe = recipe;
            var node = ghost.GetComponent<StructureCraftingNode>()
                ?? throw new InvalidOperationException("The cloned holder has no native construction node.");
            node._recipe = recipe;
            if(small)
            {
                try{SmallRockConstruction.Configure(built,ghost,node);}
                catch(Exception ex)
                {Mod.Warn("SMALL ROCK CONSTRUCTION PROFILE could not be prepared. Keeping native prefab/costs registered so existing storage can load; original frame retained. Send the latest log. "+ex);}
            }
            recipe._builtPrefab = built;
            recipe._structureNodePrefab = ghost;
            SetEntityId(built, builtId);
            SetEntityId(ghost, ghostId);
            if(small)
            {
                var marker=built.AddComponent<SmallRockStorageHolder>();marker.Apply();RockSocketRuntime.CaptureTemplate(marker);
            }
            else built.AddComponent<SkullStorageHolder>().Apply();
            built.SetActive(true); ghost.SetActive(true); // Parent remains inactive.
            recipe.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _templates = holder;
            var capacity = small ? SmallRockStorageHolder.TotalCapacity(built) : SkullStorageHolder.TotalCapacity(built);
            Mod.Info($"STORAGE: cloned '{source.name}' (recipe {source.Id}) into {recipe._displayName}; native capacity={capacity}. Vanilla holder data is untouched.");
            return recipe;
        }
        catch
        {
            Object.Destroy(holder);
            if (recipe != null) Object.Destroy(recipe);
            throw;
        }
    }

    private static void SetEntityId(GameObject root, int id)
    {
        var entity = root.GetComponent<BoltEntity>() ?? throw new InvalidOperationException("Storage prefab has no BoltEntity.");
        entity._prefabId = id;
        entity._sceneGuid = "00000000-0000-0000-0000-000000000000";
        entity._sceneObjectAutoAttach = false;
    }

    private static void RegisterEntity(GameObject prefab, int id)
    {
        EnsureFreePrefabId(id, prefab);
        EntityManager.RegisterPrefab(prefab);
    }

    private static void EnsureFreePrefabId(int id, GameObject? expected)
    {
        var lookup = PrefabDatabase._lookup;
        if (lookup == null || !lookup.TryGetValue(new PrefabId(id), out var existing) || existing == null || !existing) return;
        if (expected == null || existing.Pointer != expected.Pointer)
            throw new InvalidOperationException($"Prefab ID {id} is already registered. The existing prefab was not overwritten.");
    }

    private static void EnsureFreeRecipeId(StructureRecipeDatabase database)=>EnsureFreeRecipeId(database,StorageRules.RecipeId,_recipe);
    private static void EnsureFreeRecipeId(StructureRecipeDatabase database,int id,StructureRecipe? expected)
    {
        foreach(var entry in database._recipes)
            if(entry!=null&&entry.Id==id&&(expected==null||entry.Pointer!=expected.Pointer))
                throw new InvalidOperationException($"Structure recipe ID {id} is already used; existing recipe retained.");
    }

    private static void AddRecipe(StructureRecipeDatabase database, StructureRecipe recipe)
    {
        EnsureFreeRecipeId(database,recipe.Id,recipe);
        foreach (var entry in database._recipes)
            if (entry != null && entry.Id == recipe.Id) return;
        database._recipes.Add(recipe);
    }

    private static bool EnsureBookPage()
    {
        if (_recipe == null||_smallRecipe==null) return false;
        var prefab = ItemTools.GetHeldPrefab(ItemTools.Identifiers.BlueprintBook);
        var book = prefab?.GetComponent<BlueprintBookController>();
        var pages = book?._pages?._pages;
        if (pages == null) return false;
        foreach(var page in pages)
            if(page?._topRecipe?.Id==StorageRules.RecipeId&&page?._bottomRecipe?.Id==SmallRockRules.RecipeId)
            { StorageBookArt.Request(page); return true; }
        StorageBookLabels.Register(_recipe,_smallRecipe);
        _recipe._recipePageId = pages.Count;
        _smallRecipe._recipePageId=pages.Count;
        var addedPage = new BlueprintBookPageData {
            _topRecipe = _recipe, _bottomRecipe = _smallRecipe,
            _pageTitleLocalizationId = StorageRules.PageKey
        };
        StorageBookArt.Request(addedPage);
        pages.Add(addedPage);
        return true;
    }

    internal static SkullStorageHolder? HolderFor(Component component) =>
        _registeredType && component != null && component ? component.GetComponentInParent<SkullStorageHolder>(true) : null;

    internal static SmallRockStorageHolder? SmallHolderFor(Component component)=>
        _registeredType&&component!=null&&component?component.GetComponentInParent<SmallRockStorageHolder>(true):null;

    internal static bool AllowDeposit(ItemInstanceManager manager, int itemId, int count)
    {
        var holder = HolderFor(manager);
        if(holder==null)
        {
            var small=SmallHolderFor(manager);if(small==null)return true;
            small.Apply();var limit=small.CapacityFor(manager);
                return SmallRockRules.CanDeposit(itemId,count,manager.GetItemCount(SmallRockRules.ItemId),limit);
        }
        holder.Apply();
        var quota = holder.CapacityFor(manager);
        return StorageRules.CanDeposit(itemId, count, manager.GetItemCount(StorageRules.Skull), quota);
    }

    internal static void WorldExited() { _reported = false; }
}

