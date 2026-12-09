namespace SkullStorage.Core;

public static class SmallRockCapacity
{
    public const int Total=360,VisibleLimit=256;
    public const string ApprovedLayoutSha256="0c8c69124a4a1095bdadde7174d9a046a2ddf43afad47ceb235046a5bd770999";
    public static int VisibleCount(int stored,int sockets=VisibleLimit)=>Math.Clamp(stored,0,Math.Clamp(sockets,0,VisibleLimit));
    public static int Available(int stored)=>Math.Max(0,Total-Math.Max(0,stored));
}
