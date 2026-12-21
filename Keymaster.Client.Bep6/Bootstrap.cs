using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;

namespace Keymaster.Client
{
  /// <summary>The BepInEx 6 / il2cpp entry point, for SPT 5.0. Everything else is the shared Plugin.</summary>
  [BepInDependency(Plugin.FikaHeadlessGuid, BepInDependency.DependencyFlags.SoftDependency)]
  [BepInPlugin("com.lennoxp90.keymaster", "Keymaster", Plugin.Version)]
  public class KeymasterBep6Plugin : BasePlugin
  {
    public override void Load()
    {
      if (IL2CPPChainloader.Instance.Plugins.ContainsKey(Plugin.FikaHeadlessGuid)) { Log.LogInfo("Keymaster: headless detected; Keymaster is off"); return; }
      // The panel is a managed component the game calls through its own interfaces (IContainerView, the item event
      // handlers): il2cpp must know the type, with those interfaces, before the first AddComponent. The injector reads
      // the interfaces from the declaration and logs any method it cannot map.
      if (!ClassInjector.IsTypeRegisteredInIl2Cpp<UI.KeymasterPanel>()) ClassInjector.RegisterTypeInIl2Cpp<UI.KeymasterPanel>();
      // The empty money cell takes right-clicks (SET TARGET) through IPointerClickHandler, so it is injected the same way.
      if (!ClassInjector.IsTypeRegisteredInIl2Cpp<UI.MoneyTarget.Cell>()) ClassInjector.RegisterTypeInIl2Cpp<UI.MoneyTarget.Cell>();
      Plugin.Init(Log, Config, IL2CPPChainloader.Instance.Plugins.ContainsKey);
      // Patches whose target did not resolve, in one line: on 5.0 the likeliest way this port fails quietly.
      ModulePatch.Summarise("Keymaster");
    }
  }
}
