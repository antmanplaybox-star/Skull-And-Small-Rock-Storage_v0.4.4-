namespace SkullStorage.Core;

public static class SmallRockKelvinRules
{
    public const string ItemType="SkullStorage_SmallRock";
    public const string OrderKey="SKULL_STORAGE_KELVIN_GET_SMALL_ROCKS";
    public const string OrderLabel="SMALL ROCKS";
    public const string OrderDataName="SkullStorage_KelvinOrders";
    public const string LongStickOrderType="LongStickSpear_LongStick";

    public static int ReserveTypeId(IEnumerable<int> existing,int mask)
    {
        if(mask is <1 or >255)throw new InvalidOperationException("Unsupported Kelvin inventory encoding.");
        var used=existing.ToHashSet();
        for(var id=1;id<=mask;id++)if(!used.Contains(id))return id;
        throw new InvalidOperationException("No free Kelvin item type ID remains.");
    }
    public static string ForOrder(string requested,string rockType,bool smallOrder)=>
        smallOrder&&requested==rockType?ItemType:requested;
    public static string ForCarryAnimation(string requested,string rockType)=>requested==ItemType?rockType:requested;
    public static bool CanGather(int itemId,bool smallOrder,bool stored)=>
        smallOrder?itemId==SmallRockRules.ItemId&&!stored:itemId!=SmallRockRules.ItemId;
    public static int DepositCount(int itemId,int requested,int stored)=>
        itemId==SmallRockRules.ItemId&&requested>0&&stored>=0?Math.Min(requested,SmallRockCapacity.Available(stored)):0;
    // The Long Stick mod owns this per-Kelvin copy and checks its identity.
    // Append to that private list so its next menu refresh cannot clone our
    // clone and append a second Long Stick command.
    public static bool CanAppendToBorrowedOrders(string name,bool hasLongStickOrder)=>
        name=="LongStickSpear_KelvinOrders"&&hasLongStickOrder;
}
