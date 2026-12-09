namespace SkullStorage.Core;

public static class SmallRockSearchRules
{
    public const float DefaultMultiplier = 4f;
    public const float MinMultiplier = 1f;
    public const float MaxMultiplier = 20f;
    public const float DiscoveryRadius = 40f;
    public const float VirtualViewerRadius = 60f;

    public static float Normalize(float multiplier) => float.IsFinite(multiplier)
        ? Math.Clamp(multiplier, MinMultiplier, MaxMultiplier) : DefaultMultiplier;

    public static float Scale(float radius, float multiplier) => radius > 0f && float.IsFinite(radius)
        ? (float)Math.Min((double)radius * Normalize(multiplier), float.MaxValue) : radius;
}
