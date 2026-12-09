using SkullStorage.Core;
using Sons.Gameplay;
using Object=UnityEngine.Object;

namespace SkullStorage;

internal static class KelvinNotebookOrders
{
    internal sealed record Registration(RobbyOrderData Data,Robby.RobbyGetOrder Order,int Index,bool OwnsData);
    internal static Registration Ensure(RobbyOrderData original,string rockType)
    {
        var orders=original._getItemOrders??throw new InvalidOperationException("Kelvin's get orders are not ready.");
        Robby.RobbyGetOrder? source=null;var hasLong=false;
        for(var i=0;i<orders.Count;i++)
        {
            var entry=orders[i];
            if(entry?._itemType==SmallRockKelvinRules.ItemType)return new(original,entry,i,false);
            if(entry?._itemType==rockType)source??=entry;
            if(entry?._itemType==SmallRockKelvinRules.LongStickOrderType)hasLong=true;
        }
        if(source==null)throw new InvalidOperationException("Kelvin's normal rock order was not found.");
        var borrowed=SmallRockKelvinRules.CanAppendToBorrowedOrders(original.name,hasLong);
        var data=borrowed?original:Object.Instantiate(original);
        if(!borrowed)
        {
            data.name=SmallRockKelvinRules.OrderDataName;
            data._getItemOrders=new Il2CppSystem.Collections.Generic.List<Robby.RobbyGetOrder>();
            foreach(var order in orders)data._getItemOrders.Add(order);
        }
        var added=new Robby.RobbyGetOrder{
            _itemName=SmallRockKelvinRules.OrderKey,_itemType=SmallRockKelvinRules.ItemType,
            _controllerOverride=source._controllerOverride,_enabled=true,
            _needsStimuli="",_needsStimuliType=null,_maxStimuliRange=source._maxStimuliRange,
            _expireTimeMinutes=source._expireTimeMinutes,_restartAfterExpire=source._restartAfterExpire,
            _checkCompleteOnDrop=source._checkCompleteOnDrop
        };
        var index=data._getItemOrders.Count;data._getItemOrders.Add(added);
        return new(data,added,index,!borrowed);
    }
}
