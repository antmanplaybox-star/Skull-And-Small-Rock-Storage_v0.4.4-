using SkullStorage;
using Sons.Inventory;
using TMPro;
using UnityEngine;

internal static class CountReadoutTests
{
    internal static void Run()
    {
        var checks = 0;
        void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
        var root = new GameObject("SmallRockStorage");
        root.AddComponent<SmallRockStorageHolder>();
        var groupObject = new GameObject("NativeInteraction"); groupObject.transform.SetParent(root.transform, false);
        var group = groupObject.AddComponent<InWorldLayoutItemGroup>();
        group._itemId = 476; group._maxAmount = 360; group._uiIsActive = true; group._showCountReadoutUi = true;
        var manager = root.AddComponent<ItemInstanceManager>();
        manager._itemsMap.Add(476, new() { Count = 350, MaxCount = 360 });
        // The original rock map entry must never be consulted for this counter.
        manager._itemsMap.Add(393, new() { Count = 0, MaxCount = 17 });
        var storage = root.AddComponent<StructureStorage>(); storage._itemInstanceManager = manager; group._storage = storage;
        var ui = new GameObject("NativeInteractionUi").AddComponent<InWorldLayoutItemInteractionUiToggler>();
        var label = new GameObject("NativeCountReadout").AddComponent<TextMeshProUGUI>();
        ui._countReadoutUiElement = label; group.Ui = ui;

        foreach (var count in Enumerable.Range(0, 361).Concat(Enumerable.Range(0, 361).Reverse()))
        {
            manager._itemsMap[476].Count = count;
            label.text = "0/360"; // Reproduce the stale value after native Update.
            Check(SmallRockCountReadout.Refresh(group), "Owned active holder did not refresh its readout.");
            Check(label.text == $"{count}/360", "Counter used visual count, a scaled count, or the original rock item.");
            Check(manager.GetItemCount(476) == count && manager._itemsMap[476].MaxCount == 360 &&
                manager.GetItemCount(393) == 0, "Readout refresh changed saved contents/capacity.");
            var writes = label.Writes;
            SmallRockCountReadout.Refresh(group);
            Check(label.Writes == writes, "An already-correct count caused an unnecessary text write.");
        }
        // Deserialization can change the native count without a player deposit.
        manager._itemsMap[476].Count = 350; label.text = "0/360";
        Check(SmallRockCountReadout.Refresh(group) && label.text == "350/360", "Reloaded native contents were not reflected.");
        Check(group._layoutItems.Count == 0 && group._layoutItemIndexesUsed.Count == 0,
            "Readout depends on or changes visual socket indexes.");
        storage._itemInstanceManager = null;
        Check(SmallRockCountReadout.Refresh(group) && label.text == "350/360", "Native manager component fallback failed.");
        storage._itemInstanceManager = manager;

        var lookups = group.UiLookups;
        group._uiIsActive = false;
        Check(!SmallRockCountReadout.Refresh(group) && group.UiLookups == lookups, "Inactive UI performed a native UI lookup.");
        group._uiIsActive = true; group._showCountReadoutUi = false;
        Check(!SmallRockCountReadout.Refresh(group) && group.UiLookups == lookups, "Disabled readout performed a native UI lookup.");
        group._showCountReadoutUi = true; group._itemId = 430; label.text = "skull unchanged";
        Check(!SmallRockCountReadout.Refresh(group) && label.text == "skull unchanged" && group.UiLookups == lookups,
            "Skull Storage readout was changed.");
        group._itemId = 476;
        var foreign = new GameObject("UnrelatedSmallRockStorage").AddComponent<InWorldLayoutItemGroup>();
        foreign._itemId = 476; foreign._uiIsActive = true; foreign._showCountReadoutUi = true; foreign.Ui = ui; foreign._storage = storage;
        Check(!SmallRockCountReadout.Refresh(foreign) && label.text == "skull unchanged" && foreign.UiLookups == 0,
            "Unowned small-rock storage was changed.");
        foreign._itemId = 393;
        Check(!SmallRockCountReadout.Refresh(foreign) && label.text == "skull unchanged", "Vanilla rock holder was changed.");
        group.Ui = null;
        Check(!SmallRockCountReadout.Refresh(group), "Missing native UI was not handled."); group.Ui = ui;
        ui._countReadoutUiElement = null;
        Check(!SmallRockCountReadout.Refresh(group), "Missing native text was not handled."); ui._countReadoutUiElement = label;
        group._storage = null;
        Check(!SmallRockCountReadout.Refresh(group), "Missing native storage was not handled.");
        Console.WriteLine($"PASS {checks} production readout assertions: every 0–360 fill/withdraw count, loaded contents, independent visuals, scoped active UI and no inventory writes. Engine APIs are stand-ins.");
    }
}
