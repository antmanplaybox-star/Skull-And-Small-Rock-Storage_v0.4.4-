using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using SkullStorage.Core;

internal static class ConstructionPlanTests
{
    internal static void Run(string path)
    {
        var checks=0;
        void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
        void Reject(Action action,string why)
        {try{action();}catch(Exception ex)when(ex is InvalidOperationException or OverflowException){checks++;return;}throw new Exception(why);}
        var bytes=File.ReadAllBytes(path);
        Check(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()=="1779e7552298c84e35771714cf3cb59be192b359c7fc5b1a4c8726ad9222908f","Approved design differs from the uploaded JSON.");
        var design=JsonSerializer.Deserialize<FrameDesign>(bytes)!;var plan=new FrameConstructionPlan(design);
        Check(plan.OriginalPieces==12&&plan.ExtraPieces==18&&plan.ExtraSticks==9,"Incorrect count of native versus duplicated sticks.");
        Check(design.Sources.Count==14&&design.Pieces.Count==32,"Export source/piece count changed.");
        Check(design.Pieces.Count(p=>FrameConstructionPlan.IsStick(p.SourceKey)&&p.Visible)==30,"The approved frame must contain 30 visible stick pieces.");
        Check(design.Pieces.Count(p=>!FrameConstructionPlan.IsStick(p.SourceKey))==2,"Snow/grass utility meshes must not count as sticks.");
        Check(plan.OriginalSteps(7).Select(g=>g.Length).SequenceEqual(new[]{2,2,2,1,2,2,1}),"The native fourth/seventh single-piece steps changed.");
        Check(plan.AdditionalSteps().Length==9&&plan.AdditionalSteps().All(g=>g.Length==2),"Eighteen pieces must consume nine items in pairs.");
        Check(plan.AdditionalSteps().SelectMany(g=>g).Select(p=>p.Id).SequenceEqual(plan.Duplicates.Select(p=>p.Id)),"Grouped construction lost, repeated or reordered a copy.");
        Check(plan.Costs(new[]{new FrameBuildCost(392,7)})[0].Count==16,"The user's holder must cost sixteen sticks.");
        var sources=plan.Duplicates.GroupBy(p=>p.SourceKey).ToDictionary(g=>g.Key,g=>g.Count());
        foreach(var (index,amount) in new[]{(8,4),(9,6),(10,5),(11,3)})
            Check(sources.Single(p=>p.Key.Contains($"/{index:D3}:Stick ({index})|")).Value==amount,"Duplicated source-stick breakdown is wrong.");
        foreach(var p in plan.Duplicates)
        {
            var exported=design.Pieces.Single(x=>x.Id==p.Id);
            Check(p.Position==exported.Position&&p.Rotation==exported.Rotation&&p.Scale==exported.Scale&&p.Visible,"A construction copy lost its exact exported transform.");
            Check(design.Sources.Single(s=>s.Key==p.SourceKey).VertexCount==2808,"A duplicate references a utility mesh or a partial stick.");
        }
        foreach(var native in new[]{1,7,12,30,100})
        {
            var original=new[]{new FrameBuildCost(392,native),new FrameBuildCost(415,2),new FrameBuildCost(403,1)};
            var costs=plan.Costs(original);
            Check(costs[0].Count==native+9,"Extra stick cost was not added to the native total.");
            Check(costs[1]==original[1]&&costs[2]==original[2]&&original[0].Count==native,"Recipe adjustment changed another ingredient or the source recipe.");
        }
        Check(plan.Costs(new[]{new FrameBuildCost(392,4),new FrameBuildCost(392,3)}).Sum(c=>c.Count)==16,"Multiple source stick entries add copies more than once.");
        var hidden=design.Copy();hidden.Pieces.Single(p=>p.Id==plan.Duplicates[0].Id).Visible=false;
        Check(new FrameConstructionPlan(hidden).ExtraPieces==17&&new FrameConstructionPlan(hidden).ExtraSticks==9,"Hidden copies should not require construction sticks.");
        var oddPlan=new FrameConstructionPlan(hidden);
        Check(oddPlan.AdditionalSteps().Length==9&&oddPlan.AdditionalSteps()[^1].Length==1&&oddPlan.AdditionalSteps().Take(8).All(g=>g.Length==2),"An odd remaining piece must form its own final step.");
        var noCopies=design.Copy();foreach(var p in noCopies.Pieces.Where(p=>!p.Id.StartsWith("original-")))p.Visible=false;
        var emptyPlan=new FrameConstructionPlan(noCopies);Check(emptyPlan.ExtraSticks==0&&emptyPlan.AdditionalSteps().Length==0&&emptyPlan.Costs(new[]{new FrameBuildCost(392,7)})[0].Count==7,"A frame without extra pieces must retain the seven-item recipe.");
        var utility=design.Copy();var utilityCopy=utility.Pieces.Single(p=>p.Id=="original-12").Copy();utilityCopy.Id="utility-copy";utility.Pieces.Add(utilityCopy);
        Check(new FrameConstructionPlan(utility).ExtraPieces==18&&new FrameConstructionPlan(utility).ExtraSticks==9,"A utility mesh copy changed stick costs.");
        foreach(var edit in new Action<FrameDesign>[]
        {
            d=>d.Pieces[0].Visible=false,d=>d.Pieces[0].Position=new(1,2,3),d=>d.Pieces[0].Rotation=new(0,15,0),
            d=>d.Pieces[0].Scale=new(2,1,1),d=>d.Pieces.RemoveAt(0),d=>d.ItemId=430
        }){var invalid=design.Copy();edit(invalid);Reject(()=>_=new FrameConstructionPlan(invalid),"Changed original frame silently accepted without construction remapping.");}
        Reject(()=>plan.Costs(new[]{new FrameBuildCost(393,7)}),"Missing native stick ingredient was accepted.");
        Reject(()=>plan.Costs(new[]{new FrameBuildCost(392,-1)}),"Negative native recipe cost was accepted.");
        Reject(()=>plan.Costs(new[]{new FrameBuildCost(392,int.MaxValue)}),"Recipe cost integer overflow was not guarded.");
        // The static native copies use nested source transforms. Verify that
        // this produces the same world points as the existing centred-mesh editor,
        // including rotated and scaled duplicates and a translated/scaled holder.
        var sourceMatrix=Matrix4x4.CreateScale(.17f,.93f,.24f)*Matrix4x4.CreateFromYawPitchRoll(.3f,.4f,.2f)*Matrix4x4.CreateTranslation(.5f,.7f,-.1f);
        var worldMatrix=Matrix4x4.CreateScale(1.2f)*Matrix4x4.CreateRotationY(.7f)*Matrix4x4.CreateTranslation(100,5,-30);
        foreach(var p in plan.Duplicates)
        {
            var descriptor=design.Sources.Single(s=>s.Key==p.SourceKey);var centre=V(descriptor.Position);
            var rotation=Quaternion.CreateFromYawPitchRoll(p.Rotation.Y*MathF.PI/180,p.Rotation.X*MathF.PI/180,p.Rotation.Z*MathF.PI/180);
            var pose=Matrix4x4.CreateScale(V(p.Scale))*Matrix4x4.CreateFromQuaternion(rotation)*Matrix4x4.CreateTranslation(V(p.Position));
            foreach(var local in new[]{Vector3.Zero,new Vector3(.2f,-.5f,.9f),new Vector3(-.1f,2,.25f)})
            {
                var expected=Vector3.Transform(Vector3.Transform(local,sourceMatrix)-centre,pose*worldMatrix);
                var native=Vector3.Transform(local,sourceMatrix*Matrix4x4.CreateTranslation(-centre)*pose*worldMatrix);
                Check(Vector3.Distance(expected,native)<.0001f,"Native prefab copy differs from the designer's centred-mesh pose.");
            }
        }
        Console.WriteLine($"PASS {checks} approved design/count, additional recipe costs, utility exclusion, source isolation and native/editor transform equivalence checks.");
    }
    private static Vector3 V(DesignPoint p)=>new(p.X,p.Y,p.Z);
}
