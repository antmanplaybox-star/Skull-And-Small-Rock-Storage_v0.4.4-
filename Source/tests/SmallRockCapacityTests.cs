using System.Text.Json;
using SkullStorage;
using SkullStorage.Core;

internal static class SmallRockCapacityTests
{
    internal static void Run()
    {
        var checks=0;void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
        var profile=ApprovedSmallRockSockets.Load();
        Check(profile.Sockets.Count==256&&profile.Sources.Count==17&&RockSocketRules.Valid(profile),"The uploaded complete 256-socket layout was not baked.");
        Check(profile.ItemId==476&&profile.RecipeId==817220,"Baked sockets target another item/structure.");
        Check(profile.Sockets.Count(s=>!s.Id.StartsWith("original-"))==239,"Added socket count changed.");
        var session=new RockSocketSession(profile.Sources,profile);
        Check(session.Sockets.Length==256&&session.Sockets.Select(s=>s.Id).SequenceEqual(profile.Sockets.Select(s=>s.Id)),"Baked layout order/IDs changed.");
        foreach(var socket in profile.Sockets)
        {
            var actual=session.Get(socket.Id)!;
            Check(actual.SourceKey==socket.SourceKey&&actual.PositionOffset==socket.PositionOffset&&actual.RotationOffset==socket.RotationOffset&&actual.Scale==socket.Scale,"An approved rock pose changed.");
        }
        for(var count=0;count<=360;count++)
        {
            Check(SmallRockCapacity.VisibleCount(count)==Math.Min(count,256),"Visible pile does not fill one per item and stop at 256.");
            Check(SmallRockCapacity.Available(count)==360-count,"Inventory space uses visual instead of stored count.");
            Check(SmallRockRules.CanDeposit(476,1,count,SmallRockCapacity.Total)==(count<360),"Deposit boundary is not 360.");
        }
        foreach(var count in new[]{256,257,300,359,360})Check(SmallRockCapacity.VisibleCount(count)==256,"Overflow storage changed the full pile.");
        for(var count=360;count>=0;count--)Check(SmallRockCapacity.VisibleCount(count)==(count>=256?256:count),"Withdrawal shrinks the pile before leaving overflow storage.");
        Check(SmallRockCapacity.VisibleCount(-1)==0&&SmallRockCapacity.VisibleCount(int.MaxValue)==256,"Visual bounds allow invalid indexes.");
        Check(SmallRockCapacity.VisibleCount(360,17)==17&&SmallRockCapacity.VisibleCount(360,0)==0,"Visual mapping exceeds the actual native socket list.");
        Check(!SmallRockRules.CanDeposit(476,1,360,360)&&!SmallRockRules.CanDeposit(393,1,0,360),"Full or foreign-item deposit accepted.");
        var copy=ApprovedSmallRockSockets.Load();copy.Sockets[0].PositionOffset=new(9,9,9);
        Check(ApprovedSmallRockSockets.Load().Sockets[0].PositionOffset==profile.Sockets[0].PositionOffset,"An external caller mutated the baked profile.");
        var saved=JsonSerializer.Deserialize<RockSocketProfile>(JsonSerializer.Serialize(profile))!;
        Check(RockSocketRules.Valid(saved)&&saved.Sockets.Count==256,"Baked layout cannot round-trip.");
        Console.WriteLine($"PASS {checks} approved 256-rock pose, one-per-item fill, 360-capacity deposit, overflow/withdrawal boundary and layout isolation assertions.");
    }
}
