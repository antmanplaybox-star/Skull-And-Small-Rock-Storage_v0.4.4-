using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using SkullStorage.Core;

namespace SkullStorage;
internal static class ApprovedSmallRockSockets
{
    private static RockSocketProfile? _profile;
    internal static RockSocketProfile Load()
    {
        if(_profile==null)
        {
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("SkullStorage.ApprovedSmallRockSockets.json")??throw new InvalidOperationException("Approved socket layout is missing.");
            using var memory=new MemoryStream();stream.CopyTo(memory);var bytes=memory.ToArray();
            if(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()!=SmallRockCapacity.ApprovedLayoutSha256)throw new InvalidOperationException("Approved socket layout checksum differs.");
            var profile=JsonSerializer.Deserialize<RockSocketProfile>(bytes);
            if(!RockSocketRules.Valid(profile)||profile!.Sockets.Count!=SmallRockCapacity.VisibleLimit||profile.Sources.Select(s=>s.GroupKey).Distinct().Count()!=1)
                throw new InvalidOperationException("Approved 256-socket small-rock layout is invalid.");
            _profile=profile;
        }
        return _profile.Copy();
    }
}
