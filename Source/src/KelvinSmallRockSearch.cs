using Il2CppInterop.Runtime;
using SkullStorage.Core;
using Sons.Ai.Vail;
using Sons.Ai.Vail.StimuliQueries;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;

namespace SkullStorage;

internal static class KelvinSmallRockSearch
{
    [ThreadStatic] private static SearchScope? _current;

    internal static bool IsResourceType(Il2CppSystem.Type? type) => type != null &&
        (type.Equals(Il2CppType.Of<RockPickupStimuli>()) || type.Equals(Il2CppType.Of<ItemHolderStimuli>()));

    internal static SearchScope? BeginQuery(StimuliQueryTargetMonoBehaviour query, VailActor actor, ref float radius) =>
        Open(actor, KelvinSmallRocks.IsSmallTask(actor) && IsResourceType(query._stimuliType), false, ref radius);

    internal static SearchScope? BeginActorSearch(VailActor actor, Il2CppSystem.Type type, ref float radius) =>
        Open(actor, KelvinSmallRocks.IsSmallTask(actor) && IsResourceType(type), false, ref radius);

    internal static SearchScope? BeginHolders(Robby robby, string itemType, bool logSled)
    {
        var radius = 0f;
        return Open(robby._actor, KelvinSmallRocks.IsSmallTask(robby) &&
            itemType == SmallRockKelvinRules.ItemType && !logSled, true, ref radius);
    }

    internal static SearchScope? BeginHolderRadius(ref float radius)
    {
        var actor = _current?.Actor;
        return Open(actor, _current is { Holders: true } && KelvinSmallRocks.IsSmallTask(actor), true, ref radius);
    }

    internal static void ActorDistance(VailActor actor, ref float distance)
    {
        var scope = _current;
        if (scope?.Actor?.Pointer != actor.Pointer || !KelvinSmallRocks.IsSmallTask(actor)) return;
        distance = SmallRockSearchRules.Scale(distance, Config.SearchMultiplier);
        if (distance > 0f && float.IsFinite(distance)) scope.Expanded = true;
    }

    private static SearchScope? Open(VailActor? actor, bool allowed, bool holders, ref float radius)
    {
        // Unrelated AI searches allocate nothing. A nested unrelated search masks
        // the outer context until its own native call has finished.
        if (!allowed && _current == null) return null;
        var scope = new SearchScope(allowed ? actor : null, holders);
        if (allowed && !scope.Expanded && radius > 0f && float.IsFinite(radius))
        {
            radius = SmallRockSearchRules.Scale(radius, Config.SearchMultiplier);
            scope.Expanded = true;
        }
        return scope;
    }

    internal sealed class SearchScope : IDisposable
    {
        private readonly SearchScope? _previous;
        private bool _disposed;
        internal readonly VailActor? Actor;
        internal readonly bool Holders;
        internal bool Expanded;

        internal SearchScope(VailActor? actor, bool holders)
        {
            _previous = _current;
            Actor = actor;
            Holders = holders;
            Expanded = actor != null && _previous is { Actor: not null, Expanded: true } && _previous.Actor.Pointer == actor.Pointer;
            _current = this;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _current = _previous;
            _disposed = true;
        }
    }
}
