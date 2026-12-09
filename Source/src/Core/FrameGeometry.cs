using System.Numerics;

namespace SkullStorage.Core;

public readonly record struct FrameVertex(Vector3 Position,Vector3 Normal,Vector2 Uv,Vector4 Color);
public readonly record struct FrameTriangle(int A,int B,int C,int Material);
public sealed record FrameMesh(FrameVertex[] Vertices,FrameTriangle[] Triangles);
public sealed record FrameIsland(int FirstTriangle,FrameMesh Mesh,Vector3 Center);

public static class FrameGeometry
{
    public static FrameIsland[] Split(FrameMesh mesh)
    {
        if(mesh.Vertices.Length is <3 or >200000||mesh.Triangles.Length is <1 or >100000)throw new InvalidOperationException("Unsupported frame mesh size.");
        var weld=new int[mesh.Vertices.Length];var positions=new Dictionary<(long,long,long),int>();
        for(var i=0;i<weld.Length;i++)
        {
            var p=mesh.Vertices[i].Position;
            if(!float.IsFinite(p.X)||!float.IsFinite(p.Y)||!float.IsFinite(p.Z)||p.LengthSquared()>1000000)throw new InvalidOperationException("Invalid frame vertex.");
            var key=((long)Math.Round(p.X*100000),(long)Math.Round(p.Y*100000),(long)Math.Round(p.Z*100000));
            if(!positions.TryGetValue(key,out var n))positions.Add(key,n=positions.Count);weld[i]=n;
        }
        var parent=Enumerable.Range(0,mesh.Triangles.Length).ToArray();
        int Root(int x){while(parent[x]!=x){parent[x]=parent[parent[x]];x=parent[x];}return x;}
        void Join(int a,int b){a=Root(a);b=Root(b);if(a!=b)parent[b]=a;}
        var edges=new Dictionary<(int,int),int>();
        for(var i=0;i<mesh.Triangles.Length;i++)
        {
            var t=mesh.Triangles[i];if(t.A<0||t.B<0||t.C<0||t.A>=weld.Length||t.B>=weld.Length||t.C>=weld.Length||t.Material<0)throw new InvalidOperationException("Invalid frame triangle.");
            foreach(var (a,b) in new[]{(weld[t.A],weld[t.B]),(weld[t.B],weld[t.C]),(weld[t.C],weld[t.A])})
            {
                if(a==b)continue;var key=(Math.Min(a,b),Math.Max(a,b));
                if(edges.TryGetValue(key,out var old))Join(i,old);else edges.Add(key,i);
            }
        }
        var groups=Enumerable.Range(0,parent.Length).GroupBy(Root).Select(g=>g.ToArray()).OrderBy(g=>g.Min()).ToArray();
        if(groups.Length>512)throw new InvalidOperationException("Frame has more than 512 disconnected pieces.");
        return groups.Select(ids=>
        {
            var map=new Dictionary<int,int>();var vertices=new List<FrameVertex>();var triangles=new List<FrameTriangle>();
            int Index(int old){if(!map.TryGetValue(old,out var n)){map.Add(old,n=vertices.Count);vertices.Add(mesh.Vertices[old]);}return n;}
            foreach(var i in ids){var t=mesh.Triangles[i];triangles.Add(new(Index(t.A),Index(t.B),Index(t.C),t.Material));}
            var min=vertices.Select(v=>v.Position).Aggregate(Vector3.Min);var max=vertices.Select(v=>v.Position).Aggregate(Vector3.Max);var center=(min+max)*.5f;
            return new FrameIsland(ids.Min(),new(vertices.Select(v=>v with{Position=v.Position-center}).ToArray(),triangles.ToArray()),center);
        }).ToArray();
    }
    public static bool RayTriangle(Vector3 origin,Vector3 direction,Vector3 a,Vector3 b,Vector3 c,out float distance)
    {
        distance=0;var e1=b-a;var e2=c-a;var p=Vector3.Cross(direction,e2);var det=Vector3.Dot(e1,p);
        if(MathF.Abs(det)<1e-8f)return false;var inv=1/det;var t=origin-a;var u=Vector3.Dot(t,p)*inv;if(u<0||u>1)return false;
        var q=Vector3.Cross(t,e1);var v=Vector3.Dot(direction,q)*inv;if(v<0||u+v>1)return false;
        distance=Vector3.Dot(e2,q)*inv;return float.IsFinite(distance)&&distance>=0;
    }
}
