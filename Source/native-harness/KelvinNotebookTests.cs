using SkullStorage;
using SkullStorage.Core;
using Sons.Gameplay;
using Object=UnityEngine.Object;

internal static class KelvinNotebookTests
{
    internal static void Run()
    {
        var checks=0;void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
        var native=new RobbyOrderData{name="NativeRobbyOrders"};
        foreach(var type in new[]{"Stick","Rock","Fish"})native._getItemOrders.Add(new(){_itemType=type,_itemName=type,
            _controllerOverride=new Object(),_maxStimuliRange=30,_expireTimeMinutes=5,_restartAfterExpire=true,_checkCompleteOnDrop=true});
        var originalList=native._getItemOrders;var rock=originalList[1];
        var first=KelvinNotebookOrders.Ensure(native,"Rock");
        Check(first.OwnsData&&first.Data.Pointer!=native.Pointer,"Native/shared order asset was edited instead of cloned.");
        Check(native._getItemOrders==originalList&&native._getItemOrders.Count==3,"Native/shared order list was modified.");
        Check(first.Index==3&&first.Data._getItemOrders.Count==4,"Small-rock order did not append after vanilla indexes.");
        Check(first.Data._getItemOrders.Take(3).SequenceEqual(originalList),"Vanilla order references/positions were changed.");
        Check(first.Order._itemType==SmallRockKelvinRules.ItemType&&first.Order._itemName==SmallRockKelvinRules.OrderKey&&first.Order._enabled,
            "Notebook order has incorrect identity/label/availability.");
        Check(first.Order._controllerOverride.Pointer==rock._controllerOverride.Pointer&&first.Order._maxStimuliRange==30&&
            first.Order._expireTimeMinutes==5&&first.Order._restartAfterExpire&&first.Order._checkCompleteOnDrop,
            "Native rock controller and scheduling fields were not preserved.");
        Check(first.Order._needsStimuli==""&&first.Order._needsStimuliType==null,"Notebook availability still depends on native rock stimuli.");
        var again=KelvinNotebookOrders.Ensure(first.Data,"Rock");
        Check(again.Data.Pointer==first.Data.Pointer&&!again.OwnsData&&again.Index==first.Index&&again.Data._getItemOrders.Count==4,
            "Repeated menu/save initialization duplicates the Small Rocks command.");
        var secondActor=KelvinNotebookOrders.Ensure(native,"Rock");
        Check(secondActor.Data.Pointer!=first.Data.Pointer&&secondActor.Data._getItemOrders!=first.Data._getItemOrders&&native._getItemOrders.Count==3,
            "Separate actors share a mod-owned mutable order list.");

        RobbyOrderData LongStickCopy(RobbyOrderData input)
        {
            var copy=Object.Instantiate(input);copy.name="LongStickSpear_KelvinOrders";
            copy._getItemOrders=new();foreach(var order in input._getItemOrders)copy._getItemOrders.Add(order);
            copy._getItemOrders.Add(new(){_itemType=SmallRockKelvinRules.LongStickOrderType,_itemName="LONG STICKS"});return copy;
        }
        var longFirst=LongStickCopy(native);var longList=longFirst._getItemOrders;var longOrder=longList[3];
        var both=KelvinNotebookOrders.Ensure(longFirst,"Rock");
        Check(!both.OwnsData&&both.Data.Pointer==longFirst.Pointer&&both.Data._getItemOrders==longList,
            "The Long Stick mod's private notebook identity was replaced, allowing duplicate Long Stick commands.");
        Check(both.Index==4&&both.Data._getItemOrders[3].Pointer==longOrder.Pointer&&both.Data._getItemOrders.Count==5,
            "Existing Long Stick order index or reference was changed.");
        for(var i=0;i<12;i++)
        {
            var reloaded=KelvinNotebookOrders.Ensure(both.Data,"Rock");
            Check(reloaded.Data.Pointer==longFirst.Pointer&&reloaded.Index==4&&reloaded.Data._getItemOrders.Count==5,
                "Repeated notebook rebuild changed the shared runtime menu.");
        }
        // Reverse initialization: Long Sticks later clones our existing list.
        // Preserve that new owner and recognize our already-present order.
        var smallFirst=KelvinNotebookOrders.Ensure(native,"Rock");var longAfter=LongStickCopy(smallFirst.Data);
        var reverse=KelvinNotebookOrders.Ensure(longAfter,"Rock");
        Check(!reverse.OwnsData&&reverse.Data.Pointer==longAfter.Pointer&&reverse.Index==3&&reverse.Data._getItemOrders.Count==5,
            "Reverse mod initialization duplicates a command or replaces the Long Stick owner's data.");
        Check(reverse.Data._getItemOrders.Count(x=>x._itemType==SmallRockKelvinRules.ItemType)==1&&
            reverse.Data._getItemOrders.Count(x=>x._itemType==SmallRockKelvinRules.LongStickOrderType)==1,
            "Both commands are not present exactly once.");
        var suspicious=Object.Instantiate(native);suspicious.name="LongStickSpear_KelvinOrders";
        Check(KelvinNotebookOrders.Ensure(suspicious,"Rock").OwnsData,"An unrelated source was treated as a private Long Stick notebook.");
        var unavailable=new RobbyOrderData();unavailable._getItemOrders.Add(new(){_itemType="Stick"});
        var threw=false;try{KelvinNotebookOrders.Ensure(unavailable,"Rock");}catch(InvalidOperationException){threw=true;}
        Check(threw&&unavailable._getItemOrders.Count==1,"Missing native rock controller changed source orders or silently created an invalid command.");
        Console.WriteLine($"PASS {checks} production Kelvin notebook assertions: appended Small Rocks order, native isolation, controller fields, repeated rebuilds and Long Stick coexistence in either initialization order. Engine APIs are stand-ins.");
    }
}
