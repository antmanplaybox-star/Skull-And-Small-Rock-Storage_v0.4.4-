using SkullStorage.Core;
using Sons.Crafting.Structures;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SkullStorage;

// One ingredient component represents one consumed item and owns one or two
// visible stick meshes. Native construction controls progress and saving.
internal static class SmallRockConstruction
{
    internal const string ApprovedRoot="SmallRockDesigner_ApprovedDuplicates";
    internal static int StickCost{get;private set;}
    internal static int ExtraSticks{get;private set;}
    internal static bool Ready{get;private set;}

    internal static void Configure(GameObject built,GameObject ghost,StructureCraftingNode node)
    {
        Ready=false;StickCost=0;ExtraSticks=0;
        var oldCosts=node._recipe._ingredients;var oldLinks=node._craftingIngredientLinks;
        var design=ApprovedSmallRockDesign.Load();var plan=new FrameConstructionPlan(design);
        var descriptors=design.Sources.ToDictionary(s=>s.Key,StringComparer.Ordinal);
        var candidates=built.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&!DesignerPath.Owned(f.transform)).ToArray();
        var filters=new Dictionary<string,MeshFilter>(StringComparer.Ordinal);
        foreach(var key in plan.Originals.Concat(plan.Duplicates).Select(p=>p.SourceKey).Distinct(StringComparer.Ordinal))
        {
            var filter=candidates.FirstOrDefault(f=>DesignerPath.Of(built.transform,f.transform)+"|"+f.sharedMesh.name+"|0"==key)
                ??candidates.FirstOrDefault(f=>f.name==SourceName(key)&&f.sharedMesh.name=="BranchABMesh");
            if(filter==null||filter.GetComponent<MeshRenderer>()==null||filter.sharedMesh.vertexCount<3)
                throw new InvalidOperationException("Native stick source unavailable: "+key);
            // A split mesh drops unused vertices. Raw native vertex counts do
            // not have to equal the exported component's compacted vertex count.
            if(filter.sharedMesh.vertexCount!=descriptors[key].VertexCount)
                Mod.Info($"STICK SOURCE: {filter.name}, raw vertices={filter.sharedMesh.vertexCount}, exported used vertices={descriptors[key].VertexCount}; using its intact native stick mesh.");
            filters.Add(key,filter);
        }
        var nativeCosts=new List<FrameBuildCost>();
        foreach(var ingredient in oldCosts)nativeCosts.Add(new(ingredient.ItemId,ingredient.Count));
        var costs=plan.Costs(nativeCosts);
        var nativeCost=nativeCosts.Where(c=>c.ItemId==FrameConstructionPlan.Stick).Sum(c=>c.Count);
        var links=oldLinks?.ToArray()??Array.Empty<StructureCraftingNode.CraftingIngredientLink>();
        var originals=OriginalGroups(ghost,links,plan,nativeCost);
        var groups=originals.Concat(plan.AdditionalSteps()).ToArray();
        var total=costs.Where(c=>c.ItemId==FrameConstructionPlan.Stick).Sum(c=>c.Count);
        if(groups.Length!=total||groups.Any(g=>g.Length is <1 or >2)||groups.Sum(g=>g.Length)!=plan.OriginalPieces+plan.ExtraPieces)
            throw new InvalidOperationException("Grouped construction recipe does not cover the approved frame exactly.");
        var names=plan.Originals.Select(p=>SourceName(p.SourceKey)).ToHashSet(StringComparer.Ordinal);
        var oldFrame=ghost.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&!DesignerPath.Owned(f.transform)&&
            (f.sharedMesh.name=="BranchABMesh"||AncestorName(f.transform,names))).Select(f=>f.gameObject).DistinctBy(g=>g.Pointer).ToArray();
        var hidden=new List<(Renderer Renderer,bool Enabled,bool Forced)>();
        var swappers=new List<(StructureGhostSwapper Swapper,bool Enabled)>();
        var builtRoot=Root(built);var ghostRoot=Root(ghost);
        try
        {
            foreach(var piece in plan.Duplicates)CopyMesh(built.transform,builtRoot.transform,filters[piece.SourceKey],descriptors[piece.SourceKey],piece,Vector3.zero);
            var adjusted=new StructureCraftingNode.CraftingIngredientLink
            {
                _Ingredient_k__BackingField=new StructureCraftingRecipeIngredient{ItemId=FrameConstructionPlan.Stick,Count=total},
                _ingredients=new Il2CppSystem.Collections.Generic.List<StructureCraftingNodeIngredient>(),
                _Renderables_k__BackingField=new Il2CppSystem.Collections.Generic.List<GameObject>(),_AppliedCount_k__BackingField=0
            };
            for(var i=0;i<groups.Length;i++)
            {
                var pieces=groups[i];var group=new GameObject("SmallRockBuildStep_"+(i+1));group.transform.SetParent(ghostRoot.transform,false);
                var centre=Vector3.zero;foreach(var piece in pieces)centre+=StorageTransforms.Vector(piece.Position);centre/=pieces.Length;
                group.transform.localPosition=centre;
                foreach(var piece in pieces)
                {
                    var copy=CopyMesh(built.transform,group.transform,filters[piece.SourceKey],descriptors[piece.SourceKey],piece,centre);
                    var swapper=copy.AddComponent<StructureGhostSwapper>();swapper._renderer=copy.GetComponent<MeshRenderer>();
                    swapper._originalMaterialList=swapper._renderer.sharedMaterials;swapper._ghostedMaterials=null;swapper._isInitialised=false;
                }
                var ingredient=group.AddComponent<StructureCraftingNodeIngredient>();
                ingredient._colliders=new Il2CppSystem.Collections.Generic.List<Collider>();
                ingredient._activateIngredientRendererReceivers=new Il2CppSystem.Collections.Generic.List<MonoBehaviour>();
                ingredient.OnValidate();ingredient._itemId=FrameConstructionPlan.Stick;ingredient._requiresAllPreviousIngredients=false;
                adjusted._ingredients.Add(ingredient);adjusted.Renderables.Add(group);
            }
            var newLinks=new Il2CppSystem.Collections.Generic.List<StructureCraftingNode.CraftingIngredientLink>();var inserted=false;
            foreach(var link in links)
            {
                if(link.Ingredient?.ItemId!=FrameConstructionPlan.Stick)newLinks.Add(link);
                else if(!inserted){newLinks.Add(adjusted);inserted=true;}
            }
            if(!inserted)newLinks.Add(adjusted);
            var ingredients=new Il2CppSystem.Collections.Generic.List<StructureCraftingRecipeIngredient>();
            foreach(var cost in costs)ingredients.Add(new(){ItemId=cost.ItemId,Count=cost.Count});
            node._recipe._ingredients=ingredients;node._craftingIngredientLinks=newLinks;
            // Hide the obsolete frame's rendering while preserving its native
            // footprint/interaction colliders and all construction controls.
            foreach(var old in oldFrame)
            {
                var renderer=old.GetComponent<Renderer>();
                if(renderer!=null){hidden.Add((renderer,renderer.enabled,renderer.forceRenderingOff));renderer.forceRenderingOff=true;renderer.enabled=false;}
                var swapper=old.GetComponent<StructureGhostSwapper>();
                if(swapper!=null){swappers.Add((swapper,swapper.enabled));swapper.enabled=false;}
            }
            builtRoot.SetActive(true);ghostRoot.SetActive(true);
            StickCost=total;ExtraSticks=plan.ExtraSticks;Ready=true;
            Mod.Info($"SMALL ROCK GROUPED BUILD: {nativeCost} original stick items + {plan.ExtraSticks} extra items for {plan.ExtraPieces} added visible pieces = {total} items, {groups.Length} native steps, {groups.Sum(g=>g.Length)} visible stick pieces. Each extra step supplies up to two pieces.");
        }
        catch
        {
            Ready=false;StickCost=0;ExtraSticks=0;node._recipe._ingredients=oldCosts;node._craftingIngredientLinks=oldLinks;
            foreach(var entry in hidden)if(entry.Renderer){entry.Renderer.forceRenderingOff=entry.Forced;entry.Renderer.enabled=entry.Enabled;}
            foreach(var entry in swappers)if(entry.Swapper)entry.Swapper.enabled=entry.Enabled;
            Object.Destroy(builtRoot);Object.Destroy(ghostRoot);throw;
        }
    }
    private static FramePiece[][] OriginalGroups(GameObject ghost,StructureCraftingNode.CraftingIngredientLink[] links,FrameConstructionPlan plan,int nativeCost)
    {
        var markers=new List<GameObject>();var renderables=new List<GameObject>();
        foreach(var link in links.Where(l=>l.Ingredient?.ItemId==FrameConstructionPlan.Stick))
        {
            if(link.Ingredients!=null)foreach(var marker in link.Ingredients)if(marker!=null&&marker)markers.Add(marker.gameObject);
            if(link.Renderables!=null)foreach(var item in link.Renderables)if(item!=null&&item)renderables.Add(item);
        }
        var byName=plan.Originals.ToDictionary(p=>SourceName(p.SourceKey),StringComparer.Ordinal);
        foreach(var roots in new[]{markers.DistinctBy(g=>g.Pointer).ToArray(),renderables.DistinctBy(g=>g.Pointer).ToArray()})
        {
            if(roots.Length!=nativeCost)continue;
            var groups=new List<FramePiece[]>();var seen=new HashSet<string>(StringComparer.Ordinal);var valid=true;
            foreach(var root in roots)
            {
                if(root.Pointer==ghost.Pointer||!root.transform.IsChildOf(ghost.transform)){valid=false;break;}
                var pieces=new List<FramePiece>();
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    for(var t=filter.transform;t!=null&&t.Pointer!=ghost.transform.Pointer;t=t.parent)
                    {
                        if(!byName.TryGetValue(t.name,out var piece))continue;
                        if(!pieces.Any(p=>p.Id==piece.Id))pieces.Add(piece.Copy());break;
                    }
                }
                if(pieces.Count is <1 or >2||pieces.Any(p=>!seen.Add(p.Id))){valid=false;break;}
                groups.Add(pieces.ToArray());
            }
            if(valid&&seen.Count==plan.OriginalPieces)
            {Mod.Info("SMALL ROCK BUILD: preserved the source's native original-stick group membership and order.");return groups.ToArray();}
        }
        Mod.Info($"SMALL ROCK BUILD: source has {markers.Count} marker entries / {renderables.Count} renderable entries for {nativeCost} items; rebuilding grouped original steps instead of requiring equal counts.");
        return plan.OriginalSteps(nativeCost);
    }
    private static string SourceName(string key)=>key.Split('|')[0].Split('/')[^1].Split(':',2)[1];
    private static bool AncestorName(Transform t,HashSet<string> names)
    {for(var n=0;n<64&&t!=null;n++,t=t.parent)if(names.Contains(t.name))return true;return false;}
    private static GameObject Root(GameObject holder)
    {var root=new GameObject(ApprovedRoot);root.SetActive(false);root.transform.SetParent(holder.transform,false);return root;}
    private static GameObject CopyMesh(Transform holder,Transform parent,MeshFilter source,FrameSource descriptor,FramePiece piece,Vector3 parentOffset)
    {
        var pivot=new GameObject("ApprovedStick_"+piece.Id);pivot.transform.SetParent(parent,false);
        pivot.transform.localPosition=StorageTransforms.Vector(piece.Position)-parentOffset;pivot.transform.localRotation=Quaternion.Euler(StorageTransforms.Vector(piece.Rotation));pivot.transform.localScale=StorageTransforms.Vector(piece.Scale);
        var geometry=new GameObject("SourceFrame");geometry.transform.SetParent(pivot.transform,false);geometry.transform.localPosition=-StorageTransforms.Vector(descriptor.Position);
        var chain=new Stack<Transform>();var t=source.transform;
        while(t!=null&&t.Pointer!=holder.Pointer){chain.Push(t);t=t.parent;}
        if(t==null)throw new InvalidOperationException("Native stick is outside the owned holder.");
        var target=geometry.transform;
        foreach(var original in chain)
        {
            var copy=new GameObject(original.name);copy.layer=original.gameObject.layer;copy.transform.SetParent(target,false);
            copy.transform.localPosition=original.localPosition;copy.transform.localRotation=original.localRotation;copy.transform.localScale=original.localScale;target=copy.transform;
        }
        target.gameObject.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
        target.gameObject.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials;
        return target.gameObject;
    }
    internal static void HideApprovedDuplicates(SmallRockStorageHolder holder)
    {var root=holder.transform.Find(ApprovedRoot);if(root!=null)root.gameObject.SetActive(false);}
}
