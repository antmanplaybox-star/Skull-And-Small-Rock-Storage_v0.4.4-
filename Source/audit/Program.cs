using Mono.Cecil;
using System.Security.Cryptography;
using System.Text.Json;

if(args.Length==3&&args[0]=="--pickup-crash-regression")
{
    using var current=ModuleDefinition.ReadModule(args[1]);PickupHookCrashGuard.Check(current);
    using var previous=ModuleDefinition.ReadModule(args[2]);
    var rejected=false;
    try{PickupHookCrashGuard.Check(previous);}
    catch(InvalidOperationException ex)when(ex.Message.Contains("SpawnInitialize"))
    {rejected=true;Console.WriteLine("PASS v0.4.0 rejected by the reported SpawnInitialize crash regression guard.");}
    if(!rejected)throw new Exception("The crash guard did not reject v0.4.0.");
    return;
}
if(args.Length!=4)throw new ArgumentException("Expected mod DLL, game directory, manifest, SonsSdk DLL.");
using var mod=ModuleDefinition.ReadModule(args[0]);
using var game=ModuleDefinition.ReadModule(Path.Combine(args[1],"Sons.dll"));
using var vail=ModuleDefinition.ReadModule(Path.Combine(args[1],"Sons.Ai.Vail.dll"));
using var sdk=ModuleDefinition.ReadModule(args[3]);
var types=mod.Types.SelectMany(Walk).ToArray();var methods=types.SelectMany(t=>t.Methods).ToArray();var calls=methods.SelectMany(Calls).ToArray();
var main=types.Single(t=>t.FullName=="SkullStorage.Mod");var hooks=main.NestedTypes.Single(t=>t.Name=="Hooks");
var manager=types.Single(t=>t.Name=="SkullStorageManager");var small=types.Single(t=>t.Name=="SmallRockStorageHolder");var skull=types.Single(t=>t.Name=="SkullStorageHolder");
var targets=new[]{
("Sons.Crafting.Structures.ScrewStructureManager","OnBeforeLoad","BeforeStructureLoad"),
("Sons.Weapon.BlueprintBookController","Initialize","BeforeBook"),
("Sons.Weapon.BlueprintBookController","UpdatePageLocalization","BookLabels"),
("Sons.Inventory.StructureStorage","ValidateItemPlacement","ValidateStorage"),
("Sons.Inventory.ItemInstanceManager","TryAddItems","AddItems"),
("Sons.Inventory.ItemInstanceManager","TryAddItem","AddInstance"),
("Sons.Inventory.ItemInstanceManager","DeserializeItemsFromExternalData","Deserialized"),
("Sons.Inventory.InWorldLayoutItemGroup","Sons_Ai_Vail_Inventory_IVailDropTarget_TryAddItem","AiDeposit"),
("Sons.Inventory.InWorldLayoutItemGroup","GetNonUniqueCollectionValues","SmallRockVisualCounts"),
("Sons.Inventory.InWorldLayoutItemGroup","RefreshItems","SmallRockPositions"),
("Sons.Inventory.InWorldLayoutItemGroup","Update","SmallRockReadout"),
("Sons.Inventory.InWorldLayoutItemGroup","TryAddItem","SmallRockContentsChanged"),
("Sons.Inventory.InWorldLayoutItemGroup","TryRemoveItem","SmallRockContentsChanged")};
foreach(var(type,name,hook)in targets)
{
    var managed=hooks.Methods.Single(m=>m.Name==hook);var inputs=managed.Parameters.Where(p=>!p.Name.StartsWith("__")).ToArray();
    var matches=game.Types.Single(t=>t.FullName==type).Methods.Where(m=>m.Name==name);
    if(name=="RefreshItems")matches=matches.Where(m=>m.Parameters.Count==0);
    var native=matches.Single(m=>inputs.All(p=>m.Parameters.Any(n=>n.Name==p.Name&&N(n.ParameterType)==N(p.ParameterType))));
    Assert(!native.IsAbstract,"Abstract native patch target");
    foreach(var p in managed.Parameters)
    {
        if(p.Name=="__instance")Assert(!native.IsStatic&&p.ParameterType.FullName==type,"Wrong native instance");
        else if(p.Name=="__result")Assert(N(p.ParameterType)==N(native.ReturnType),"Wrong result binding");
        else Assert(native.Parameters.Any(n=>n.Name==p.Name&&N(n.ParameterType)==N(p.ParameterType)),"Wrong native parameter binding");
    }
    Console.WriteLine($"PASS native signature: {type}.{name} -> {hook}");
}
Assert(Calls(main.Methods.Single(m=>m.Name=="InstallHooks")).Count(c=>c.Name=="Patch")==13,"Unexpected native interception count");
Assert(Calls(manager.Methods.Single(m=>m.Name=="Initialize")).Count(c=>c.Name=="RegisterTypeInIl2Cpp")==3,"Unexpected injected marker count");
var ids=sdk.Types.Single(t=>t.FullName=="SonsSdk.ItemTools").NestedTypes.Single(t=>t.Name=="Identifiers");
foreach(var(name,value)in new[]{("Skull",430),("Rock",393),("SmallRock",476),("Stick",392),("BlueprintStorageRocks",607)})
    Assert((int)ids.Fields.Single(f=>f.Name==name).Constant==value,"SDK ID mismatch: "+name);
