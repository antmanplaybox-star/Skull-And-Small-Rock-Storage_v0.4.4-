using System.Text.Json;
using SkullStorage;
using SkullStorage.Core;
using Sons.Crafting.Structures;
using UnityEngine;

var path=args.Length>0?args[0]:"SkullStorage360/Source/src/Assets/SmallRockStorageDesign.json";
var approved=JsonSerializer.Deserialize<FrameDesign>(File.ReadAllBytes(path))!;
var checks=0;
void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}

foreach(var mode in new[]{"twelve-marker-entries","seven-renderable-groups","seven-marker-groups"})
{
    Run(approved,mode,18,16);
}
var odd=approved.Copy();odd.Pieces.Last(p=>!p.Id.StartsWith("original-")).Visible=false;Run(odd,"twelve-marker-entries",17,16);
var single=approved.Copy();var keep=single.Pieces.First(p=>!p.Id.StartsWith("original-")).Id;
foreach(var p in single.Pieces.Where(p=>!p.Id.StartsWith("original-")&&p.Id!=keep))p.Visible=false;
Run(single,"twelve-marker-entries",1,8);
var empty=approved.Copy();foreach(var p in empty.Pieces.Where(p=>!p.Id.StartsWith("original-")))p.Visible=false;
Run(empty,"twelve-marker-entries",0,7);

// Run the production failure/rollback path after part of the ghost has been built.
var failed=new Fixture(approved,"twelve-marker-entries");ApprovedSmallRockDesign.Design=approved;
var oldCosts=failed.Node._recipe._ingredients;var oldLinks=failed.Node._craftingIngredientLinks;
StructureCraftingNodeIngredient.Validations=0;StructureCraftingNodeIngredient.ThrowOnValidation=8;
try{SmallRockConstruction.Configure(failed.Built,failed.Ghost,failed.Node);throw new Exception("Injected failure did not occur.");}
catch(InvalidOperationException ex)when(ex.Message=="Injected setup failure."){}
finally{StructureCraftingNodeIngredient.ThrowOnValidation=0;}
Check(!SmallRockConstruction.Ready,"Failed setup claimed to be ready.");
Check(ReferenceEquals(oldCosts,failed.Node._recipe._ingredients)&&ReferenceEquals(oldLinks,failed.Node._craftingIngredientLinks),"Failed setup did not restore the original recipe/link objects.");
Check(failed.OldMeshes.All(g=>g.activeSelf&&g.GetComponent<MeshRenderer>()!.enabled&&!g.GetComponent<MeshRenderer>()!.forceRenderingOff),"Rollback hid the native frame.");
Check(failed.Ghost.transform.Find(SmallRockConstruction.ApprovedRoot)==null&&failed.Built.transform.Find(SmallRockConstruction.ApprovedRoot)==null,"Rollback leaked a partial owned frame.");
var late=new Fixture(approved,"twelve-marker-entries");var lateCosts=late.Node._recipe._ingredients;var lateLinks=late.Node._craftingIngredientLinks;
Mod.FailOnMessage="SMALL ROCK GROUPED BUILD:";
try{SmallRockConstruction.Configure(late.Built,late.Ghost,late.Node);throw new Exception("Late injected failure did not occur.");}
catch(InvalidOperationException ex)when(ex.Message=="Injected late setup failure."){}
finally{Mod.FailOnMessage="";}
Check(!SmallRockConstruction.Ready&&ReferenceEquals(lateCosts,late.Node._recipe._ingredients)&&ReferenceEquals(lateLinks,late.Node._craftingIngredientLinks),"Late failure left adjusted recipe data behind.");
Check(late.OldMeshes.All(g=>g.GetComponent<MeshRenderer>()!.enabled&&!g.GetComponent<MeshRenderer>()!.forceRenderingOff&&g.GetComponent<StructureGhostSwapper>()!.enabled&&g.activeSelf),"Late rollback did not restore rendering, swappers and active colliders.");
Check(late.Ghost.transform.Find(SmallRockConstruction.ApprovedRoot)==null,"Late rollback leaked an owned ghost.");
RockSocketBindingTests.Run();
PileCapacityTests.Run();
PileWithdrawalTests.Run();
CountReadoutTests.Run();
KelvinNotebookTests.Run();
KelvinSourceLifecycleTests.Run();
KelvinDiscoveryTests.Run();
KelvinGroundPickupTests.Run();
KelvinSearchRadiusTests.Run();
Console.WriteLine($"PASS {checks} production prefab-assembly assertions across legacy/grouped layouts, unused source vertices, paired and odd steps, exact transforms, cost/link ownership, utility preservation and rollback. Engine APIs are stand-ins; game rendering/saves are not executed.");

