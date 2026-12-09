namespace SkullStorage.Core;
public static class SmallRockRules
{
    public const int ItemId=476,RecipeId=817220,BuiltPrefabId=817220,GhostPrefabId=817219;
    public const string Name="Small Rock Storage",RecipeKey="SMALL_ROCK_STORAGE_RECIPE";
    public static bool CanDeposit(int itemId,int count,int current,int capacity)=>
        itemId==ItemId&&count>0&&current>=0&&capacity>0&&current<=capacity&&count<=capacity-current;
}
