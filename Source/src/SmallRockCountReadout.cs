using SkullStorage.Core;
using Sons.Inventory;

namespace SkullStorage;

internal static class SmallRockCountReadout
{
    // The native non-unique visual mapping is capped at 256. Its interaction
    // readout must instead show the saved native inventory quantity out of 360.
    // Run after native Update so it cannot immediately overwrite our label.
    internal static bool Refresh(InWorldLayoutItemGroup group)
    {
        if (group == null || !group || group._itemId != SmallRockRules.ItemId ||
            !group._uiIsActive || !group._showCountReadoutUi ||
            group.GetComponentInParent<SmallRockStorageHolder>(true) == null) return false;
        var manager = group._storage?._itemInstanceManager ?? group._storage?.GetComponent<ItemInstanceManager>();
        if (manager == null || !manager || !group.GetUiToggler(out var ui) || ui == null || !ui) return false;
        var label = ui._countReadoutUiElement;
        if (label == null || !label) return false;
        var count = Math.Max(0, manager.GetItemCount(SmallRockRules.ItemId));
        var text = $"{count}/{SmallRockCapacity.Total}";
        if (label.text != text) label.text = text;
        return true;
    }
}