void Run(FrameDesign design,string mode,int copies,int total)
{
    var fixture=new Fixture(design,mode);ApprovedSmallRockDesign.Design=design;
    StructureCraftingNodeIngredient.Validations=0;StructureCraftingNodeIngredient.ThrowOnValidation=0;
    var oldFrame=fixture.OldMeshes.ToArray();var sourceMesh=fixture.Mesh;var sourceMaterial=fixture.Material;
    var other=fixture.OtherLink;
    SmallRockConstruction.Configure(fixture.Built,fixture.Ghost,fixture.Node);
    Check(SmallRockConstruction.Ready&&SmallRockConstruction.StickCost==total,"Production setup fell back instead of accepting seven items/twelve native pieces.");
    Check(fixture.Node._recipe._ingredients.Single(i=>i.ItemId==392).Count==total,"Native recipe has wrong grouped cost.");
    Check(fixture.Node._recipe._ingredients.Single(i=>i.ItemId==415).Count==2,"Another material's cost changed.");
    Check(ReferenceEquals(fixture.Node._craftingIngredientLinks.Single(l=>l.Ingredient.ItemId==415),other),"Another material's construction link changed.");
    var link=fixture.Node._craftingIngredientLinks.Single(l=>l.Ingredient.ItemId==392);
    Check(link.Ingredient.Count==total&&link.Ingredients.Count==total&&link.Renderables.Count==total,"One-item construction groups are not one-to-one with recipe costs.");
    var sizes=link.Ingredients.Select(i=>i.GetComponentsInChildren<MeshRenderer>(true).Length).ToArray();
    Check(sizes.Take(7).SequenceEqual(new[]{2,2,2,1,2,2,1}),"Vanilla single-piece fourth/seventh steps changed.");
    Check(sizes.Skip(7).All(n=>n==2||n==1)&&sizes.Skip(7).Sum()==copies,"Extra steps lose visible copies.");
    if(copies>0)Check(sizes[^1]==(copies%2==0?2:1),"Odd final piece was not grouped by itself.");
    Check(sizes.Sum()==12+copies,"Ghost groups do not cover the complete visible design.");
    Check(oldFrame.All(g=>!g.GetComponent<MeshRenderer>()!.enabled&&g.GetComponent<MeshRenderer>()!.forceRenderingOff),"Old frame remains visible underneath new ghost geometry.");
    Check(oldFrame.All(g=>!g.GetComponent<StructureGhostSwapper>()!.enabled),"Obsolete ghost swappers could reactivate the old drawing.");
    Check(oldFrame.All(g=>g.activeSelf&&g.GetComponent<BoxCollider>()!=null),"Retiring the old drawing disabled a native interaction collider.");
    Check(fixture.Ghost.activeSelf&&fixture.Ghost.GetComponent<BoxCollider>()!=null,"Construction controls/footprint were disabled.");
    Check(fixture.Snow.activeSelf&&fixture.Snow.GetComponent<MeshRenderer>()!.enabled,"Native utility effect was hidden.");
    var builtRoot=fixture.Built.transform.Find(SmallRockConstruction.ApprovedRoot)!;
    Check(builtRoot.GetComponentsInChildren<MeshRenderer>(true).Length==copies,"Finished prefab lacks approved copies.");
    Check(fixture.BuiltRenderables.GetComponentsInChildren<MeshRenderer>(true).Length==12,"Original finished-frame meshes changed.");
    Check(builtRoot.GetComponentsInChildren<StructureCraftingNodeIngredient>(true).Length==0,"Finished frame contains construction gameplay markers.");
    Check(fixture.Mesh.vertexCount==2820&&ReferenceEquals(fixture.Mesh,sourceMesh),"Source mesh was modified or unused native vertices were rejected.");
    var ghostRoot=fixture.Ghost.transform.Find(SmallRockConstruction.ApprovedRoot)!;
    var meshRenderers=ghostRoot.GetComponentsInChildren<MeshRenderer>(true);
    Check(meshRenderers.All(r=>ReferenceEquals(r.sharedMaterials[0],sourceMaterial)),"Native material references were replaced globally.");
    Check(ghostRoot.GetComponentsInChildren<StructureGhostSwapper>(true).Length==12+copies,"Every visual piece needs a native ghost material swapper.");
    for(var i=0;i<link.Ingredients.Count;i++)
    {
        var step=link.Ingredients[i];Check(step._itemId==392&&!step._requiresAllPreviousIngredients,"Group marker has wrong ingredient identity or completion gate.");
        Check(ReferenceEquals(step.gameObject,link.Renderables[i]),"Renderer and ingredient arrays have different step ordering.");
        foreach(var pivot in step.transform.Children.Where(t=>t.name.StartsWith("ApprovedStick_")))
        {
            var piece=design.Pieces.Single(p=>"ApprovedStick_"+p.Id==pivot.name);
            var position=pivot.localPosition+step.transform.localPosition;
            Check(Near(position,DesignerRuntime.Vector(piece.Position))&&pivot.localRotation==Quaternion.Euler(DesignerRuntime.Vector(piece.Rotation))&&pivot.localScale==DesignerRuntime.Vector(piece.Scale),"A grouped pivot lost its approved pose or was translated twice.");
        }
    }
    if(mode!="twelve-marker-entries")
    {
        var first=link.Ingredients[0].transform.Children.Select(t=>t.name).ToArray();
        Check(first.SequenceEqual(new[]{"ApprovedStick_original-11","ApprovedStick_original-10"}),"Native original group membership/order was not preserved.");
    }
}
bool Near(Vector3 a,Vector3 b)=>MathF.Abs(a.x-b.x)<1e-6f&&MathF.Abs(a.y-b.y)<1e-6f&&MathF.Abs(a.z-b.z)<1e-6f;

