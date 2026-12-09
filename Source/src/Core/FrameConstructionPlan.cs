using System.Numerics;

namespace SkullStorage.Core;

public sealed record FrameBuildCost(int ItemId,int Count);
public sealed class FrameConstructionPlan
{
    public const int Stick=392;
    public FramePiece[] Duplicates{get;}
    public FramePiece[] Originals{get;}
    public int ExtraPieces=>Duplicates.Length;
    public int ExtraSticks=>(Duplicates.Length+1)/2;
    public int OriginalPieces=>Originals.Length;
    public FramePiece[][] AdditionalSteps()=>Duplicates.Chunk(2).Select(g=>g.Select(p=>p.Copy()).ToArray()).ToArray();
    public FramePiece[][] OriginalSteps(int nativeCost)
    {
        if(nativeCost<1||Originals.Length<nativeCost||Originals.Length>nativeCost*2L)throw new InvalidOperationException("Unsupported native frame grouping.");
        // The source holder consumes seven items for twelve visible pieces.
        // Preserve the observed single-piece fourth and seventh steps.
        var sizes=nativeCost==7&&Originals.Length==12?new[]{2,2,2,1,2,2,1}:
            Enumerable.Range(0,nativeCost).Select(i=>i<Originals.Length-nativeCost?2:1).ToArray();
        var at=0;return sizes.Select(n=>{var group=Originals.Skip(at).Take(n).Select(p=>p.Copy()).ToArray();at+=n;return group;}).ToArray();
    }
    public static bool IsStick(string sourceKey)=>sourceKey.Contains(":Renderables/",StringComparison.Ordinal)&&sourceKey.EndsWith("|BranchABMesh|0",StringComparison.Ordinal);
    public FrameConstructionPlan(FrameDesign design)
    {
        if(!FrameRules.Valid(design))throw new InvalidOperationException("Invalid approved small-rock frame.");
        var sources=design.Sources.Where(s=>IsStick(s.Key)).ToArray();
        foreach(var source in sources)
        {
            var originals=design.Pieces.Where(p=>p.SourceKey==source.Key&&p.Id.StartsWith("original-",StringComparison.Ordinal)).ToArray();
            if(originals.Length!=1||!originals[0].Visible||Distance(originals[0].Position,source.Position)>.0001f||
                Distance(originals[0].Rotation,new())>.0001f||Distance(originals[0].Scale,new(1,1,1))>.0001f)
                throw new InvalidOperationException("This construction profile requires retained original sticks; submit moved/hidden originals for remapping.");
        }
        if(sources.Length==0)throw new InvalidOperationException("No native sticks in approved frame.");
        Originals=design.Pieces.Where(p=>IsStick(p.SourceKey)&&p.Id.StartsWith("original-",StringComparison.Ordinal)&&p.Visible).Select(p=>p.Copy()).ToArray();
        Duplicates=design.Pieces.Where(p=>IsStick(p.SourceKey)&&!p.Id.StartsWith("original-",StringComparison.Ordinal)&&p.Visible).Select(p=>p.Copy()).ToArray();
    }
    private static float Distance(DesignPoint a,DesignPoint b)=>Vector3.Distance(new(a.X,a.Y,a.Z),new(b.X,b.Y,b.Z));
    public FrameBuildCost[] Costs(IEnumerable<FrameBuildCost> original)
    {
        var costs=original.ToArray();
        if(!costs.Any(c=>c.ItemId==Stick&&c.Count>0)||costs.Any(c=>c.Count<0))throw new InvalidOperationException("Native stick cost is unavailable.");
        var added=false;
        return costs.Select(c=>
        {
            if(c.ItemId!=Stick||added)return c;
            added=true;return c with{Count=checked(c.Count+ExtraSticks)};
        }).ToArray();
    }
}
