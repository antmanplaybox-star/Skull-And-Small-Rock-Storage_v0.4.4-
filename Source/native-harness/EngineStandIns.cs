#nullable disable
// Minimal API stand-ins for executing the production prefab setup off-game.
// They validate hierarchy/list assembly, not Unity rendering or native saves.
namespace UnityEngine
{
    public class Object
    {
        private static long _next;internal bool Destroyed;
        internal static readonly List<Component> SceneComponents = new();
        internal static int SceneQueries;
        public T TryCast<T>() where T : Object => this as T;
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Object> FindObjectsByType(
            Il2CppSystem.Type type, FindObjectsInactive inactive, FindObjectsSortMode sort)
        {
            if (sort != FindObjectsSortMode.None) throw new Exception("Unnecessary sorted scene enumeration.");
            SceneQueries++;
            return new(SceneComponents.Where(component => !component.Destroyed && component.gameObject.scene.IsValid() &&
                type.IsInstanceOfType(component) && (inactive == FindObjectsInactive.Include || component.gameObject.activeInHierarchy))
                .Cast<Object>().ToArray());
        }
        public IntPtr Pointer{get;}=new(Interlocked.Increment(ref _next));
        public virtual string name{get;set;}="";
        public static Sons.Gameplay.RobbyOrderData Instantiate(Sons.Gameplay.RobbyOrderData source)=>
            new(){name=source.name,_getItemOrders=source._getItemOrders};
        public static implicit operator bool(Object value)=>value!=null&&!value.Destroyed;
        public static GameObject Instantiate(GameObject source,Transform parent,bool keepWorld)
        {
            var copy=new GameObject(source.name);copy.layer=source.layer;copy.SetActive(source.activeSelf);copy.transform.SetParent(parent,false);
            copy.transform.localPosition=source.transform.localPosition;copy.transform.localRotation=source.transform.localRotation;copy.transform.localScale=source.transform.localScale;
            foreach(var component in source.AllComponents.Where(c=>c is not Transform))
            {
                var target=copy.AddComponent(component.GetType());
                foreach(var field in component.GetType().GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public))
                    field.SetValue(target,field.GetValue(component) is Array a?a.Clone():field.GetValue(component));
            }
            foreach(var child in source.transform.Children)Instantiate(child.gameObject,copy.transform,false);
            return copy;
        }
        public static void Destroy(Object value)
        {
            value.Destroyed=true;
            if(value is GameObject go){go.SetActive(false);go.transform.SetParent(null,false);}
        }
    }
    public class Component:Object
    {
        public GameObject gameObject{get;internal set;}=null!;
        public Transform transform=>gameObject.transform;
        public override string name{get=>gameObject.name;set=>gameObject.name=value;}
        public T GetComponent<T>()where T:Component=>gameObject.GetComponent<T>();
        public T GetComponentInParent<T>(bool includeInactive)where T:Component=>gameObject.GetComponentInParent<T>(includeInactive);
        public T GetComponentInChildren<T>(bool includeInactive)where T:Component=>GetComponentsInChildren<T>(includeInactive).FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive)where T:Component=>gameObject.GetComponentsInChildren<T>(includeInactive);
    }
    public class MonoBehaviour:Component
    {
        public bool enabled=true;
        public bool isActiveAndEnabled=>enabled&&gameObject.activeInHierarchy;
        public MonoBehaviour(){}
        public MonoBehaviour(IntPtr pointer){}
    }
    public sealed class GameObject:Object
    {
        private readonly List<Component> _components=new();
        internal IEnumerable<Component> AllComponents=>_components;
        public Transform transform{get;}
        public Scene scene {get;} = new();
        public int layer;public bool activeSelf{get;private set;}=true;
        public bool activeInHierarchy=>!Destroyed&&activeSelf&&(transform.parent==null||transform.parent.gameObject.activeInHierarchy);
        public GameObject(string name){this.name=name;transform=new(){gameObject=this};_components.Add(transform);}
        public int ActiveWrites;
        public void SetActive(bool active)
        {
            var was = activeInHierarchy;
            activeSelf = active; ActiveWrites++;
            if (!was && activeInHierarchy)
                foreach (var stimulus in GetComponentsInChildren<Sons.Ai.Vail.StimuliTypes.RockPickupStimuli>(false))
                    if (stimulus.enabled) stimulus.OnEnableForTest();
        }
        public T AddComponent<T>() where T:Component => (T)AddComponent(typeof(T));
        internal Component AddComponent(Type type)
        {
            var value = (Component)(type.GetConstructor(Type.EmptyTypes) != null
                ? Activator.CreateInstance(type) : Activator.CreateInstance(type,new object[]{IntPtr.Zero}));
            value.gameObject=this; _components.Add(value); SceneComponents.Add(value);
            if (activeInHierarchy && value is SkullStorage.KelvinSmallRockSource marker) marker.OnEnable();
            if (activeInHierarchy && value is Sons.Ai.Vail.StimuliTypes.RockPickupStimuli rock) rock.OnEnableForTest();
            return value;
        }
        public T GetComponent<T>()where T:Component=>_components.OfType<T>().FirstOrDefault(c=>!c.Destroyed);
        public T GetComponentInParent<T>(bool includeInactive)where T:Component
        {for(var t=transform;t!=null;t=t.parent){var found=t.gameObject.GetComponent<T>();if(found!=null)return found;}return null;}
        public T GetComponentInChildren<T>(bool includeInactive)where T:Component=>GetComponentsInChildren<T>(includeInactive).FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive)where T:Component
        {
            var result=new List<T>();
            void Visit(GameObject go)
            {
                if(go.Destroyed||!includeInactive&&!go.activeSelf)return;
                result.AddRange(go._components.OfType<T>().Where(c=>!c.Destroyed));
                foreach(var child in go.transform.Children)Visit(child.gameObject);
            }
            Visit(this);return result.ToArray();
        }
    }
    public sealed class Transform:Component
    {
        internal readonly List<Transform> Children=new();
        public Transform parent{get;private set;}
        public Vector3 localPosition;public Quaternion localRotation=new(0,0,0,1);public Vector3 localScale=Vector3.one;
        public Vector3 position{get=>parent==null?localPosition:parent.position+localPosition;set=>localPosition=parent==null?value:value-parent.position;}
        public void SetParent(Transform next,bool keepWorld){parent?.Children.Remove(this);parent=next;next?.Children.Add(this);}
        public int GetSiblingIndex()=>parent?.Children.IndexOf(this)??0;
        public bool IsChildOf(Transform target){for(var t=this;t!=null;t=t.parent)if(t.Pointer==target.Pointer)return true;return false;}
        public Transform Find(string path)
        {
            var next=this;foreach(var name in path.Split('/')){next=next.Children.FirstOrDefault(t=>t.name==name&&!t.gameObject.Destroyed);if(next==null)return null;}return next;
        }
    }
    public readonly record struct Vector3(float x,float y,float z)
    {
        public static Vector3 zero=>new();public static Vector3 one=>new(1,1,1);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public static Vector3 Scale(Vector3 a,Vector3 b)=>new(a.x*b.x,a.y*b.y,a.z*b.z);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator-(Vector3 a)=>new(-a.x,-a.y,-a.z);
        public static Vector3 operator/(Vector3 a,float b)=>new(a.x/b,a.y/b,a.z/b);
    }
    public readonly record struct Quaternion(float x,float y,float z,float w)
    {
        public static Quaternion Euler(Vector3 a){var q=System.Numerics.Quaternion.CreateFromYawPitchRoll(a.y*MathF.PI/180,a.x*MathF.PI/180,a.z*MathF.PI/180);return new(q.X,q.Y,q.Z,q.W);}
        public static Quaternion operator*(Quaternion a,Quaternion b){var q=System.Numerics.Quaternion.Multiply(new System.Numerics.Quaternion(a.x,a.y,a.z,a.w),new System.Numerics.Quaternion(b.x,b.y,b.z,b.w));return new(q.X,q.Y,q.Z,q.W);}
        public static float Angle(Quaternion a,Quaternion b){var dot=MathF.Abs(a.x*b.x+a.y*b.y+a.z*b.z+a.w*b.w);return 2*MathF.Acos(Math.Clamp(dot,0,1))*180/MathF.PI;}
    }
    public sealed class Mesh:Object{public int vertexCount;}
    public sealed class Material:Object{}
    public class Renderer:Component{public Material[] sharedMaterials=Array.Empty<Material>();public bool enabled=true,forceRenderingOff;}
    public sealed class MeshRenderer:Renderer{}
    public sealed class MeshFilter:Component{public Mesh sharedMesh=null!;}
    public class Collider:Component{}
    public class Rigidbody:Component{}
    public enum FindObjectsInactive { Exclude, Include }
    public enum FindObjectsSortMode { None, InstanceID }
    public sealed class Scene { public bool Valid=true; public bool IsValid()=>Valid; }
    public sealed class BoxCollider:Collider{}
    public static class Time{public static float unscaledTime;}
}
public static class GreeblePlugin
{
    public static PathologicalGames.SpawnPool Pool;
}
namespace TheForest.Utils
{
    public static class LocalPlayer{public static UnityEngine.Transform Transform;}
}
namespace Il2CppSystem.Collections.Generic
{
    public class List<T>:System.Collections.Generic.List<T>
    {
        private static long _next;
        public IntPtr Pointer{get;}=new(Interlocked.Increment(ref _next));
    }
}
namespace Sons.Crafting.Structures
{
    using UnityEngine;
    public sealed class StructureCraftingRecipeIngredient{public int ItemId,Count;}
    public sealed class StructureRecipe{public Il2CppSystem.Collections.Generic.List<StructureCraftingRecipeIngredient> _ingredients=new();}
    public sealed class StructureCraftingNode:MonoBehaviour
    {
        public StructureRecipe _recipe=new();
        public Il2CppSystem.Collections.Generic.List<CraftingIngredientLink> _craftingIngredientLinks=new();
        public sealed class CraftingIngredientLink
        {
            public StructureCraftingRecipeIngredient _Ingredient_k__BackingField=new();
            public Il2CppSystem.Collections.Generic.List<StructureCraftingNodeIngredient> _ingredients=new();
            public Il2CppSystem.Collections.Generic.List<GameObject> _Renderables_k__BackingField=new();
            public int _AppliedCount_k__BackingField;
            public StructureCraftingRecipeIngredient Ingredient=>_Ingredient_k__BackingField;
            public Il2CppSystem.Collections.Generic.List<StructureCraftingNodeIngredient> Ingredients=>_ingredients;
            public Il2CppSystem.Collections.Generic.List<GameObject> Renderables=>_Renderables_k__BackingField;
        }
    }
    public sealed class StructureGhostSwapper:MonoBehaviour
    {
        public Renderer _renderer=null!;public Material[] _originalMaterialList=Array.Empty<Material>();
        public Material[] _ghostedMaterials;public bool _isInitialised;
    }
    public sealed class StructureCraftingNodeIngredient:MonoBehaviour
    {
        public int _itemId;public bool _requiresAllPreviousIngredients;
        public Il2CppSystem.Collections.Generic.List<Collider> _colliders=new();
        public Il2CppSystem.Collections.Generic.List<MonoBehaviour> _activateIngredientRendererReceivers=new();
        public static int ThrowOnValidation,Validations;
        public void OnValidate(){if(++Validations==ThrowOnValidation)throw new InvalidOperationException("Injected setup failure.");}
    }
}
namespace SkullStorage
{
    using SkullStorage.Core;
    using UnityEngine;
    internal static class Mod
    {internal static readonly List<string> Messages=new();internal static string FailOnMessage="";internal static void Info(string message){if(FailOnMessage.Length>0&&message.StartsWith(FailOnMessage,StringComparison.Ordinal))throw new InvalidOperationException("Injected late setup failure.");Messages.Add(message);}}
    internal static class DesignerRuntime
    {internal static Vector3 Vector(DesignPoint p)=>new(p.X,p.Y,p.Z);}
    internal static class ApprovedSmallRockDesign
    {internal static FrameDesign Design=null!;internal static FrameDesign Load()=>Design.Copy();}
    internal sealed class SmallRockStorageHolder:MonoBehaviour{}
    internal static class SmallRockVisuals{internal static Sons.Items.Core.ItemData Data;internal static void Configure(Sons.Inventory.InWorldLayoutItem slot){}}
    internal static class KelvinSmallRocks
    {
        internal static bool Enabled=true,ThrowOnTrack,ThrowOnUntrack;
        internal static KelvinRockSources ProductionSources;
        internal static readonly HashSet<IntPtr> Tracked=new();
        internal static int Reports,TrackCalls,UntrackCalls;
        internal static Sons.Ai.Vail.VailActor SmallSearchActor;
        internal static bool IsSmallTask(Sons.Ai.Vail.VailActor actor) => Enabled && actor != null && actor.Pointer == SmallSearchActor?.Pointer;
        internal static bool IsSmallTask(Sons.Gameplay.Robby robby) => robby != null && IsSmallTask(robby._actor);
        internal static void TrackPickup(Sons.Gameplay.PickUp pickup)
        {if(ThrowOnTrack)throw new InvalidOperationException("Injected source failure");TrackCalls++;Tracked.Add(pickup.Pointer);ProductionSources?.Observe(pickup);}
        internal static void UntrackPickup(Sons.Gameplay.PickUp pickup)
        {if(ThrowOnUntrack)throw new InvalidOperationException("Injected cleanup failure");UntrackCalls++;Tracked.Remove(pickup.Pointer);ProductionSources?.Remove(pickup);}
        internal static void Report(string action,Exception ex){Reports++;}
    }
}
namespace Il2CppInterop.Runtime.Attributes
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class HideFromIl2CppAttribute:Attribute{}
}

