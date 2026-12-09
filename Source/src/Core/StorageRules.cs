namespace SkullStorage.Core;

public static class StorageRules
{
    public const int Skull = 430;
    public const int Rock = 393;
    public const int OriginalBlueprint = 607;
    public const int RecipeId = 814220;
    public const int BuiltPrefabId = 814220;
    public const int GhostPrefabId = 814219;
    public const string Name = "Skull Storage";
    public const string PageKey = "SKULL_STORAGE_PAGE";

    public static int SourceScore(string name)
    {
        var n = new string((name ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant().Replace("recipe", "").Replace("built", "");
        if (n is "storagerocks" or "rockstorage" or "rockholder") return 100;
        if (n.Contains("advanced") || n.Contains("large")) return -1;
        return n.Contains("rock") && (n.Contains("storage") || n.Contains("holder")) ? 50 : -1;
    }

    public static bool IsRockOnly(IEnumerable<int> itemIds)
    {
        var found = false;
        foreach (var id in itemIds)
        {
            if (id == Rock) found = true;
            else if (id > 0) return false;
        }
        return found;
    }

    // Multiple views of one storage slot share its native limit.
    public static int NativeLimit(IEnumerable<int> layoutLimits)
    {
        var maximum = 0;
        foreach (var limit in layoutLimits) maximum = Math.Max(maximum, limit);
        return maximum;
    }

    public static bool CanDeposit(int itemId, int count, int stored, int capacity) =>
        itemId == Skull && count > 0 && stored >= 0 && capacity > 0 && stored <= capacity && count <= capacity - stored;
}