Console.WriteLine("PASS thirteen concrete native storage targets, two private holders plus own source lifecycle marker and matching SDK item IDs; no open-generic patches.");

var setup=Calls(main.Methods.Single(m=>m.Name=="OnInitializeMod")).ToArray();
Assert(!setup.Any(c=>c.DeclaringType.Namespace.StartsWith("UnityEngine")||c.Name is "Ensure" or "Patch"),"Native setup moved into menu startup");
Assert(!calls.Any(c=>c.Name is "FindObjectsOfType" or "FindObjectsOfTypeAll" or "RegisterBeforeSaveCallback" or "UnregisterBeforeSaveCallback" or "ClearActionCallbacks"),"Unscoped world discovery/weak native save callback added");
var scanOwner=methods.Single(m=>Calls(m).Any(c=>c.Name=="FindObjectsByType"));
Assert(scanOwner.DeclaringType.Name=="KelvinSmallRockDiscovery"&&scanOwner.Name=="InspectLoadedPickups"&&
    Calls(scanOwner).OfType<GenericInstanceMethod>().Any(c=>c.Name=="Of"&&c.GenericArguments.Single().FullName=="Sons.Gameplay.PickUp"),
    "The scene snapshot must be limited to real pickup components in the throttled Kelvin fallback");
Assert(!calls.Any(c=>c.DeclaringType.FullName=="System.IO.File"),"Release depends on external layout files");
Assert(!types.Any(t=>t.Name is "DesignerPanel" or "DesignerRuntime" or "DesignerConfig" or "RockSocketPanel" or "RockSocketPreview" or "RockSocketFiles" or "FrameMeshReader" or "FrameRig"),"Editor/preview/GPU mesh tooling leaked into the release");
Assert(!calls.Any(c=>c.DeclaringType.Namespace.StartsWith("SUI")&&c.DeclaringType.Name!="SettingsRegistry"||c.Name=="AsyncGPUReadback"),"Editor UI/GPU extraction is active in the release");
Console.WriteLine("PASS native setup timing, no external profile dependency, no editors/preview or weak save callbacks; only the active-order typed pickup snapshot is allowed.");

var create=Calls(manager.Methods.Single(m=>m.Name=="Create")).ToArray();
Assert(create.Count(c=>c.Name=="Instantiate")==3,"Native recipe/built/ghost cloning changed");
Assert(create.Any(c=>c.Name=="CaptureTemplate"),"Baked sockets are not applied before prefab registration/save loading");
Assert(Calls(manager.Methods.Single(m=>m.Name=="Ensure")).Count(c=>c.Name=="AddRecipe")==4&&Calls(manager.Methods.Single(m=>m.Name=="Ensure")).Count(c=>c.Name=="RegisterEntity")==4,"Both native databases/prefabs are not registered");
foreach(var name in new[]{"EnsureFreeRecipeId","EnsureFreePrefabId"})Assert(manager.Methods.Any(m=>m.Name==name),"ID collision guard missing");
var page=Calls(manager.Methods.Single(m=>m.Name=="EnsureBookPage")).ToArray();
Assert(page.Count(c=>c.DeclaringType.Name=="BlueprintBookPageData"&&c.Name==".ctor")==1&&page.Any(c=>c.Name=="set__topRecipe")&&page.Any(c=>c.Name=="set__bottomRecipe"),"Storage recipes do not share one book page");
var rules=types.Single(t=>t.Name=="SmallRockRules");
Assert((int)rules.Fields.Single(f=>f.Name=="RecipeId").Constant==817220&&(int)rules.Fields.Single(f=>f.Name=="GhostPrefabId").Constant==817219,"Small-rock save identities changed");
Console.WriteLine("PASS owned prefab clones, both recipe databases, before-load baked template, ID collision guards and shared two-structure book page.");

