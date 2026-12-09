using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace SkullStorage.Core;

public sealed record RockRotation(float X=0,float Y=0,float Z=0,float W=1)
{
    [JsonIgnore]public bool Unit=>float.IsFinite(X)&&float.IsFinite(Y)&&float.IsFinite(Z)&&float.IsFinite(W)&&X*X+Y*Y+Z*Z+W*W is >.98f and <1.02f;
}
public sealed class RockSocketSource
{
    public string Key{get;set;}="";public string GroupKey{get;set;}="";public string SlotPath{get;set;}="";public string ParentPath{get;set;}="";
    public int NativeIndex{get;set;}public int OriginalCapacity{get;set;}
    public DesignPoint OriginalPosition{get;set;}=new();public RockRotation OriginalRotation{get;set;}=new();public DesignPoint OriginalScale{get;set;}=new(1,1,1);
    public RockSocketSource Copy()=>(RockSocketSource)MemberwiseClone();
}
public sealed class RockSocket
{
    public string Id{get;set;}="";public string SourceKey{get;set;}="";public string Name{get;set;}="";
    public DesignPoint PositionOffset{get;set;}=new();public DesignPoint RotationOffset{get;set;}=new();public DesignPoint Scale{get;set;}=new(1,1,1);
    public RockSocket Copy()=>(RockSocket)MemberwiseClone();
}
public sealed class RockSocketProfile
{
    public int SchemaVersion{get;set;}=1;public int RecipeId{get;set;}=SmallRockRules.RecipeId;public int ItemId{get;set;}=SmallRockRules.ItemId;
    public string EditorVersion{get;set;}="0.3.0";public string TemplateSignature{get;set;}="";public string ExportedUtc{get;set;}="";
    public string Coordinates{get;set;}="Offsets in the original socket parent's local metres; rotation = original local quaternion * Unity Euler offset degrees; scale multiplies original local scale. Every added socket adds one inventory space. No inventory contents are stored in this file.";
    public List<RockSocketSource> Sources{get;set;}=new();public List<RockSocket> Sockets{get;set;}=new();
    [JsonIgnore]public int Capacity=>RockSocketRules.Capacity(this);
    public RockSocketProfile Copy()=>new(){SchemaVersion=SchemaVersion,RecipeId=RecipeId,ItemId=ItemId,EditorVersion=EditorVersion,TemplateSignature=TemplateSignature,ExportedUtc=ExportedUtc,Coordinates=Coordinates,Sources=Sources.Select(s=>s.Copy()).ToList(),Sockets=Sockets.Select(s=>s.Copy()).ToList()};
}
public static class RockSocketRules
{
    public const int MaximumSockets=256;
    public static bool Key(string? s)=>s is {Length:>0 and <=4096};
    public static string Signature(IEnumerable<RockSocketSource> sources)
    {
        var text=new StringBuilder();
        foreach(var s in sources.OrderBy(s=>s.Key,StringComparer.Ordinal))
        {
            text.Append(s.Key).Append('|').Append(s.GroupKey).Append('|').Append(s.NativeIndex).Append('|').Append(s.OriginalCapacity).Append('|').Append(s.ParentPath).Append('|');
            foreach(var f in new[]{s.OriginalPosition.X,s.OriginalPosition.Y,s.OriginalPosition.Z,s.OriginalRotation.X,s.OriginalRotation.Y,s.OriginalRotation.Z,s.OriginalRotation.W,s.OriginalScale.X,s.OriginalScale.Y,s.OriginalScale.Z})text.Append(f.ToString("F5",CultureInfo.InvariantCulture)).Append(',');
            text.Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
    }
    public static int GroupCapacity(RockSocketProfile p,string group)
    {
        var sources=p.Sources.Where(s=>s.GroupKey==group).ToArray();if(sources.Length==0)return 0;
        var keys=sources.Select(s=>s.Key).ToHashSet(StringComparer.Ordinal);
        return checked(sources[0].OriginalCapacity+p.Sockets.Count(s=>keys.Contains(s.SourceKey))-sources.Length);
    }
    public static int Capacity(RockSocketProfile p)=>p.Sources.Select(s=>s.GroupKey).Distinct(StringComparer.Ordinal).Sum(g=>GroupCapacity(p,g));
    public static bool Valid(RockSocketProfile? p)
    {
        if(p==null||p.SchemaVersion!=1||p.RecipeId!=SmallRockRules.RecipeId||p.ItemId!=SmallRockRules.ItemId||p.Sources==null||p.Sockets==null||
            p.Sources.Count is <1 or >MaximumSockets||p.Sockets.Count<p.Sources.Count||p.Sockets.Count>MaximumSockets)return false;
        var keys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var s in p.Sources)
            if(s==null||!Key(s.Key)||!keys.Add(s.Key)||!Key(s.GroupKey)||!Key(s.SlotPath)||s.ParentPath==null||s.NativeIndex<0||s.OriginalCapacity is <1 or >MaximumSockets||
                !FrameRules.ValidPoint(s.OriginalPosition,-100,100)||s.OriginalRotation?.Unit!=true||!FrameRules.ValidPoint(s.OriginalScale,.0001f,100))return false;
        foreach(var group in p.Sources.GroupBy(s=>s.GroupKey))
            if(group.Select(s=>s.OriginalCapacity).Distinct().Count()!=1||group.Select(s=>s.NativeIndex).Distinct().Count()!=group.Count()||group.First().OriginalCapacity!=group.Count())return false;
        var ids=new HashSet<string>(StringComparer.Ordinal);
        foreach(var s in p.Sockets)
            if(s==null||s.Id is not {Length:>0 and <=64}||!ids.Add(s.Id)||!keys.Contains(s.SourceKey)||s.Name is not {Length:<=120}||
                !FrameRules.ValidPoint(s.PositionOffset,-10,10)||!FrameRules.ValidPoint(s.RotationOffset,-3600,3600)||!FrameRules.ValidPoint(s.Scale,.05f,10))return false;
        for(var i=0;i<p.Sources.Count;i++)if(p.Sockets.Count(s=>s.Id=="original-"+i&&s.SourceKey==p.Sources[i].Key)!=1)return false;
        return p.TemplateSignature==Signature(p.Sources)&&Capacity(p)==p.Sockets.Count;
    }
    public static (int[] Available,int[] Used) ExpandIndexes(int oldCount,int newCount,IEnumerable<int>? available,IEnumerable<int>? used,int stored)
    {
        if(oldCount<0||newCount<oldCount||newCount>MaximumSockets)throw new InvalidOperationException("Socket indexes can only expand within the supported limit.");
        var occupied=(used??Enumerable.Range(0,Math.Clamp(stored,0,oldCount))).Where(i=>i>=0&&i<oldCount).Distinct().ToArray();
        var occupiedSet=occupied.ToHashSet();var result=(available??Array.Empty<int>()).Where(i=>i>=0&&i<oldCount&&!occupiedSet.Contains(i)).Distinct().ToList();
        var seen=result.Concat(occupied).ToHashSet();for(var i=0;i<newCount;i++)if(seen.Add(i))result.Add(i);
        return(result.ToArray(),occupied);
    }
}
public sealed class RockSocketSession
{
    private RockSocketProfile _data;
    private readonly Stack<Dictionary<string,RockSocket>> _undo=new(),_redo=new();
    public int Revision{get;private set;}public int TopologyRevision{get;private set;}
    public RockSocketSession(IEnumerable<RockSocketSource> sources,RockSocketProfile? loaded=null)
    {
        var native=sources.Select(s=>s.Copy()).ToList();var signature=RockSocketRules.Signature(native);
        if(loaded!=null&&(!RockSocketRules.Valid(loaded)||loaded.TemplateSignature!=signature))throw new InvalidOperationException("Saved small-rock sockets do not match the native template.");
        _data=loaded?.Copy()??new(){Sources=native,TemplateSignature=signature,Sockets=native.Select((s,i)=>new RockSocket{Id="original-"+i,SourceKey=s.Key,Name="Socket "+(i+1)}).ToList()};
        if(!RockSocketRules.Valid(_data))throw new InvalidOperationException("Unsupported native small-rock socket template.");
    }
    public RockSocket[] Sockets=>_data.Sockets.Select(s=>s.Copy()).ToArray();
    public RockSocketSource[] Sources=>_data.Sources.Select(s=>s.Copy()).ToArray();
    public int Capacity=>_data.Capacity;
    public RockSocket? Get(string id)=>_data.Sockets.FirstOrDefault(s=>s.Id==id)?.Copy();
    public int CapacityFor(string group)=>RockSocketRules.GroupCapacity(_data,group);
    private Dictionary<string,RockSocket> Poses()=>_data.Sockets.ToDictionary(s=>s.Id,s=>s.Copy(),StringComparer.Ordinal);
    public bool Set(RockSocket socket)
    {
        var next=_data.Copy();var at=next.Sockets.FindIndex(s=>s.Id==socket.Id);if(at<0||next.Sockets[at].SourceKey!=socket.SourceKey)return false;
        next.Sockets[at]=socket.Copy();if(!RockSocketRules.Valid(next))return false;
        if(_undo.Count>=64){var keep=_undo.Take(63).Reverse().ToArray();_undo.Clear();foreach(var p in keep)_undo.Push(p);}
        _undo.Push(Poses());_redo.Clear();_data=next;Revision++;return true;
    }
    public string? Duplicate(string id,bool useOriginalPose=false)
    {
        var source=Get(id);if(source==null||_data.Sockets.Count>=RockSocketRules.MaximumSockets)return null;
        var original=source.Name;source.Id=Guid.NewGuid().ToString("N");source.Name=(original+" copy")[..Math.Min(120,original.Length+5)];
        if(useOriginalPose){source.PositionOffset=new();source.RotationOffset=new();source.Scale=new(1,1,1);}
        _data.Sockets.Add(source);_redo.Clear();Revision++;TopologyRevision++;return source.Id;
    }
    private void Restore(Dictionary<string,RockSocket> poses)
    {for(var i=0;i<_data.Sockets.Count;i++)if(poses.TryGetValue(_data.Sockets[i].Id,out var p))_data.Sockets[i]=p.Copy();Revision++;}
    // History restores transforms only. Added sockets/capacity remain present,
    // so undo cannot strand inventory in a streamed or unloaded holder.
    public bool Undo(){if(!_undo.TryPop(out var p))return false;_redo.Push(Poses());Restore(p);return true;}
    public bool Redo(){if(!_redo.TryPop(out var p))return false;_undo.Push(Poses());Restore(p);return true;}
    public RockSocketProfile Snapshot(){var result=_data.Copy();result.ExportedUtc=DateTime.UtcNow.ToString("O");return result;}
}
