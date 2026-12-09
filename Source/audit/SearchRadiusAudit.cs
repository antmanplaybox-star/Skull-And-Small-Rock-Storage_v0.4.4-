using Mono.Cecil;

internal static class SearchRadiusAudit
{
    internal static void Run(ModuleDefinition mod, ModuleDefinition vail)
    {
        var hooks = mod.Types.Single(t => t.Name == "KelvinSmallRockHooks");
        var searches = new[] {
            ("Sons.Ai.Vail.StimuliQueries.StimuliQueryTargetMonoBehaviour", "Evaluate", 3, "BeforeSearchQuery"),
            ("Sons.Ai.Vail.VailActor", "GetNearDistance", 0, "SearchActorDistance"),
            ("Sons.Ai.Vail.VailActor", "GetFarDistance", 0, "SearchActorDistance"),
            ("Sons.Ai.Vail.VailActor", "IsStimuliInRange", 4, "BeforeActorSearch"),
            ("Sons.Ai.Vail.VailActor", "GetClosestValidStimuliInRange", 3, "BeforeActorSearch"),
            ("Sons.Ai.Vail.Stimuli", "GetStimuliInRadius", 3, "BeforeHolderRadius"),
            ("Sons.Ai.Vail.Stimuli", "GetStimuliInRadius", 4, "BeforeHolderRadius"),
            ("Sons.Ai.Vail.Stimuli", "GetClosestStimuli", 3, "BeforeClosestHolder")
        };
        foreach (var (type, name, arity, hook) in searches)
        {
            var native = vail.Types.Single(t => t.FullName == type).Methods.Single(m => m.Name == name && m.Parameters.Count == arity);
            var managed = hooks.Methods.Single(m => m.Name == hook);
            Require(!native.IsAbstract && !native.DeclaringType.HasGenericParameters, "Concrete search hook required");
            foreach (var parameter in managed.Parameters)
            {
                if (parameter.Name == "__instance") Require(parameter.ParameterType.FullName == type && !native.IsStatic, "Search instance mismatch");
                else if (parameter.Name == "__result") Require(N(parameter.ParameterType) == N(native.ReturnType), "Search result mismatch");
                else if (parameter.Name == "__state") Require(N(parameter.ParameterType) == "SkullStorage.KelvinSmallRockSearch/SearchScope", "Search scope mismatch");
                else Require(native.Parameters.Any(p => p.Name == parameter.Name && N(p.ParameterType) == N(parameter.ParameterType)), "Search parameter mismatch");
            }
        }
        var search = mod.Types.Single(t => t.Name == "KelvinSmallRockSearch");
        foreach (var name in new[] { "BeginQuery", "BeginActorSearch", "BeginHolders", "ActorDistance" })
            Require(Calls(search.Methods.Single(m => m.Name == name)).Any(m => m.Name == "IsSmallTask"), "Active Small Rocks owner guard missing");
        Require(Calls(hooks.Methods.Single(m => m.Name == "AfterSearch")).Any(m => m.Name == "Dispose"), "Search exception cleanup missing");
        var config = mod.Types.Single(t => t.Name == "Config");
        Require(Calls(config.Methods.Single(m => m.Name == "Init")).Any(m => m.Name == "SetRange"), "Mod setting range missing");
        var main = mod.Types.Single(t => t.Name == "Mod");
        Require(Calls(main.Methods.Single(m => m.Name == "OnInitializeMod")).Any(m => m.DeclaringType.Name == "Config" && m.Name == "Init"), "Configuration initialization missing");
        Require(Calls(main.Methods.Single(m => m.Name == "OnSdkInitialized")).Any(m => m.Name == "CreateSettings"), "Mod settings UI registration missing");
        Console.WriteLine("PASS eight concrete native search bindings, active Small Rocks actor/type guards, exception cleanup and registered mod setting.");
    }

    private static string N(TypeReference type) => type.FullName.TrimEnd('&');
    private static IEnumerable<MethodReference> Calls(MethodDefinition method) => method.Body.Instructions.Select(i => i.Operand).OfType<MethodReference>();
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
