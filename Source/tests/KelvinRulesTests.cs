using SkullStorage.Core;

internal static class KelvinRulesTests
{
    internal static void Run()
    {
        var checks=0;
        void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
        Check(SmallRockKelvinRules.ItemType!=SmallRockKelvinRules.LongStickOrderType,"AI item type collides with Long Sticks.");
        Check(SmallRockKelvinRules.ReserveTypeId(new[]{0,1,2,4},255)==3,"AI type registration does not select a free stable slot.");
        Check(SmallRockKelvinRules.ReserveTypeId(Enumerable.Range(0,25),255)==25,"Already-registered Long Stick/native types can be overwritten.");
        var full=false;try{SmallRockKelvinRules.ReserveTypeId(Enumerable.Range(0,256),255);}catch(InvalidOperationException){full=true;}
        Check(full,"A full native AI table did not fail safely.");
        foreach(var id in new[]{392,393,430,476,640,813201,-1})
        foreach(var stored in new[]{false,true})
        {
            Check(SmallRockKelvinRules.CanGather(id,true,stored)==(id==476&&!stored),"Small-rock task accepts a wrong or stored resource.");
            if(id==476)Check(!SmallRockKelvinRules.CanGather(id,false,stored),"Other tasks can gather the custom AI resource.");
        }
        Check(SmallRockKelvinRules.ForOrder("Rock","Rock",true)==SmallRockKelvinRules.ItemType,"Rock-controller query was not routed for the small-rock order.");
        Check(SmallRockKelvinRules.ForOrder("Rock","Rock",false)=="Rock","Vanilla rock command was rerouted.");
        foreach(var type in new[]{"Stick","Log",SmallRockKelvinRules.LongStickOrderType,"Fish"})
            Check(SmallRockKelvinRules.ForOrder(type,"Rock",true)==type,"A separate resource command was rerouted.");
        Check(SmallRockKelvinRules.ForCarryAnimation(SmallRockKelvinRules.ItemType,"Rock")=="Rock","Small rocks do not reuse native carrying animation.");
        Check(SmallRockKelvinRules.ForCarryAnimation(SmallRockKelvinRules.LongStickOrderType,"Rock")==SmallRockKelvinRules.LongStickOrderType,"Long Stick carrying was rerouted.");
        foreach(var stored in Enumerable.Range(0,361))
        foreach(var requested in Enumerable.Range(0,21))
        {
            var count=SmallRockKelvinRules.DepositCount(476,requested,stored);
            Check(count==Math.Min(requested,360-stored),"AI delivery does not respect remaining holder space.");
            Check(count>=0&&stored+count<=360,"AI delivery can overflow the holder.");
        }
        Check(SmallRockKelvinRules.DepositCount(476,8,359)==1,"Last partial delivery does not fill the final slot.");
        Check(SmallRockKelvinRules.DepositCount(476,int.MaxValue,359)==1,"Oversized request overflows remaining capacity.");
        foreach(var id in new[]{392,393,430,813201})Check(SmallRockKelvinRules.DepositCount(id,8,0)==0,"Holder accepts an incorrect AI item.");
        foreach(var stored in new[]{-1,361,int.MaxValue})Check(SmallRockKelvinRules.DepositCount(476,8,stored)==0,"Invalid/full storage can receive an AI batch.");
        Check(SmallRockKelvinRules.CanAppendToBorrowedOrders("LongStickSpear_KelvinOrders",true),"Compatible Long Stick private notebook was not recognized.");
        Check(!SmallRockKelvinRules.CanAppendToBorrowedOrders("VanillaOrders",true)&&
              !SmallRockKelvinRules.CanAppendToBorrowedOrders("LongStickSpear_KelvinOrders",false),"Shared/native notebook data can be edited in place.");
        Console.WriteLine($"PASS {checks} small-rock Kelvin rules: resource/order isolation, collision-free type allocation, native carry aliases, every partial-delivery capacity and notebook ownership guard.");
    }
}
