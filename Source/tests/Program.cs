using SkullStorage.Core;

var checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++; Console.WriteLine("PASS " + name);
}

Check(StorageRules.SourceScore("StorageRocksRecipe") == 100, "Normal rock-holder recipe is preferred");
Check(StorageRules.SourceScore("StorageRocksBuilt") == 100, "Normal built rock holder is recognised");
Check(StorageRules.SourceScore("RockHolder") == 100, "Rock-holder name variant is recognised");
Check(StorageRules.SourceScore("AdvancedRockStorage") < 0, "Advanced holder is excluded");
Check(StorageRules.SourceScore("LargeRockStorage") < 0, "Large holder is excluded");
Check(StorageRules.SourceScore("StickStorage") < 0, "Stick holder is excluded");
Check(StorageRules.SourceScore("RockShelf") < 0, "Unrelated shelf is excluded");
Check(StorageRules.IsRockOnly(new[] { 393, 393 }), "Rock-only layout is accepted");
Check(StorageRules.IsRockOnly(new[] { 0, 393, -1 }), "Unset auxiliary layouts do not hide the rock source");
Check(!StorageRules.IsRockOnly(Array.Empty<int>()), "Empty layout cannot be selected");
Check(!StorageRules.IsRockOnly(new[] { 392 }), "Stick layout cannot be selected");
Check(!StorageRules.IsRockOnly(new[] { 476 }), "Small-rock layout cannot be selected");
Check(!StorageRules.IsRockOnly(new[] { 393, 392 }), "Mixed resource holder cannot be selected");
Check(StorageRules.NativeLimit(new[] { 40, 40 }) == 40, "Duplicate views do not double a native slot quota");
Check(StorageRules.NativeLimit(new[] { 20, 40 }) == 40, "Largest native view limit represents the shared slot");
Check(StorageRules.NativeLimit(new[] { 100 }) == 100, "Native limit is retained without a fixed guessed capacity");
Check(StorageRules.NativeLimit(Array.Empty<int>()) == 0, "Unready native limit does not invent storage space");
Check(StorageRules.NativeLimit(new[] { -1, 0 }) == 0, "Invalid native limits do not become positive capacity");
Check(StorageRules.CanDeposit(430, 1, 0, 40), "Skull fits empty holder");
Check(StorageRules.CanDeposit(430, 40, 0, 40), "Exactly a native slot capacity fits");
Check(StorageRules.CanDeposit(430, 1, 39, 40), "Final skull fills the last available space");
Check(!StorageRules.CanDeposit(430, 1, 40, 40), "Full holder rejects another skull");
Check(!StorageRules.CanDeposit(430, 2, 39, 40), "Batch cannot exceed remaining capacity");
Check(!StorageRules.CanDeposit(393, 1, 0, 40), "Normal rock is rejected");
Check(!StorageRules.CanDeposit(813201, 1, 0, 40), "Long Stick from the separate mod is rejected");
Check(!StorageRules.CanDeposit(430, 0, 0, 40), "Zero-count deposits are rejected");
Check(!StorageRules.CanDeposit(430, -1, 0, 40), "Negative-count deposits are rejected");
Check(!StorageRules.CanDeposit(430, 1, -1, 40), "Negative stored counts are rejected");
Check(!StorageRules.CanDeposit(430, 1, 0, 0), "Unready capacity rejects deposits");
Check(!StorageRules.CanDeposit(430, 1, 41, 40), "Over-capacity save data cannot accept more items");
Check(StorageRules.CanDeposit(430, int.MaxValue, 0, int.MaxValue), "Large native limits do not overflow the capacity check");
Check(!StorageRules.CanDeposit(430, 2, int.MaxValue - 1, int.MaxValue), "Overflow-sized request cannot bypass the remaining space check");
Check(StorageRules.RecipeId != 813220 && StorageRules.GhostPrefabId != 813219 && StorageRules.RecipeId != StorageRules.Skull, "Structure IDs are distinct from Long Stick Storage and skull item IDs");
Console.WriteLine($"{checks} offline source-selection and storage-capacity scenarios passed. These do not execute the game.");

CalibratedLayoutTests.Run(args.Length>0?args[0]:"SkullStorage360/Source/src/Assets/SkullStorageLayout.json");
ConstructionPlanTests.Run(args.Length>1?args[1]:"SkullStorage360/Source/src/Assets/SmallRockStorageDesign.json");
SmallRockCapacityTests.Run();
KelvinRulesTests.Run();
KelvinOwnerTests.Run();
