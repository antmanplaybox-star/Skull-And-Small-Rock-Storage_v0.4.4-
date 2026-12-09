using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkullStorage.Core;

public sealed record DesignPoint(float X=0,float Y=0,float Z=0)
{
    [JsonIgnore] public bool Finite=>float.IsFinite(X)&&float.IsFinite(Y)&&float.IsFinite(Z);
    public float Axis(int i)=>i switch{0=>X,1=>Y,2=>Z,_=>throw new ArgumentOutOfRangeException(nameof(i))};
    public DesignPoint Add(int i,float v)=>i switch{0=>this with{X=X+v},1=>this with{Y=Y+v},2=>this with{Z=Z+v},_=>throw new ArgumentOutOfRangeException(nameof(i))};
}
public sealed record FrameSource(string Key,string Name,int VertexCount,int TriangleCount,DesignPoint Position);
public sealed class FramePiece
{
    public string Id{get;set;}="";
    public string SourceKey{get;set;}="";
    public string Name{get;set;}="";
    public DesignPoint Position{get;set;}=new();
    public DesignPoint Rotation{get;set;}=new();
    public DesignPoint Scale{get;set;}=new(1,1,1);
    public bool Visible{get;set;}=true;
    public FramePiece Copy()=>(FramePiece)MemberwiseClone();
}
public sealed class FrameDesign
{
    public int SchemaVersion{get;set;}=1;
    public int RecipeId{get;set;}=SmallRockRules.RecipeId;
    public int ItemId{get;set;}=SmallRockRules.ItemId;
    public string SourceSignature{get;set;}="";
    public string ExportedUtc{get;set;}="";
    public string Coordinates{get;set;}="Metres in Small Rock Storage root-local coordinates; rotations are Unity Euler XYZ degrees around each piece's centre; scales are relative to the original piece.";
    public List<FrameSource> Sources{get;set;}=new();
    public List<FramePiece> Pieces{get;set;}=new();
    public FrameDesign Copy()=>new(){SchemaVersion=SchemaVersion,RecipeId=RecipeId,ItemId=ItemId,SourceSignature=SourceSignature,ExportedUtc=ExportedUtc,Coordinates=Coordinates,Sources=Sources.ToList(),Pieces=Pieces.Select(p=>p.Copy()).ToList()};
}
public static class FrameRules
{
    public const int MaximumPieces=256;
    public static bool ValidPoint(DesignPoint? p,float min,float max)=>p!=null&&p.Finite&&p.X>=min&&p.Y>=min&&p.Z>=min&&p.X<=max&&p.Y<=max&&p.Z<=max;
    public static bool Valid(FrameDesign? d)
    {
        if(d==null||d.SchemaVersion!=1||d.RecipeId!=SmallRockRules.RecipeId||d.ItemId!=SmallRockRules.ItemId||d.SourceSignature is not {Length:64}||
            d.Sources==null||d.Sources.Count is <1 or >512||d.Pieces==null||d.Pieces.Count is <1 or >MaximumPieces)return false;
        var keys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var source in d.Sources)if(source==null||source.Key is not {Length:>0 and <4096}||source.Name==null||!ValidPoint(source.Position,-20,20)||!keys.Add(source.Key))return false;
        var ids=new HashSet<string>(StringComparer.Ordinal);
        return d.Pieces.All(p=>p!=null&&p.Id is {Length:>0 and <=64}&&ids.Add(p.Id)&&keys.Contains(p.SourceKey)&&p.Name is {Length:<=120}&&ValidPoint(p.Position,-20,20)&&ValidPoint(p.Rotation,-3600,3600)&&ValidPoint(p.Scale,.05f,10));
    }
}
public sealed class FrameSession
{
    private FrameDesign _data;
    private readonly Stack<FrameDesign> _undo=new(),_redo=new();
    public int Revision{get;private set;}
    public FrameSession(FrameDesign design){if(!FrameRules.Valid(design))throw new InvalidOperationException("Invalid frame design.");_data=design.Copy();}
    public FramePiece[] Pieces=>_data.Pieces.Select(p=>p.Copy()).ToArray();
    public FramePiece? Get(string id)=>_data.Pieces.FirstOrDefault(p=>p.Id==id)?.Copy();
    private bool Commit(FrameDesign next)
    {
        if(!FrameRules.Valid(next))return false;
        if(_undo.Count>=64){var keep=_undo.Take(63).Reverse().ToArray();_undo.Clear();foreach(var d in keep)_undo.Push(d);}
        _undo.Push(_data);_redo.Clear();_data=next;Revision++;return true;
    }
    public bool Set(FramePiece value)
    {
        var next=_data.Copy();var i=next.Pieces.FindIndex(p=>p.Id==value.Id);if(i<0)return false;
        next.Pieces[i]=value.Copy();return Commit(next);
    }
    public string? Duplicate(string id)
    {
        var old=Get(id);if(old==null||_data.Pieces.Count>=FrameRules.MaximumPieces)return null;
        old.Id=Guid.NewGuid().ToString("N");old.Name=(old.Name+" copy")[..Math.Min(120,old.Name.Length+5)];
        var next=_data.Copy();next.Pieces.Add(old);return Commit(next)?old.Id:null;
    }
    public bool Undo(){if(!_undo.TryPop(out var data))return false;_redo.Push(_data);_data=data;Revision++;return true;}
    public bool Redo(){if(!_redo.TryPop(out var data))return false;_undo.Push(_data);_data=data;Revision++;return true;}
    public FrameDesign Snapshot(){var d=_data.Copy();d.ExportedUtc=DateTime.UtcNow.ToString("O");return d;}
}
