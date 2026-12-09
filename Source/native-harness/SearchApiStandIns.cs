#nullable disable
namespace Il2CppSystem
{
    public sealed class Type
    {
        private readonly System.Type _type;
        public Type(System.Type type) => _type = type;
        public bool IsInstanceOfType(object value) => _type.IsInstanceOfType(value);
        public override bool Equals(object other) => other is Type type && _type == type._type;
        public override int GetHashCode() => _type.GetHashCode();
    }
}

namespace Sons.Ai.Vail.StimuliQueries
{
    public sealed class StimuliQueryTargetMonoBehaviour
    {
        public Il2CppSystem.Type _stimuliType;
    }
}

namespace Sons.Ai.Vail.StimuliTypes
{
    public sealed class ItemHolderStimuli : UnityEngine.MonoBehaviour { }
}

namespace RedLoader.Preferences
{
    public sealed class ConfigEntry<T>
    {
        public T Value;
        public T Min, Max;
        public void SetRange(T min, T max) { Min = min; Max = max; }
    }
}

namespace RedLoader
{
    public static class ConfigSystem
    {
        public static Category CreateFileCategory(string id, string name, string file) => new();
    }
    public sealed class Category
    {
        public Preferences.ConfigEntry<T> CreateEntry<T>(string key, T value, string name, string description) => new() { Value = value };
    }
}

namespace SonsSdk.Attributes
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class SettingsUiMode : Attribute
    {
        public enum ESettingsUiMode { OptIn }
        public SettingsUiMode(ESettingsUiMode mode) { }
    }
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SettingsUiIncludeAttribute : Attribute { }
}
