namespace SkullStorage.Core;

// Cached by physical actor/inventory, with one authoritative Robby controller.
// A background menu copy must not overwrite a command received by that actor.
public sealed class KelvinOwnerTasks
{
    private readonly Dictionary<IntPtr,IntPtr> _actors=new(),_inventories=new();
    private readonly Dictionary<IntPtr,bool> _small=new();
    public IntPtr OwnerForActor(IntPtr actor)=>_actors.GetValueOrDefault(actor);
    public IntPtr OwnerForInventory(IntPtr inventory)=>_inventories.GetValueOrDefault(inventory);
    public IntPtr[] Owners=>_actors.Values.Distinct().ToArray();
    public bool AnySmall=>_actors.Values.Any(owner=>_small.GetValueOrDefault(owner));
    public bool Bind(IntPtr actor,IntPtr inventory,IntPtr owner,bool replace)
    {
        if(actor==IntPtr.Zero||owner==IntPtr.Zero)return false;
        var previous=OwnerForActor(actor);
        if(previous!=IntPtr.Zero&&previous!=owner&&!replace)return false;
        if(previous!=IntPtr.Zero&&previous!=owner)_small.Remove(previous);
        _actors[actor]=owner;
        if(inventory!=IntPtr.Zero)_inventories[inventory]=owner;
        return true;
    }
    public void SetOrder(IntPtr owner,bool small){if(owner!=IntPtr.Zero)_small[owner]=small;}
    public bool IsSmallActor(IntPtr actor)=>_small.GetValueOrDefault(OwnerForActor(actor));
    public bool IsSmallInventory(IntPtr inventory)=>_small.GetValueOrDefault(OwnerForInventory(inventory));
    public void Clear(){_actors.Clear();_inventories.Clear();_small.Clear();}
}