internal sealed class Fixture
{
    internal readonly GameObject Built=new("SmallRockStorage_Built"),Ghost=new("SmallRockStorage_Ghost");
    internal readonly Mesh Mesh=new(){name="BranchABMesh",vertexCount=2820};
    internal readonly Material Material=new(){name="NativeWood"};
    internal readonly StructureCraftingNode Node;
    internal readonly StructureCraftingNode.CraftingIngredientLink OtherLink=new(){_Ingredient_k__BackingField=new(){ItemId=415,Count=2}};
    internal readonly List<GameObject> OldMeshes=new();
    internal readonly GameObject BuiltRenderables,Snow;
    internal Fixture(FrameDesign design,string mode)
    {
        BuiltRenderables=Child(Built,"Renderables");var ghostRenderables=Child(Ghost,"Renderables");
        var plan=new FrameConstructionPlan(design);
        foreach(var piece in plan.Originals)MeshObject(BuiltRenderables,Leaf(piece.SourceKey));
        Snow=Child(Ghost,"SnowRemover");Snow.AddComponent<MeshFilter>().sharedMesh=new(){name="Cube",vertexCount=24};Snow.AddComponent<MeshRenderer>().sharedMaterials=new[]{Material};
        Node=Ghost.AddComponent<StructureCraftingNode>();Ghost.AddComponent<BoxCollider>();
        Node._recipe._ingredients.Add(new(){ItemId=392,Count=7});Node._recipe._ingredients.Add(new(){ItemId=415,Count=2});
        var link=new StructureCraftingNode.CraftingIngredientLink{_Ingredient_k__BackingField=new(){ItemId=392,Count=7}};
        if(mode=="twelve-marker-entries")
        {
            foreach(var piece in plan.Originals)
            {var go=MeshObject(ghostRenderables,Leaf(piece.SourceKey));OldMesh(go);link._ingredients.Add(go.AddComponent<StructureCraftingNodeIngredient>());link.Renderables.Add(go);}
        }
        else
        {
            var order=plan.Originals.Reverse().ToArray();var at=0;
            foreach(var size in new[]{2,2,2,1,2,2,1})
            {
                var group=Child(ghostRenderables,"OriginalGroup_"+at);
                for(var i=0;i<size;i++){var go=MeshObject(group,Leaf(order[at++].SourceKey));OldMesh(go);if(mode=="seven-renderable-groups")link._ingredients.Add(go.AddComponent<StructureCraftingNodeIngredient>());}
                if(mode=="seven-marker-groups")link._ingredients.Add(group.AddComponent<StructureCraftingNodeIngredient>());
                else link.Renderables.Add(group);
            }
        }
        Node._craftingIngredientLinks.Add(link);Node._craftingIngredientLinks.Add(OtherLink);
    }
    private GameObject MeshObject(GameObject parent,string name)
    {var go=Child(parent,name);go.AddComponent<MeshFilter>().sharedMesh=Mesh;go.AddComponent<MeshRenderer>().sharedMaterials=new[]{Material};return go;}
    private void OldMesh(GameObject go)
    {OldMeshes.Add(go);go.AddComponent<BoxCollider>();go.AddComponent<StructureGhostSwapper>()._renderer=go.GetComponent<MeshRenderer>()!;}
    private static GameObject Child(GameObject parent,string name){var go=new GameObject(name);go.transform.SetParent(parent.transform,false);return go;}
    private static string Leaf(string key)=>key.Split('|')[0].Split('/')[^1].Split(':',2)[1];
}

