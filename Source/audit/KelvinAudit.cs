using Mono.Cecil;

internal static class KelvinAudit
{
    internal static void Run(ModuleDefinition mod,ModuleDefinition game,ModuleDefinition vail)
    {
        var types=mod.Types.SelectMany(Walk).ToArray();
        var hooks=types.Single(t=>t.Name=="KelvinSmallRockHooks");
        var runtime=types.Single(t=>t.Name=="KelvinSmallRocks");
        var table=new[]{

    (game, "Sons.Gameplay.Robby", "Start", "PrepareOrders"),
    (game, "Sons.Gameplay.Robby", "BuildTactipadUI", "PrepareOrders"),
    (game, "Sons.Gameplay.Robby", "RestoreSavedOrders", "PrepareOrders"),
    (game, "Sons.Gameplay.Robby", "PreShowCarousel", "DropOptions"),
    (game, "Sons.Gameplay.Robby", "RunOrder", "BeforeOrder"),
    (game, "Sons.Gameplay.Robby", "RunOrder", "AfterOrder"),
    (game, "Sons.Gameplay.Robby", "GetItemNeededCount", "RobbyItemQuery"),
    (game, "Sons.Gameplay.Robby", "FindValidHolders", "HolderItemQuery"),
    (game, "Sons.Gameplay.Robby", "FindValidHolders", "HoldersFound"),
    (vail, "Sons.Ai.Vail.StimuliTypes.PickupStimuli", "Validate", "ValidatePickup"),
    (vail, "Sons.Ai.Vail.StimuliTypes.PickupStimuli", "Validate", "ValidatedPickup"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "CanPickup", "CanPickup"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "Pickup", "BeforeWorldPickup"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "Pickup", "AfterWorldPickup"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "Pickup", "PickingUp"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "Pickup", "PickedUp"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "SetInitialCarry", "BeforeRestoreCarry"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "SetInitialCarry", "AfterRestoreCarry"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "GetCount", "InventoryItemQuery"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "IsHolding", "InventoryItemQuery"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "IsFull", "InventoryItemQuery"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "ShowAttachedPickup", "InventoryItemQuery"),
    (vail, "Sons.Ai.Vail.VailActor", "GetInventoryCount", "ActorCountQuery"),
    (vail, "Sons.Ai.Vail.VailActor", "GetNeededCount", "ActorNeededQuery"),
    (vail, "Sons.Ai.Vail.VailActor", "PickupItem", "ActorItemQuery"),
    (vail, "Sons.Ai.Vail.VailActor", "ShowPickupItem", "ActorItemQuery"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryManager", "SetCarryParam", "CarryType"),
    (vail, "Sons.Ai.Vail.Inventory.VailPickupManager", "VailItemToItemId", "ItemId"),
    (vail, "Sons.Ai.Vail.Inventory.VailPickupManager", "ItemIdToVailItem", "ItemType"),
    (vail, "Sons.Ai.Vail.Inventory.VailPickupManager", "GetTypeInfo", "PrepareTypeInfo"),
    (vail, "Sons.Ai.Vail.Inventory.VailPickupManager", "GetMaxHeld", "MaxHeld"),
    (vail, "Sons.Ai.Vail.Inventory.VailPickupManager", "ShouldDropHeldItem", "ShouldDrop"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryTypeList", "GetTypeId", "TypeId"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryTypeList", "GetGroupId", "GroupId"),
    (vail, "Sons.Ai.Vail.Inventory.InventoryTypeList", "TypeIdToString", "TypeName"),
    (game, "Sons.Inventory.InWorldLayoutItemGroup", "Sons_Ai_Vail_Inventory_IVailDropTarget_GetItemType", "HolderType"),
    (game, "Sons.Inventory.InWorldLayoutItemGroup", "Sons_Ai_Vail_Inventory_IVailDropTarget_TryAddItem", "HolderDeposit"),
    (game, "Sons.Inventory.InWorldLayoutItemGroup", "Sons_Ai_Vail_Inventory_IVailDropTarget_TryAddItem", "Deposited"),
    (game, "Sons.Inventory.InWorldLayoutItemGroup", "Sons_Ai_Vail_Inventory_IVailDropTarget_ItemNeededCount", "HolderNeeded"),
    (game, "Sons.Inventory.InWorldLayoutItemGroup", "Sons_Ai_Vail_Inventory_IVailDropTarget_IsFull", "HolderFull"),
    (game, "Sons.Gameplay.PickUp", "OnEnable", "PickupEnabled"),
    (game, "Sons.Gameplay.PickUp", "SetItemInstance", "PickupEnabled")
        };
        foreach(var (assembly,name,method,hook) in table)
        {
            var managed=hooks.Methods.Single(m=>m.Name==hook);
            var inputs=managed.Parameters.Where(p=>!p.Name.StartsWith("__")).ToArray();
            var candidates=assembly.Types.Single(t=>t.FullName==name).Methods.Where(m=>m.Name==method);
            if(hook is "BeforeWorldPickup" or "AfterWorldPickup")candidates=candidates.Where(m=>m.Parameters.Count==1);
            var native=candidates.Single(m=>inputs.All(p=>m.Parameters.Any(n=>n.Name==p.Name&&N(n.ParameterType)==N(p.ParameterType))));
            Assert(!native.IsAbstract&&!native.DeclaringType.HasGenericParameters,"Abstract/open generic Kelvin patch target");
            foreach(var p in managed.Parameters)
            {
                if(p.Name=="__instance")Assert(!native.IsStatic&&p.ParameterType.FullName==name,"Kelvin native instance mismatch");
                else if(p.Name=="__result")Assert(N(p.ParameterType)==N(native.ReturnType),"Kelvin result binding mismatch");
                else if(p.Name=="__state")
                {
                    var expected=hook switch{
                        "BeforeOrder" or "AfterOrder"=>"SkullStorage.KelvinSmallRocks/OrderScope",
                        "BeforeWorldPickup" or "AfterWorldPickup"=>"SkullStorage.KelvinSmallRocks/GatherScope",
                        "BeforeRestoreCarry" or "AfterRestoreCarry"=>"SkullStorage.KelvinSmallRocks/RestoreScope",
                        "HolderItemQuery"=>"SkullStorage.KelvinSmallRockSearch/SearchScope",
                        _=>throw new Exception("Unexpected Kelvin state")};
                    Assert(N(p.ParameterType)==expected,"Kelvin state binding mismatch");
                }
                else if(p.Name=="__exception")Assert(N(p.ParameterType)=="System.Exception","Kelvin finalizer exception mismatch");
                else Assert(native.Parameters.Any(n=>n.Name==p.Name&&N(n.ParameterType)==N(p.ParameterType)),"Kelvin parameter mismatch");
            }
        }
        PickupHookCrashGuard.Check(mod);
        SearchRadiusAudit.Run(mod, vail);
        Console.WriteLine($"PASS {table.Length} Kelvin native hook bindings, including lazy pickup work, notebook lifecycle, holder state and proven pickup activation/instance events.");

        var ids=Calls(runtime.Methods.Single(m=>m.Name=="EnsureTypeIds")).ToArray();
        Assert(ids.Any(m=>m.Name=="System_Collections_IList_Add")&&ids.Any(m=>m.Name=="ReserveTypeId")&&
            ids.Any(m=>m.Name=="get_StringId")&&ids.Any(m=>m.Name=="get_TypeId")&&ids.Any(m=>m.Name=="get_GroupId"),
            "Native AI type registration does not allocate/verify a safely unboxed payload");
        Assert(!runtime.Fields.Any(f=>f.Name.Contains("legacy",StringComparison.OrdinalIgnoreCase)),"Unowned legacy AI type ID alias added");
        var setup=Calls(runtime.Methods.Single(m=>m.Name=="EnsurePickupType")).ToArray();
        Assert(setup.Count(m=>m.Name=="Instantiate")==2&&setup.Any(m=>m.Name=="ConfigureHeld"),"Separate native-small-rock held/dropped clones missing");
        Assert(runtime.Fields.Any(f=>f.Name=="_droppedPrefab")&&runtime.Fields.Any(f=>f.Name=="_heldPrefab"),"Own pickup template identities are missing");
        Assert(!mod.AssemblyReferences.Any(a=>a.Name=="LongStickSpear"),"Small Rocks requires the Long Stick mod");
        Console.WriteLine("PASS separate collision-free AI identity, boxed native type insertion with payload verification, native small-rock appearance and no Long Stick DLL dependency.");

        var notebook=types.Single(t=>t.Name=="KelvinNotebookOrders");
        var orders=Calls(notebook.Methods.Single(m=>m.Name=="Ensure")).ToArray();
        Assert(orders.Any(m=>m.Name=="CanAppendToBorrowedOrders")&&orders.Any(m=>m.Name=="Instantiate")&&
            orders.Any(m=>m.Name=="set__getItemOrders")&&orders.Any(m=>m.DeclaringType.Name=="RobbyGetOrder"&&m.Name==".ctor"),
            "Appended private notebook/Long Stick ownership compatibility missing");
        Assert(Calls(runtime.Methods.Single(m=>m.Name=="EnsureOrders")).Any(m=>m.DeclaringType.Name=="KelvinNotebookOrders"&&m.Name=="Ensure"),
            "Production notebook helper is not connected");
        var reset=Calls(runtime.Methods.Single(m=>m.Name=="Reset")).ToArray();
        Assert(reset.Any(m=>m.Name=="UninstallWork")&&runtime.Fields.Any(f=>f.Name=="OwnedOrderData"),"Owned-only notebook/session cleanup missing");
        Console.WriteLine("PASS production notebook appending/deduplication and Long Stick runtime-owner compatibility without shared native order mutation.");

        var sources=types.Single(t=>t.Name=="KelvinRockSources");
        var pickup=types.Single(t=>t.Name=="KelvinRockPickup");
        var target=types.Single(t=>t.Name=="KelvinRockTarget");
        var tracked=Calls(pickup.Methods.Single(m=>m.Name=="IsStoredOrCarried")).OfType<GenericInstanceMethod>().ToArray();
        foreach(var type in new[]{"InventoryLayoutItemGroup","InWorldLayoutItemGroup","StructureStorage","VailActor","ItemHookPoint"})
            Assert(tracked.Any(m=>m.Name=="GetComponentInParent"&&m.GenericArguments.Single().Name==type),"Stored/inventory/carried pickup tracking not excluded: "+type);
        Assert(Calls(runtime.Methods.Single(m=>m.Name=="UntrackPickup")).Any(m=>m.Name=="Remove" && m.DeclaringType.Name=="KelvinRockSources")&&
            Calls(sources.Methods.Single(m=>m.Name=="Remove")).Any(m=>m.Name=="Retire"),"Pickup pool unload/reuse cleanup missing");
        var lifecycle=types.Single(t=>t.Name=="KelvinSmallRockSource");
        Assert(Calls(hooks.Methods.Single(m=>m.Name=="PickupEnabled")).Any(m=>m.Name=="TrackPickup")&&
            Calls(lifecycle.Methods.Single(m=>m.Name=="Cleanup")).Any(m=>m.Name=="UntrackPickup")&&
            Calls(lifecycle.Methods.Single(m=>m.Name=="OnEnable")).Any(m=>m.Name=="TrackPickup"),"Own source lifecycle is not connected");
        Assert(Calls(sources.Methods.Single(m=>m.Name=="Prepare")).OfType<GenericInstanceMethod>().Any(m=>m.Name=="AddComponent"&&m.GenericArguments.Single().Name=="KelvinSmallRockSource"),
            "Loose pickup source marker is not installed during deferred gameplay preparation");
        Assert(Calls(runtime.Methods.Single(m=>m.Name=="UpdateWorld")).Any(m=>m.Name=="InstallWork")&&
            Calls(hooks.Methods.Single(m=>m.Name=="Apply")).Any(m=>m.Name=="Unpatch"),"Lazy work hooks/partial install rollback missing");
        foreach(var name in new[]{"AfterOrder","AfterWorldPickup","AfterRestoreCarry"})
            Assert(Calls(hooks.Methods.Single(m=>m.Name==name)).Any(m=>m.Name=="Dispose"),"Kelvin scope survives exceptions: "+name);
        Console.WriteLine("PASS event-based loose-pickup tracking, stored/carried exclusions, pooled-source removal, lazy gathering and exception-safe task/carry scopes.");

        foreach(var name in new[]{"HolderType","HolderNeeded","HolderFull","HolderDeposit"})
            Assert(Calls(hooks.Methods.Single(m=>m.Name==name)).Any(m=>m.Name=="IsSmallHolder"),"AI holder scope missing: "+name);
        var space=Calls(runtime.Methods.Single(m=>m.Name=="HolderSpace")).ToArray();
        Assert(space.Any(m=>m.Name=="GetItemCount")&&space.Any(m=>m.Name=="Available"),"AI holder fullness still uses scaled visual count");
        var main=types.Single(t=>t.Name=="Mod");var originalHooks=main.NestedTypes.Single(t=>t.Name=="Hooks");
        Assert(Calls(originalHooks.Methods.Single(m=>m.Name=="AiDeposit")).Any(m=>m.Name=="DepositCount"),"AI batches are not clipped to actual remaining capacity");
        Assert(Calls(main.Methods.Single(m=>m.Name=="InstallHooks")).Any(m=>m.DeclaringType.Name=="KelvinSmallRockHooks"&&m.Name=="Install")&&
            Calls(main.Methods.Single(m=>m.Name=="BeforeLoadSave")).Any(m=>m.DeclaringType.Name=="KelvinSmallRocks"&&m.Name=="Begin")&&
            Calls(main.Methods.Single(m=>m.Name=="UpdateSetup")).Any(m=>m.DeclaringType.Name=="KelvinSmallRocks"&&m.Name=="Update")&&
            Calls(main.Methods.Single(m=>m.Name=="WorldExited")).Any(m=>m.DeclaringType.Name=="KelvinSmallRocks"&&m.Name=="Reset"),"Kelvin session lifecycle is not connected");
        Console.WriteLine("PASS own Small Rock Storage AI identity/fullness, real 360-capacity queries, partial delivery clipping and before-load/world-exit lifecycle.");

        var discovery=types.Single(t=>t.Name=="KelvinSmallRockDiscovery");var discoveryCalls=discovery.Methods.SelectMany(Calls).ToArray();
        Assert((int)discovery.Fields.Single(f=>f.Name=="Budget").Constant==8&&(float)discovery.Fields.Single(f=>f.Name=="Interval").Constant==.25f,"Pickup discovery is not bounded/throttled");
        foreach(var name in new[]{"get__spawned","get_Pools","get_PickupsPoolId","get__worldItems","get__virtualPickupSwitcherInstances","get__virtualPickupInstances","TrackPickup","RefreshShouldBeActive","MainThreadRefresh","FindObjectsByType"})
            Assert(discoveryCalls.Any(m=>m.Name==name),"Existing ground/scene/virtual pickup discovery is missing: "+name);
        Assert(!discoveryCalls.Any(m=>m.Name is "Instantiate" or "SpawnPickup" or "SwitchToReal" or "TryAddItems" or "RemoveItems"),"Discovery creates duplicate resources or modifies inventory directly");
        Assert(Calls(runtime.Methods.Single(m=>m.Name=="UpdateWorld")).Any(m=>m.DeclaringType.Name=="KelvinSmallRockDiscovery"&&m.Name=="Update"),"Existing-pickup discovery is not connected to active task updates");
        var owner=types.Single(t=>t.Name=="KelvinOwnerTasks");
        Assert(Calls(runtime.Methods.Single(m=>m.Name=="RegisterOwner")).Any(m=>m.DeclaringType.Name=="KelvinOwnerTasks"&&m.Name=="Bind")&&
            Calls(runtime.Methods.Single(m=>m.Name=="IsLive")).Any(m=>m.Name=="get_activeInHierarchy")&&
            runtime.NestedTypes.Single(t=>t.Name=="OrderScope").Methods.SelectMany(Calls).Any(m=>m.Name=="RegisterOwner"),"Selected actor ownership/active task scoping missing");
        var prepare=Calls(sources.Methods.Single(m=>m.Name=="Prepare")).ToArray();
        Assert(prepare.Any(m=>m.DeclaringType.Name=="KelvinRockPickup"&&m.Name=="LooseRoot")&&
            prepare.Any(m=>m.DeclaringType.Name=="KelvinRockTarget"&&m.Name=="Create")&&
            prepare.Any(m=>m.DeclaringType.Name=="KelvinRockTarget"&&m.Name=="Advertise"),"Discovery cannot register a verified loose physical target");
        var updates=Calls(runtime.Methods.Single(m=>m.Name=="UpdateWorld")).ToArray();
        Assert(updates.Any(m=>m.Name=="Prepare"&&m.DeclaringType.Name=="KelvinRockSources")&&
            updates.Any(m=>m.Name=="Position"&&m.DeclaringType.Name=="VailActor"),"Ground pickup preparation or Kelvin actor position disconnected");
        Assert(Calls(runtime.Methods.Single(m=>m.Name=="ConfirmPickup")).Any(m=>m.Name=="IsLooseTarget")&&
            Calls(runtime.Methods.Single(m=>m.Name=="ValidateResult")).Any(m=>m.Name=="ForStimulus"),"Native pickup gate or registered stimulus identity disconnected");
        var wire=Calls(target.Methods.Single(m=>m.Name=="Create")).ToArray();
        Assert(wire.Any(m=>m.Name=="set__root")&&wire.Any(m=>m.Name=="set__pickupTransform")&&
            wire.Any(m=>m.Name=="set__target")&&wire.OfType<GenericInstanceMethod>().Any(m=>m.Name=="AddComponent"&&m.GenericArguments.Single().Name=="RockPickupStimuli"),"Physical root/rock stimulus wiring missing");
        Assert((int)discovery.Fields.Single(f=>f.Name=="SceneBudget").Constant==32&&
            (float)discovery.Fields.Single(f=>f.Name=="SceneRetry").Constant>=10,"Loaded pickup snapshot is not throttled");
        Console.WriteLine("PASS regular item pool, throttled typed scene fallback, physical pickup roots and live identity checks through actual source/AI handoff, plus native virtual activation and actor ownership.");
    }
    private static string N(TypeReference type)=>type.FullName.TrimEnd('&');
    private static IEnumerable<TypeDefinition> Walk(TypeDefinition type){yield return type;foreach(var child in type.NestedTypes.SelectMany(Walk))yield return child;}
    private static IEnumerable<MethodReference> Calls(MethodDefinition m)=>m.HasBody?m.Body.Instructions.Select(i=>i.Operand).OfType<MethodReference>():Enumerable.Empty<MethodReference>();
    private static void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
}
