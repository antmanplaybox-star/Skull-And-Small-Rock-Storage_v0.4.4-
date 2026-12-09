using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SkullStorage.Core;
using Sons.Ai.Vail.Inventory;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;
using UnityEngine;

namespace SkullStorage;

// One private native rock stimulus attached to the same real object that is consumed on pickup.
internal sealed class KelvinRockTarget
{
    private const string ChildName = "SkullStorage_KelvinRockTarget";
    internal PickUp Item { get; }
    internal Transform Root { get; }
    internal VailPickup Ai { get; }
    internal RockPickupStimuli Stimulus { get; }
    private readonly string? _originalType;
    private readonly Transform? _originalRoot, _originalPickupTransform;

    internal bool IsLoose => Item != null && Item && Root != null && Root && Root.gameObject.activeInHierarchy &&
        Ai != null && Ai && Stimulus != null && Stimulus && Item.transform.IsChildOf(Root) &&
        !Item._isCollected && !Item._isBeingDestroyed && !Item._pendingDestroyThroughBolt && !Item._forceDisabled &&
        KelvinRockPickup.ItemId(Item) == SmallRockRules.ItemId &&
        !KelvinRockPickup.IsStoredOrCarried(Item);

    private KelvinRockTarget(PickUp item, Transform root, VailPickup ai, RockPickupStimuli stimulus)
    {
        Item = item; Root = root; Ai = ai; Stimulus = stimulus;
        _originalType = ai._itemType;
        _originalRoot = ai._root;
        _originalPickupTransform = ai._pickupTransform;
    }

    internal static KelvinRockTarget Create(PickUp item, Transform root)
    {
        var child = root.Find(ChildName)?.gameObject;
        if (child == null || !child)
        {
            child = new GameObject(ChildName);
            child.SetActive(false);
            child.transform.SetParent(root, false);
        }
        else child.SetActive(false);

        // Put VailPickup on the physical object the game will consume. Only
        // the AI notification lives on our child, so hiding it cannot hide the rock.
        var ai = root.GetComponent<VailPickup>();
        if (ai == null || !ai)
        {
            ai = root.gameObject.AddComponent<VailPickup>();
            ai._rigidbody = root.GetComponentInChildren<Rigidbody>(true);
            ai._colliders = new Il2CppReferenceArray<Collider>(root.GetComponentsInChildren<Collider>(true).ToArray());
            ai._enabledOnDrop = new Il2CppReferenceArray<GameObject>(0);
        }

        // Wire the target before OnEnable registers this rock with Vail.
        var stimulus = child.GetComponent<RockPickupStimuli>() ?? child.AddComponent<RockPickupStimuli>();
        stimulus._target = ai;
        stimulus._transform = child.transform;
        stimulus._isValid = true;
        stimulus.SetStaticPosition(false);
        var target = new KelvinRockTarget(item, root, ai, stimulus);
        ai._root = root;
        ai._itemType = SmallRockKelvinRules.ItemType;
        ai._pickupTransform = item.transform;
        return target;
    }

    internal void Retire()
    {
        Advertise(false);
        if (Ai == null || !Ai || Ai._itemType != SmallRockKelvinRules.ItemType) return;
        Ai._itemType = _originalType;
        Ai._root = _originalRoot;
        Ai._pickupTransform = _originalPickupTransform;
    }

    internal void Advertise(bool active)
    {
        if (Stimulus == null || !Stimulus) return;
        var child = Stimulus.gameObject;
        if (!active || Item == null || !Item || Item._isCollected || Item._isBeingDestroyed ||
            Root == null || !Root || !Root.gameObject.activeInHierarchy)
        {
            if (child.activeSelf) child.SetActive(false);
            return;
        }
        Stimulus._target = Ai;
        Stimulus.SetValid(true);
        if (!child.activeSelf) child.SetActive(true);
        Stimulus.SetToClosestNavGraph();
    }
}
