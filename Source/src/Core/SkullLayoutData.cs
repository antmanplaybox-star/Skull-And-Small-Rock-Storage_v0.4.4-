using System.Numerics;

namespace SkullStorage.Core;

public readonly record struct CalibratedSocket(string Key,int Capacity,Vector3 OriginalPosition,Vector3 Position,Quaternion Rotation);
public readonly record struct NativeSocket(string Key,int Capacity,Vector3 Position);

// Generated from Ibrahim's exported editor layout. Positions and rotations are
// the recorded final poses, not another application of the saved offsets.
public static class SkullLayoutData
{
    public const string TemplateSignature="33d14f1b45701d7f97b3f9db3ca83401cc43613b35282eba91bd980ae8b1121a";
    public const string ExportSha256="d3cc21bf61a8b9d03b32a3281419ec53c129fc222991e2b510f6712ff6441e6e";
    public static IReadOnlyList<CalibratedSocket> Sockets{get;}=Array.AsReadOnly(new CalibratedSocket[]{
        new("001:RockLayoutGroup|0|001:RockLayoutGroup/000:RockLayoutItem",17,new(0f,0.3054f,0f),new(0f,0.3054f,0f),new(0f,0f,0f,1f)),
        new("001:RockLayoutGroup|1|001:RockLayoutGroup/001:RockLayoutItem (1)",17,new(-0.3602f,0.328f,-0.0107f),new(-0.3602f,0.328f,-0.0107f),new(0f,0f,0f,1f)),
        new("001:RockLayoutGroup|2|001:RockLayoutGroup/002:RockLayoutItem (2)",17,new(0.292f,0.335f,0f),new(0.212f,0.335f,0f),new(0.0165505297f,0.317256315f,-0.00553772892f,0.948179226f)),
        new("001:RockLayoutGroup|3|001:RockLayoutGroup/003:RockLayoutItem (3)",17,new(0.3529f,0.4793f,-0.0901f),new(0.2129f,0.4793f,-0.0901f),new(0f,0f,0f,1f)),
        new("001:RockLayoutGroup|4|001:RockLayoutGroup/004:RockLayoutItem (4)",17,new(-0.021f,0.515f,0.0529f),new(-0.021f,0.515f,0.0529f),new(0f,0f,0.16576181f,0.986165819f)),
        new("001:RockLayoutGroup|5|001:RockLayoutGroup/005:RockLayoutItem (5)",17,new(-0.2892f,0.515f,-0.0419f),new(-0.2892f,0.515f,-0.0419f),new(-0.406469318f,0.482878508f,0.207633323f,0.747328204f)),
        new("001:RockLayoutGroup|6|001:RockLayoutGroup/006:RockLayoutItem (6)",17,new(0.21350777f,0.708f,-0.2282854f),new(0.21350777f,0.708f,-0.2282854f),new(-0.0560294947f,0.69013951f,0.284955712f,-0.662848696f)),
        new("001:RockLayoutGroup|7|001:RockLayoutGroup/007:RockLayoutItem (7)",17,new(0.2782f,0.6587f,0.1388f),new(0.2482f,0.6587f,0.1388f),new(0.301196455f,0.0831007536f,0.19882256f,-0.928894262f)),
        new("001:RockLayoutGroup|8|001:RockLayoutGroup/008:RockLayoutItem (8)",17,new(-0.093f,0.71f,0.1388f),new(-0.093f,0.71f,0.1388f),new(-0.0299723707f,0.749324018f,0.217724076f,-0.624669032f)),
        new("001:RockLayoutGroup|9|001:RockLayoutGroup/009:RockLayoutItem (9)",17,new(-0.283f,0.71f,-0.185f),new(-0.283f,0.72999996f,-0.185f),new(-0.0145534771f,0.965083974f,-0.0468228179f,-0.257310596f)),
        new("001:RockLayoutGroup|10|001:RockLayoutGroup/010:RockLayoutItem (10)",17,new(-0.397f,0.71f,0.132f),new(-0.337f,0.71f,0.132f),new(-0.225118562f,0.72582218f,0.387748952f,0.521684335f)),
        new("001:RockLayoutGroup|11|001:RockLayoutGroup/011:RockLayoutItem (11)",17,new(-0.059f,0.8878f,0.13047495f),new(-0.059f,0.8878f,0.060474955f),new(0.0664303613f,0.948434526f,-0.251982467f,-0.180454406f)),
        new("001:RockLayoutGroup|12|001:RockLayoutGroup/012:RockLayoutItem (12)",17,new(0.356f,0.7947f,-0.077f),new(0.19600001f,0.8147f,-0.026999999f),new(0.335075458f,0.890540668f,0.188299053f,-0.243321231f)),
        new("001:RockLayoutGroup|13|001:RockLayoutGroup/013:RockLayoutItem (13)",17,new(0.181f,0.9256f,-0.158f),new(-0.04900001f,0.8156f,-0.238f),new(0.19508702f,-0.531989699f,0.0873415598f,-0.819328668f)),
        new("001:RockLayoutGroup|14|001:RockLayoutGroup/014:RockLayoutItem (14)",17,new(-0.3285f,0.8794f,-0.2571f),new(-0.3285f,0.9594f,-0.037099987f),new(0.508312062f,-0.844527536f,-0.154400688f,0.0674723349f)),
        new("001:RockLayoutGroup|15|001:RockLayoutGroup/015:RockLayoutItem (15)",17,new(-0.345f,0.889f,0.28f),new(-0.345f,0.889f,0.28f),new(0.438613785f,-0.4080994f,0.00749422472f,0.800635163f)),
        new("001:RockLayoutGroup|16|001:RockLayoutGroup/016:RockLayoutItem (16)",17,new(0.295f,0.889f,0.22f),new(0.195f,0.889f,0.13999999f),new(-0.00273100991f,-0.883730774f,0.0377748476f,0.466460633f)),
    });
    public static bool Compatible(IEnumerable<NativeSocket> source)
    {
        var slots=source.ToArray();
        if(slots.Length!=Sockets.Count||slots.Select(s=>s.Key).Distinct(StringComparer.Ordinal).Count()!=slots.Length)return false;
        var lookup=slots.ToDictionary(s=>s.Key,StringComparer.Ordinal);
        foreach(var expected in Sockets)
        {
            if(!lookup.TryGetValue(expected.Key,out var actual)||actual.Capacity!=expected.Capacity||
                !float.IsFinite(actual.Position.X)||!float.IsFinite(actual.Position.Y)||!float.IsFinite(actual.Position.Z))return false;
            // Instances may already have inherited the calibrated prefab pose.
            if(Vector3.DistanceSquared(actual.Position,expected.OriginalPosition)>1e-6f&&
                Vector3.DistanceSquared(actual.Position,expected.Position)>1e-6f)return false;
        }
        return true;
    }
}