var capacity=types.Single(t=>t.Name=="SmallRockCapacity");
Assert((int)capacity.Fields.Single(f=>f.Name=="Total").Constant==360&&(int)capacity.Fields.Single(f=>f.Name=="VisibleLimit").Constant==256,"360/256 constants are wrong");
var binding=types.Single(t=>t.Name=="RockSocketBinding");var bindCalls=binding.Methods.SelectMany(Calls).ToArray();
foreach(var name in new[]{"set__maxAmount","set__layoutItems","set__availableLayoutItemIndexes","set__layoutItemIndexesUsed","set__isOneToOneCollection"})Assert(bindCalls.Any(c=>c.Name==name),"Missing native cap/layout write: "+name);
Assert(bindCalls.Any(c=>c.DeclaringType.Name=="SmallRockQuota"&&c.Name=="Configure"),"Socket setup omits real inventory quota");
Assert(Calls(small.Methods.Single(m=>m.Name=="Apply")).Any(c=>c.DeclaringType.Name=="SmallRockQuota"&&c.Name=="Configure"),"Real quota not restored at native setup/deserialization");
var quota=types.Single(t=>t.Name=="SmallRockQuota");Assert(quota.Methods.SelectMany(Calls).Any(c=>c.Name=="SetItemMaxCount"),"Native inventory maximum is not configured");
Assert(methods.Where(m=>Calls(m).Any(c=>c.Name=="set__maxAmount")).All(m=>m.DeclaringType.Name is "SmallRockStorageHolder" or "RockSocketBinding"),"Capacity writes escaped custom small-rock placement");
Assert(Calls(small.Methods.Single(m=>m.Name=="Owns")).OfType<GenericInstanceMethod>().Any(c=>c.Name=="GetComponentInParent"&&c.GenericArguments.Single().Name=="SmallRockStorageHolder"),"Small-rock setup lacks own-holder scope");
var counts=types.Single(t=>t.Name=="SmallRockPileCounts");var countCalls=counts.Methods.SelectMany(Calls).ToArray();
Assert(countCalls.OfType<GenericInstanceMethod>().Any(c=>c.Name=="GetComponentInParent"&&c.GenericArguments.Single().Name=="SmallRockStorageHolder")&&countCalls.Any(c=>c.Name=="VisibleCount")&&countCalls.Any(c=>c.Name=="GetItemCount"),"Visible count does not use scoped real inventory quantity");
Assert(!countCalls.Any(c=>c.Name.StartsWith("set_")||c.Name is "Instantiate" or "TryAddItems" or "RemoveItems"),"Visual count mapping mutates contents or creates objects");
Assert(countCalls.Any(c=>c.Name=="get_activeSelf")&&!countCalls.Any(c=>c.Name=="get__layoutItemIndexesUsed"),"Current visual count still trusts stale native pool indexes");
Assert(Calls(hooks.Methods.Single(m=>m.Name=="SmallRockVisualCounts")).Any(c=>c.DeclaringType.Name=="SmallRockPileCounts"&&c.Name=="Apply"),"Native non-unique visual hook is not wired");
Assert(Calls(hooks.Methods.Single(m=>m.Name=="SmallRockPositions")).Any(c=>c.Name=="ApplyPlacement"),"Cached approved poses are not stabilized after native visual refresh");
Console.WriteLine("PASS 360 native capacity, 256 bounded native visuals, scope guards, native index/quota updates and read-only visual-count correction.");

