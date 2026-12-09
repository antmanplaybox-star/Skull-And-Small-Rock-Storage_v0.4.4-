using Il2CppInterop.Runtime.Attributes;
using Sons.Gameplay;
using UnityEngine;

namespace SkullStorage;

// Lives on the physical pickup. An inactive player-trigger child can still
// be picked up by Kelvin, and pooling the physical object retires its AI target.
public sealed class KelvinSmallRockSource : MonoBehaviour
{
    private PickUp? _pickup;
    public KelvinSmallRockSource(IntPtr pointer) : base(pointer) {}

    [HideFromIl2Cpp]
    internal void Bind(PickUp pickup) => _pickup = pickup;

    public void OnEnable()
    {
        if (!KelvinSmallRocks.Enabled) return;
        try
        {
            if (_pickup == null || !_pickup)
                _pickup = GetComponent<PickUp>() ?? GetComponentInChildren<PickUp>(true);
            if (_pickup != null && _pickup) KelvinSmallRocks.TrackPickup(_pickup);
        }
        catch (Exception ex) { KelvinSmallRocks.Report("loose source activation", ex); }
    }

    public void OnDisable() => Cleanup();
    public void OnDestroy() => Cleanup();

    [HideFromIl2Cpp]
    private void Cleanup()
    {
        try { if (_pickup is not null) KelvinSmallRocks.UntrackPickup(_pickup); }
        catch (Exception ex) { KelvinSmallRocks.Report("loose source cleanup", ex); }
    }
}
