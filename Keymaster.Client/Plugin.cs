using BepInEx;
#if !SPT50
using BepInEx.Bootstrap;
#endif
using BepInEx.Configuration;
using BepInEx.Logging;
using Keymaster.Shared;

namespace Keymaster.Client
{
#if SPT50
  /// <summary>Started by KeymasterBep6Plugin (Keymaster.Client.Bep6), the BepInEx 6 entry point.</summary>
  public static class Plugin
  {
#else
  [BepInPlugin("com.lennoxp90.keymaster", "Keymaster", Version)]
  [BepInDependency(FikaHeadlessGuid, BepInDependency.DependencyFlags.SoftDependency)]
  public class Plugin : BaseUnityPlugin
  {
    void Awake() => Init(Logger, Config, Chainloader.PluginInfos.ContainsKey);
#endif
#if SPT50
    public const string Version = "2.0.1";
#else
    public const string Version = "1.1.1";
#endif
    internal const string FikaHeadlessGuid = "com.fika.headless";
    static ManualLogSource _log;

    internal static void Init(ManualLogSource log, ConfigFile config, System.Func<string, bool> hasPlugin)
    {
      _log = log;
      if (hasPlugin(FikaHeadlessGuid)) { Log("headless detected; Keymaster is off"); return; }
      KeymasterSettings.Bind(config);
      if (!KeymasterApi.Refresh(initial: true)) { Log("server half not found; Keymaster is off"); return; }
      new LearnPatch().Enable();
      new ArmPatch().Enable();
      new CaseRiskPatch().Enable();
      new FlushPatch().Enable();
      new GameEndPatch().Enable();
      new MenuBackPatch().Enable();
      new ContextMenuPatch().Enable();
      new AccessKeyPatch().Enable();   // 4.1: Keymaster.Client/AccessKeyPatch.cs; 5.0: Keymaster.Client.Bep6/AccessKeyPatch50.cs
      new UI.WindowShowPatch().Enable();
      new UI.WindowClosePatch().Enable();
#if SPT50
      new UI.GridsViewShowPatch(typeof(EFT.UI.DragAndDrop.GeneratedGridsView)).Enable();
      new UI.GridsViewShowPatch(typeof(EFT.UI.DragAndDrop.TemplatedGridsView)).Enable();
#else
      new UI.WindowGridsPatch().Enable();
#endif
      new UI.QuickMoneyPatch().Enable();
      new UI.CaseIconMoneyPatch().Enable();
      new UI.PickupCap().Enable();
      new UI.MergedUsesPatch().Enable();
      new ShaderRebind().Enable();
      new IconRefresh().Enable();
    }

    public static void Log(string line) => _log.LogInfo("Keymaster: " + line);
    public static void Warn(string line) => _log.LogWarning("Keymaster: " + line);
    /// <summary>One summary line: a warning when something was left where it is.</summary>
    public static void Report((string Line, bool Warn) s) { if (s.Warn) Warn(s.Line); else Log(s.Line); }
    public static void Detail(string line) { if (KeymasterSettings.Verbose.Value) _log.LogInfo("Keymaster: " + line); }
  }

  public static class KeymasterSettings
  {
    public static ConfigEntry<CopyChoice> Copy;
    public static ConfigEntry<bool> Verbose;
    public static ConfigEntry<bool> LiveDangerously;

    public static void Bind(ConfigFile c)
    {
      Copy = c.Bind("Keys", "Key copy", CopyChoice.Freshest, "Which copy goes into the case when you own several");
      LiveDangerously = c.Bind("Keys", "I like to live dangerously", false,
        "No warning when the KM Case goes on your PMC outside the secure container. Out there a death loses the case with every key and all the money in it");
      Verbose = c.Bind("Debug", "Verbose logging", false, "One log line per moved item");
    }

    /// <summary>Money targets live in the profile state, set from a money cell's SET TARGET.</summary>
    public static int Target(string currencyTpl) =>
      KeymasterApi.State.MoneyTargets.TryGetValue(currencyTpl, out var t) ? MoneyPlanner.ClampTarget(currencyTpl, t) : 0;
  }
}