var pileSync=types.Single(t=>t.Name=="SmallRockPileSync");var syncCalls=pileSync.Methods.SelectMany(Calls).ToArray();
Assert(syncCalls.OfType<GenericInstanceMethod>().Any(c=>c.Name=="GetComponentInParent"&&c.GenericArguments.Single().Name=="SmallRockStorageHolder"),"Pile synchronization escaped the owned holder");
foreach(var name in new[]{"GetItemCount","VisibleCount","get_activeSelf","SetActive","get__layoutItemIndexesUsed","get__availableLayoutItemIndexes"})
    Assert(syncCalls.Any(c=>c.Name==name),"Missing native visual reconciliation operation: "+name);
Assert(!syncCalls.Any(c=>c.Name is "TryAddItems" or "RemoveItems" or "SetItemMaxCount" or "set_Count" or "Instantiate" or "set_localPosition" or "set_localRotation" or "set_localScale"),"Pile synchronization alters inventory, models or approved transforms");
Assert(pileSync.Fields.Any(f=>f.Name=="_stored")&&pileSync.Fields.Any(f=>f.Name=="_objects")&&pileSync.Fields.Any(f=>f.Name=="_syncing"),"Cached bounded visual sync/reentrancy guard missing");
Assert(Calls(small.Methods.Single(m=>m.Name=="RefreshPile")).Any(c=>c.DeclaringType.Name=="SmallRockPileSync"&&c.Name=="Refresh"),"Owned holder does not use production pile synchronization");
foreach(var name in new[]{"SmallRockContentsChanged","SmallRockPositions","SmallRockReadout"})
    Assert(Calls(hooks.Methods.Single(m=>m.Name==name)).Any(c=>c.Name=="RefreshPile"),"Pile synchronization is not connected after transfer/refresh/update: "+name);
Console.WriteLine("PASS owned actual content-root reconciliation, synchronized native index pools, no inventory/pose/model writes and cached update fallback.");

var readout=types.Single(t=>t.Name=="SmallRockCountReadout");var readoutCalls=readout.Methods.SelectMany(Calls).ToArray();
Assert(readoutCalls.OfType<GenericInstanceMethod>().Any(c=>c.Name=="GetComponentInParent"&&c.GenericArguments.Single().Name=="SmallRockStorageHolder"),"Readout scope escaped own holder");
foreach(var name in new[]{"get__itemId","get__uiIsActive","get__showCountReadoutUi","GetUiToggler","get__countReadoutUiElement","GetItemCount","set_text"})
    Assert(readoutCalls.Any(c=>c.Name==name),"Readout misses native field/operation: "+name);
Assert(readoutCalls.Where(c=>c.Name.StartsWith("set_")).All(c=>c.Name=="set_text"),"Readout mutates native data beyond its text label");
Assert(!readoutCalls.Any(c=>c.Name is "GetCurrentCount" or "GetNonUniqueCollectionValues" or "TryAddItems" or "RemoveItems" or "Instantiate"),"Readout uses scaled visual counts or changes inventory/models");
Assert(Calls(hooks.Methods.Single(m=>m.Name=="SmallRockReadout")).Any(c=>c.DeclaringType.Name=="SmallRockCountReadout"&&c.Name=="Refresh"),"Native Update readout hook is not wired");
var install=main.Methods.Single(m=>m.Name=="InstallHooks");var installIl=install.Body.Instructions;
var readoutHookIndex=installIl.Select((op,index)=>(op,index)).Single(x=>x.op.OpCode==Mono.Cecil.Cil.OpCodes.Ldstr&&x.op.Operand as string=="SmallRockReadout").index;
Assert(installIl[readoutHookIndex-1].OpCode==Mono.Cecil.Cil.OpCodes.Ldnull,"Readout was installed as a prefix, allowing native Update to overwrite it");
var transferHookIndexes=installIl.Select((op,index)=>(op,index)).Where(x=>x.op.OpCode==Mono.Cecil.Cil.OpCodes.Ldstr&&x.op.Operand as string=="SmallRockContentsChanged").Select(x=>x.index).ToArray();
Assert(transferHookIndexes.Length==2&&transferHookIndexes.All(i=>installIl[i-1].OpCode==Mono.Cecil.Cil.OpCodes.Ldnull),"Visual transfer reconciliation is not installed after both native add/remove operations");
Console.WriteLine("PASS after-native-Update count text refresh, own active holder/UI scope and real saved item quantity without visual/inventory changes.");

