using System.Linq;
using System.Reflection;
using EFT;
using EFT.Interactive;
using Keymaster.Client.Wire;
using Keymaster.Shared;

namespace Keymaster.Client
{
  /// <summary>Once per raid: every door/container KeyId in the loaded scene goes to the server.</summary>
  public class LearnPatch : ModulePatch
  {
    protected override MethodBase GetTargetMethod() => typeof(GameWorld).GetMethod(nameof(GameWorld.OnGameStarted));

    [PatchPostfix]
    static void Postfix(GameWorld __instance)
    {
      try
      {
        Plugin.Detail("OnGameStarted on " + __instance.GetType().Name + " location=" + __instance.LocationId);
        if (string.IsNullOrEmpty(__instance.LocationId)) return;
        if (!TryMapVariant(__instance.LocationId, out var variant, out var why))
        {
          Plugin.Log($"learn skipped for {__instance.LocationId}: {why}");
          return;
        }
        var keys = LocationScene.GetAllObjects<WorldInteractiveObject>()
          .Select(o => o.KeyId).Where(k => !string.IsNullOrEmpty(k)).Distinct().ToList();
        var req = new LearnRequestC { Location = __instance.LocationId, Variant = variant, EftBuild = EftBuild, Keys = keys };
        System.Threading.Tasks.Task.Run(() => Post(req));
        Plugin.Detail($"learned {KeyTable.EntryKey(req.Location, req.Variant)}: {keys.Count} keys (variant {variant ?? "none"}, choice location {Api("ClassicMaps.Client.Api.Maps, ClassicMaps.Client", "CurrentLocationId") ?? "none"}, {why})");
      }
      catch (System.Exception ex) { Plugin.Warn("learning failed: " + ex.Message); }
    }

    /// <summary>The game's own build (EscapeFromTarkov.exe file version, e.g. 0.16.9.40743); Application.version is always "1.0".</summary>
    static readonly string EftBuild = BuildOf(System.Diagnostics.FileVersionInfo.GetVersionInfo(BepInEx.Paths.ExecutablePath));

    // From the numeric parts: Mono's FileVersion string drops the last digit (0.16.9.4074 for 0.16.9.40743).
    static string BuildOf(System.Diagnostics.FileVersionInfo v) => $"{v.FileMajorPart}.{v.FileMinorPart}.{v.FileBuildPart}.{v.FilePrivatePart}";

    static void Post(LearnRequestC req)
    {
      try { KeymasterApi.Learn(req); }
      catch (System.Exception ex) { Plugin.Warn("learn post failed: " + ex.Message); }
    }

    static string Api(string type, string member) => System.Type.GetType(type)?.GetProperty(member, BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string;

    /// <summary>The variant to file this raid's keys under, or false to skip the learn. Classic Maps first, and only for the map
    /// its choice was made for; MapVariants (4.1) as before when Classic Maps is absent. Soft: no compile-time reference.</summary>
    /// <summary>The swap's lookup variant for a location: null (the base list) when no variant applies to it.</summary>
    public static string MapVariant(string location) => TryMapVariant(location, out var v, out _) ? v : null;

    public static bool TryMapVariant(string location, out string variant, out string why)
    {
      var cm = System.Type.GetType("ClassicMaps.Client.Api.Maps, ClassicMaps.Client");
      if (cm != null)
      {
        var managed = cm.GetMethod("IsManaged", new[] { typeof(string) })?.Invoke(null, new object[] { location }) as bool? ?? false;
        var covers = cm.GetMethod("CurrentCovers", new[] { typeof(string) })?.Invoke(null, new object[] { location }) as bool? ?? false;
        return LearnVariant.TryChoose(location, Api("ClassicMaps.Client.Api.Maps, ClassicMaps.Client", "CurrentVariant"), managed,
          Api("ClassicMaps.Client.Api.Maps, ClassicMaps.Client", "CurrentLocationId"), covers, out variant, out why);
      }
      variant = Api("MapVariants.Client.Api.Maps, MapVariants.Client", "CurrentVariant");
      why = "MapVariants or none";
      return true;
    }
  }
}
