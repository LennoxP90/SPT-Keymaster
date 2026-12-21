using UnityEngine;

namespace Keymaster.Client
{
  /// <summary>What differs between the Mono (4.1) and il2cpp (5.0) game for Keymaster's own code.</summary>
  internal static class Il2Cpp
  {
#if SPT50
    /// <summary>A game object as T, or null. On il2cpp a C# cast only sees the wrapper type, never the native object's.</summary>
    public static T As<T>(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase o) where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase => o?.TryCast<T>();
#else
    public static T As<T>(object o) where T : class => o as T;
#endif

    /// <summary>A new UI object with its RectTransform (il2cpp's GameObject constructor takes no managed Type list).</summary>
    public static RectTransform NewRect(string name) => new GameObject(name).AddComponent<RectTransform>();
  }
}
