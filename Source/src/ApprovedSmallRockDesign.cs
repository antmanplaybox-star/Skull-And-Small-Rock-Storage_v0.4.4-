using System.Reflection;
using System.Text.Json;
using SkullStorage.Core;

namespace SkullStorage;

internal static class ApprovedSmallRockDesign
{
    private static FrameDesign? _design;
    internal static FrameDesign Load()
    {
        if(_design==null)
        {
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("SkullStorage.ApprovedSmallRockDesign.json")
                ??throw new InvalidOperationException("Approved small rock design is missing.");
            _design=JsonSerializer.Deserialize<FrameDesign>(stream)??throw new InvalidOperationException("Approved small rock design is empty.");
            _=new FrameConstructionPlan(_design);
        }
        return _design.Copy();
    }
}