namespace Sons.Inventory
{
    using UnityEngine;
    public sealed class ItemInstance:UnityEngine.Object{public int Id;public int _itemID{get=>Id;set=>Id=value;}}
    public sealed class ItemInstanceManager:MonoBehaviour
    {
        public sealed class Items{public int Count,MaxCount;public Il2CppSystem.Collections.Generic.List<ItemInstance> UniqueInstances=new();}
        public Dictionary<int,Items> _itemsMap=new();
        public int GetItemCount(int id)=>_itemsMap.TryGetValue(id,out var data)?data.Count:0;
        public void SetItemMaxCount(int id,int capacity)=>_itemsMap[id].MaxCount=capacity;
    }
    public sealed class StructureStorage:MonoBehaviour{public ItemInstanceManager _itemInstanceManager;}
    public sealed class InventoryLayoutItemGroup:MonoBehaviour{}
    public sealed class WorldItemState{public int ItemId;}
    public sealed class WorldItemSaver:MonoBehaviour{public Sons.Gameplay.PickUp _pickUpComponent;public WorldItemState _itemState;}
    public sealed class WorldItemManager:MonoBehaviour
    {
        public static WorldItemManager Instance;
        public Il2CppSystem.Collections.Generic.List<WorldItemSaver> _worldItems=new();
        public static bool TryGetInstance(out WorldItemManager manager){manager=Instance;return manager!=null&&manager;}
    }
    public sealed class InWorldLayoutItem:MonoBehaviour
    {public ItemInstance _ItemInstance_k__BackingField;public bool _isInitialized=true,_goldPlatingPending,_fadeGoldPlating,_isGoldPlated;}
    public sealed class InWorldLayoutItemGroup:MonoBehaviour
    {
        public int _maxAmount=17,_itemId=476;public bool _allowRandomSpawnRotation=true,_isOneToOneCollection;public StructureStorage _storage;
        public bool _uiIsActive,_showCountReadoutUi;
        public InWorldLayoutItemInteractionUiToggler Ui;
        public int UiLookups;
        public bool GetUiToggler(out InWorldLayoutItemInteractionUiToggler ui){UiLookups++;ui=Ui;return ui!=null&&ui;}
        public Il2CppSystem.Collections.Generic.List<InWorldLayoutItem> _layoutItems=new();
        public Il2CppSystem.Collections.Generic.List<int> _availableLayoutItemIndexes=new(),_layoutItemIndexesUsed=new();
        public int Refreshes;public void RefreshLayout()=>Refreshes++;
    }
    public sealed class InWorldLayoutItemInteractionUiToggler:MonoBehaviour
    {public TMPro.TextMeshProUGUI _countReadoutUiElement;}
}
namespace TMPro
{
    public sealed class TextMeshProUGUI:UnityEngine.MonoBehaviour
    {
        private string _text="";
        public int Writes;
        public string text{get=>_text;set{_text=value;Writes++;}}
    }
}
namespace Sons.Gameplay
{
    public sealed class PickUp:UnityEngine.MonoBehaviour
    {
        public static string PickupsPoolId = "PickUps";
        public UnityEngine.GameObject _destroyTarget;
        public Sons.Items.Core.ItemData _itemDataCached;
        public Sons.Items.Core.ItemRenderable _itemRenderable;
        public Sons.Inventory.ItemInstance ItemInstance;
        public int _itemId;public bool _isCollected,_isBeingDestroyed,_pendingDestroyThroughBolt,_forceDisabled;
    }
    public sealed class ItemHookPoint:UnityEngine.MonoBehaviour {}
    public sealed class VirtualPickupSwitcher:UnityEngine.MonoBehaviour{public PickUp _pickup;public UnityEngine.Transform _rootTransform;}
    public sealed class VirtualPickup:UnityEngine.MonoBehaviour
    {
        public int _itemIdCached;public Sons.Inventory.ItemInstance _itemInstance;
        public float Radius=10,ActiveRadius=8;public bool CanActivate=true,ThrowOnRefresh;
        public Action<VirtualPickup> OnRefresh;
        public int RefreshChecks,Activations;
        public UnityEngine.Vector3 GetTransformPosition()=>transform.position;
        public float GetRadius()=>Radius;public float GetActiveRadius()=>ActiveRadius;
        public void SetRadius(float radius)=>Radius=radius;public void SetActiveRadius(float radius)=>ActiveRadius=radius;
        public void RefreshShouldBeActive(){RefreshChecks++;}
        public bool ShouldBeActive()=>CanActivate;
        public void MainThreadRefresh(){if(ThrowOnRefresh)throw new InvalidOperationException("Injected native activation failure");Activations++;if(OnRefresh!=null){OnRefresh(this);return;}_itemInstance=null;gameObject.SetActive(false);}
    }
    public sealed class VirtualPickupManager:UnityEngine.MonoBehaviour
    {
        public static VirtualPickupManager Instance;
        public Dictionary<int,Il2CppSystem.Collections.Generic.List<VirtualPickupSwitcher>> _virtualPickupSwitcherInstances=new();
        public Dictionary<int,Il2CppSystem.Collections.Generic.List<VirtualPickup>> _virtualPickupInstances=new();
        public static bool TryGetInstance(out VirtualPickupManager manager){manager=Instance;return manager!=null&&manager;}
    }
    public sealed class RobbyOrderData:UnityEngine.Object
    {public Il2CppSystem.Collections.Generic.List<Robby.RobbyGetOrder> _getItemOrders=new();}
    public sealed class Robby
    {
        public Sons.Ai.Vail.VailActor _actor;
        public sealed class RobbyGetOrder:UnityEngine.Object
        {
            public string _itemName="",_itemType="",_needsStimuli="";
            public UnityEngine.Object _controllerOverride;
            public object _needsStimuliType;
            public bool _enabled,_restartAfterExpire,_checkCompleteOnDrop;
            public float _maxStimuliRange,_expireTimeMinutes;
        }
    }
}
namespace Sons.Ai.Vail{public sealed class VailActor:UnityEngine.MonoBehaviour{}}


