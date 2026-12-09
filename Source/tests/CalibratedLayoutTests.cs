using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using SkullStorage.Core;

internal static class CalibratedLayoutTests
{
    internal static void Run(string path)
    {
        var checks=0;
        void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
        Vector3 V(JsonElement e)=>new(e.GetProperty("X").GetSingle(),e.GetProperty("Y").GetSingle(),e.GetProperty("Z").GetSingle());
        Quaternion Q(JsonElement e)=>Quaternion.Normalize(new(e.GetProperty("X").GetSingle(),e.GetProperty("Y").GetSingle(),e.GetProperty("Z").GetSingle(),e.GetProperty("W").GetSingle()));
        var bytes=File.ReadAllBytes(path);
        using var json=JsonDocument.Parse(bytes);
        var root=json.RootElement;
        Check(root.GetProperty("RecipeId").GetInt32()==StorageRules.RecipeId&&root.GetProperty("ItemId").GetInt32()==StorageRules.Skull,"Incorrect target structure/item");
        Check(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()==SkullLayoutData.ExportSha256,"Baked layout provenance differs from supplied export");
        Check(root.GetProperty("TemplateSignature").GetString()==SkullLayoutData.TemplateSignature,"Template signature changed");
        var originals=root.GetProperty("Sockets").EnumerateArray().ToDictionary(p=>p.GetProperty("Key").GetString()!);
        var actual=root.GetProperty("CurrentPoses").EnumerateArray().ToDictionary(p=>p.GetProperty("Key").GetString()!);
        Check(SkullLayoutData.Sockets.Count==17&&originals.Count==17&&actual.Count==17,"Socket count differs from user's complete layout");
        foreach(var socket in SkullLayoutData.Sockets)
        {
            Check(originals.TryGetValue(socket.Key,out var original)&&actual.TryGetValue(socket.Key,out _),"Native socket key changed");
            var pose=actual[socket.Key];
            Check(Vector3.Distance(socket.Position,V(pose.GetProperty("LocalPosition")))<1e-6,"Final local position differs from visible exported pose: "+socket.Key);
            Check(Vector3.Distance(socket.OriginalPosition,V(original.GetProperty("OriginalLocalPosition")))<1e-6,"Original matching pose changed");
            // OriginalHolder = ParentToHolder * OriginalLocal. Recover the
            // exact final local rotation from the recorded final holder pose.
            var parentToHolder=Q(original.GetProperty("OriginalHolderRotation"))*Quaternion.Inverse(Q(original.GetProperty("OriginalLocalRotation")));
            var finalLocal=Quaternion.Inverse(parentToHolder)*Q(pose.GetProperty("HolderRotation"));
            Check(MathF.Abs(Quaternion.Dot(Quaternion.Normalize(socket.Rotation),Quaternion.Normalize(finalLocal)))>.999999f,"Final rotation differs from recorded exported pose: "+socket.Key);
            Check(socket.Capacity==original.GetProperty("GroupCapacity").GetInt32(),"Native group capacity changed");
        }
        var native=SkullLayoutData.Sockets.Select(p=>new NativeSocket(p.Key,p.Capacity,p.OriginalPosition)).ToArray();
        Check(SkullLayoutData.Compatible(native),"Original prefab cannot bind");
        Check(SkullLayoutData.Compatible(native.Reverse()),"Matching depends on discovery order");
        var baked=SkullLayoutData.Sockets.Select(p=>new NativeSocket(p.Key,p.Capacity,p.Position)).ToArray();
        Check(SkullLayoutData.Compatible(baked),"Already calibrated prefab cannot bind without accumulating offsets");
        Check(!SkullLayoutData.Compatible(native.Take(16)),"Incomplete socket layout accepted");
        Check(!SkullLayoutData.Compatible(native.Concat(new[]{native[0]})),"Duplicate/extra socket accepted");
        foreach(var change in new Func<NativeSocket,NativeSocket>[]{
            p=>p with{Key="foreign"},p=>p with{Capacity=p.Capacity+1},
            p=>p with{Position=new(100,100,100)},p=>p with{Position=new(float.NaN,0,0)}})
        {
            var invalid=native.ToArray();invalid[0]=change(invalid[0]);
            Check(!SkullLayoutData.Compatible(invalid),"Changed native layout not rejected");
        }
        Console.WriteLine($"PASS {checks} calibrated-layout checks: all 17 recorded final positions/rotations and export provenance, original/already-baked prefab matching, discovery order and incompatible topology guards.");
    }
}
