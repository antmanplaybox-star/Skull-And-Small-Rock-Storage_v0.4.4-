using SkullStorage.Core;
using UnityEngine;
namespace SkullStorage;
internal static class StorageTransforms
{
    internal static Vector3 Vector(DesignPoint p)=>new(p.X,p.Y,p.Z);
}