namespace PathologicalGames
{
    public static class PoolManager { public static Dictionary<string, SpawnPool> Pools = new(); }
    public sealed class SpawnPool : UnityEngine.MonoBehaviour
    { public Il2CppSystem.Collections.Generic.List<UnityEngine.Transform> _spawned = new(); }
    public sealed class PoolLink : UnityEngine.MonoBehaviour { public PrefabPool _prefabPool; }
    public sealed class PrefabPool { public UnityEngine.Transform prefab; }
}
namespace Il2CppInterop.Runtime
{
    public static class Il2CppType { public static Il2CppSystem.Type Of<T>() => new(typeof(T)); }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public sealed class Il2CppReferenceArray<T>
    {
        private readonly T[] _data;
        public int Length => _data.Length;
        public Il2CppReferenceArray(int size) => _data = new T[size];
        public Il2CppReferenceArray(T[] data) => _data = data;
        public T this[int index] => _data[index];
    }
}
namespace Sons.Items.Core
{
    public sealed class ItemData : UnityEngine.Object { public int Id; public UnityEngine.Transform PickupPrefab; }
    public sealed class ItemRenderable : UnityEngine.MonoBehaviour { public int ItemId; }
}
namespace Sons.Ai.Vail.Inventory
{
    using UnityEngine;
    using Il2CppInterop.Runtime.InteropTypes.Arrays;
    public sealed class VailPickup : MonoBehaviour
    {
        public string _itemType;
        public Transform _root, _pickupTransform;
        public Rigidbody _rigidbody;
        public Il2CppReferenceArray<Collider> _colliders;
        public Il2CppReferenceArray<GameObject> _enabledOnDrop;
    }
}
namespace Sons.Ai.Vail.StimuliTypes
{
    using UnityEngine;
    public sealed class RockPickupStimuli : MonoBehaviour
    {
        public Sons.Ai.Vail.Inventory.VailPickup _target;
        public Transform _transform;
        public bool _isValid, ReadyWhenEnabled;
        public void SetStaticPosition(bool value) {}
        public void SetValid(bool value) => _isValid = value;
        public void SetToClosestNavGraph() {}
        public void OnEnableForTest() => ReadyWhenEnabled =
            _target != null && _target._root != null && _target._pickupTransform != null && _isValid && _transform != null;
    }
}
