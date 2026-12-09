using SkullStorage.Core;

internal static class KelvinOwnerTests
{
    internal static void Run()
    {
        var count=0;void Check(bool ok,string why){count++;if(!ok)throw new Exception(why);}
        var tasks=new KelvinOwnerTasks();var actor=new IntPtr(1);var inventory=new IntPtr(2);var current=new IntPtr(3);var copy=new IntPtr(4);
        Check(tasks.Bind(actor,inventory,current,false),"Initial actor owner was not registered.");tasks.SetOrder(current,true);
        Check(tasks.AnySmall&&tasks.IsSmallActor(actor)&&tasks.IsSmallInventory(inventory),"Small-rock task is not shared by the physical actor and inventory.");
        Check(!tasks.Bind(actor,inventory,copy,false),"An incidental notebook copy replaced the active task owner.");
        tasks.SetOrder(copy,false);
        Check(tasks.AnySmall&&tasks.OwnerForActor(actor)==current,"An unrelated controller cleared the active small-rock order.");
        Check(tasks.Bind(actor,inventory,copy,true),"The controller receiving a new command could not become owner.");tasks.SetOrder(copy,false);
        Check(!tasks.AnySmall&&!tasks.IsSmallActor(actor)&&!tasks.IsSmallInventory(inventory),"Switching to Long Sticks left a stale Small Rocks order active.");
        tasks.SetOrder(current,true);
        Check(!tasks.AnySmall&&!tasks.IsSmallActor(actor),"A stale cached Small Rocks controller reactivated the old task.");
        Check(!tasks.Bind(actor,inventory,current,false)&&tasks.OwnerForInventory(inventory)==copy,"A background owner refresh undid the player's command switch.");
        Check(tasks.Owners.SequenceEqual(new[]{copy}),"Multiple controller copies represent one physical Kelvin actor.");
        tasks.Bind(actor,inventory,current,true);tasks.SetOrder(current,true);
        Check(tasks.AnySmall&&tasks.IsSmallInventory(inventory),"Switching back to Small Rocks did not reactivate the selected owner.");
        tasks.SetOrder(current,false);Check(!tasks.AnySmall,"A cancelled/inactive actual order remained active.");
        var actor2=new IntPtr(5);var inventory2=new IntPtr(6);var owner2=new IntPtr(7);tasks.Bind(actor2,inventory2,owner2,false);tasks.SetOrder(owner2,true);
        Check(tasks.IsSmallActor(actor2)&&!tasks.IsSmallActor(actor)&&!tasks.IsSmallInventory(inventory),"Physical actors share an incorrect task state.");
        Check(!tasks.Bind(IntPtr.Zero,inventory,current,true)&&!tasks.Bind(actor,inventory,IntPtr.Zero,true),"Invalid native identity was accepted.");
        tasks.Clear();Check(!tasks.AnySmall&&tasks.Owners.Length==0&&tasks.OwnerForActor(actor)==IntPtr.Zero,"World reset retained actor task state.");
        Console.WriteLine($"PASS {count} production Kelvin owner/task regressions: controller aliases, actual command switching, stale cache isolation, independent actors and world reset.");
    }
}
