using System.Linq;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using Keymaster.Shared;

namespace Keymaster.Client
{
  /// <summary>
  /// 5.0 form of AccessKeyPatch: lets the map screen accept an access card that is in the stash or vault. EFT 1.3.5 checks
  /// cards in LocationAccessRequirementsUtility.TryFindSatisfiedRequirement, against a template-to-count table (a card
  /// must have that many charges left). When the game finds none, the copy the swap would load is moved into the case
  /// and returned as the card found; the raid-start flush confirms the move with the server.
  /// </summary>
  public class AccessKeyPatch : ModulePatch
  {
    protected override MethodBase GetTargetMethod() =>
      AccessTools.Method(typeof(LocationAccessRequirementsUtility), nameof(LocationAccessRequirementsUtility.TryFindSatisfiedRequirement));

    [PatchPostfix]
    static void Postfix(Il2CppSystem.Collections.Generic.IReadOnlyDictionary<string, int> accessKeyCount,
      ref Item selectedItem, ref string selectedTemplateId, ref int requiredCount, ref bool __result)
    {
      Plugin.Detail("access check: the game " + (__result ? "found " + selectedTemplateId : "found no card"));
      if (__result || accessKeyCount == null || !KeymasterApi.Available || !AtMenu()) return;
      if (!TarkovApplication.Exist(out var app)) return;
      var a = Swapper.MenuInventory(app);
      if (a?.Case == null) return;
      var copies = a.Copies();
      foreach (var tpl in copies.Select(c => c.Tpl).Distinct().ToList())
      {
        if (!accessKeyCount.TryGetValue(tpl, out var need)) continue;
        var id = LoadPlanner.Plan(new[] { tpl }, copies, KeymasterSettings.Copy.Value, false).ToCase.FirstOrDefault();
        var pick = copies.FirstOrDefault(c => c.ItemId == id);
        if (pick == null || pick.UsesLeft >= 0 && pick.UsesLeft < need) continue;
        _ = a.MoveToCase(pick.ItemId);   // applied locally at once; the Ready path's own flush confirms it with the server
        var item = a.InCase(pick.ItemId);
        if (item == null) { Plugin.Log("access card could not be moved into the case"); return; }
        selectedItem = item;
        selectedTemplateId = tpl;
        requiredCount = need;
        __result = true;
        Plugin.Log("access card moved into the case at the map screen");
        return;
      }
    }

    /// <summary>The menu or the hideout: the check also runs at a transit in raid, where nothing moves.</summary>
    static bool AtMenu() => !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance.LocationId == "hideout";
  }
}