var bookArt=types.Single(t=>t.Name=="StorageBookArt");var artCalls=bookArt.Methods.SelectMany(Calls).ToArray();
Assert(artCalls.Any(c=>c.Name=="GetManifestResourceStream")&&artCalls.Any(c=>c.DeclaringType.Name=="ImageConversion"&&c.Name=="LoadImage"),"Uploaded book art is not loaded from an embedded PNG");
Assert(!artCalls.Any(c=>c.Name is "GetPixels32" or "SetPixels32" or "ReadPixels" or "Blit" or "set_requestedMipmapLevel"),"Uploaded artwork is edited/copied or depends on native streamed texture");
Assert(Calls(hooks.Methods.Single(m=>m.Name=="BookLabels")).Any(c=>c.DeclaringType.Name=="StorageBookArt"&&c.Name=="Refresh")&&artCalls.Any(c=>c.Name=="SetBaseColorMapTexture"),"Active native book material is not refreshed");
Console.WriteLine("PASS complete embedded book PNG, unchanged pixel-loading path, active page material refresh and no texture streaming/GPU readback.");

var placement=types.Single(t=>t.Name=="SkullPlacement");
Assert(!placement.Methods.SelectMany(Calls).Any(c=>c.Name is "set__maxAmount" or "SetItemMaxCount" or "TryAddItems" or "RemoveItems"),"Skull calibration changes capacity/counts");
Assert(Calls(skull.Methods.Single(m=>m.Name=="Apply")).Any(c=>c.Name=="ApplyPlacement"),"Skull calibrated poses were removed");
Assert(!calls.Any(c=>c.DeclaringType.Name=="ItemData"&&c.Name.StartsWith("set_")),"Global item assets modified");
foreach(var(name,hash)in new[]{("SkullStorage.ApprovedSmallRockSockets.json","0c8c69124a4a1095bdadde7174d9a046a2ddf43afad47ceb235046a5bd770999"),("SkullStorage.ApprovedSmallRockDesign.json","1779e7552298c84e35771714cf3cb59be192b359c7fc5b1a4c8726ad9222908f"),("SkullStorage.CalibratedLayout.json","d3cc21bf61a8b9d03b32a3281419ec53c129fc222991e2b510f6712ff6441e6e"),("SkullStorage.Assets.BookArtwokPage.png","f54b75a28d3dcc7c70af027bce5b87f07070fc1bd693d9255daacc97e0ed5a31")})
{
    using var stream=mod.Resources.OfType<EmbeddedResource>().Single(r=>r.Name==name).GetResourceStream();using var sha=SHA256.Create();
    Assert(Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant()==hash,"Embedded calibration changed: "+name);
}
var construction=types.Single(t=>t.Name=="SmallRockConstruction");
Assert(Calls(construction.Methods.Single(m=>m.Name=="Configure")).Any(c=>c.Name=="AdditionalSteps"),"Paired 16-stick construction changed");
Console.WriteLine("PASS unchanged exact socket/frame/skull calibration resources, paired native construction and no global item/vanilla quota writes.");
using var embedded=JsonDocument.Parse(new StreamReader(mod.Resources.OfType<EmbeddedResource>().Single(r=>r.Name.EndsWith("manifest.json")).GetResourceStream()).ReadToEnd());
using var manifest=JsonDocument.Parse(File.ReadAllText(args[2]));
foreach(var p in new[]{"id","name","author","version","loaderVersion","type","platform"})Assert(embedded.RootElement.GetProperty(p).GetString()==manifest.RootElement.GetProperty(p).GetString(),"Manifest mismatch: "+p);
Assert(manifest.RootElement.GetProperty("id").GetString()=="SkullStorage"&&mod.Assembly.Name.Version.ToString(3)==manifest.RootElement.GetProperty("version").GetString(),"Assembly identity/version mismatch");
Assert(!methods.Any(m=>m.IsPInvokeImpl),"Custom native imports were added");
KelvinAudit.Run(mod,game,vail);
Console.WriteLine("Static audit passed. This does not execute the game's native implementations.");

static string N(TypeReference type)=>type.FullName.TrimEnd('&');
static IEnumerable<TypeDefinition> Walk(TypeDefinition type){yield return type;foreach(var child in type.NestedTypes.SelectMany(Walk))yield return child;}
static IEnumerable<MethodReference> Calls(MethodDefinition m)=>m.HasBody?m.Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>():Enumerable.Empty<MethodReference>();
static void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
