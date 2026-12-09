using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class PickupHookCrashGuard
{
    internal static void Check(ModuleDefinition mod)
    {
        var hooks=mod.Types.Single(t=>t.Name=="KelvinSmallRockHooks");
        var names=hooks.Methods.Single(m=>m.IsConstructor&&m.IsStatic).Body.Instructions
            .Where(op=>op.OpCode==OpCodes.Ldstr).Select(op=>(string)op.Operand).ToHashSet();
        foreach(var forbidden in new[]{"SpawnInitialize","OnSpawned","OnDisable","OnDestroy"})
            if(names.Contains(forbidden))throw new InvalidOperationException("Unsafe pickup lifecycle detour remains: "+forbidden);
        if(!names.Contains("OnEnable")||!names.Contains("SetItemInstance"))
            throw new InvalidOperationException("Proven pickup activation/identity hooks are missing.");
        Console.WriteLine("PASS crash guard: no pickup spawn/pool/destruction detours; source discovery uses OnEnable/SetItemInstance.");
    }
}
