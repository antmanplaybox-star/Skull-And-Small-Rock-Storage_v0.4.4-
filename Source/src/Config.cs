using RedLoader;
using RedLoader.Preferences;
using SkullStorage.Core;
using SonsSdk.Attributes;

namespace SkullStorage;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    [SettingsUiInclude]
    public static ConfigEntry<float> KelvinSmallRockSearchMultiplier { get; private set; } = null!;

    internal static float SearchMultiplier => SmallRockSearchRules.Normalize(
        KelvinSmallRockSearchMultiplier?.Value ?? SmallRockSearchRules.DefaultMultiplier);

    public static void Init()
    {
        var category = ConfigSystem.CreateFileCategory("SkullStorage", "Skull & Small Rock Storage", "SkullStorage.cfg");
        KelvinSmallRockSearchMultiplier = category.CreateEntry("KelvinSmallRockSearchMultiplier",
            SmallRockSearchRules.DefaultMultiplier, "Kelvin small-rock search radius multiplier",
            "Multiplies Kelvin's search radius for loose small rocks and small-rock holders while following the Small Rocks order. Default 4x. Set 1x for the original search radius. Range 1x to 20x. Changes apply to subsequent searches.");
        KelvinSmallRockSearchMultiplier.SetRange(SmallRockSearchRules.MinMultiplier, SmallRockSearchRules.MaxMultiplier);
    }
}
