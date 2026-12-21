using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using Keymaster.Shared;

namespace Keymaster.Client
{
  public static class Returner
  {
    public static async Task<(string Line, bool Warn)> Run(InventoryAdapter a)
    {
      if (a.Case == null) return (null, false);
      var wanted = KeymasterApi.WantedKeys();
      var home = ReturnPlanner.Plan(wanted, a.Copies().Where(x => x.Where == KeyHome.Case).ToList(), KeymasterSettings.Copy.Value);
      var moved = 0; var stuck = 0;
      foreach (var id in home) if (await a.MoveHome(id)) moved++; else stuck++;

      var money = "";
      for (var i = 0; i < KeymasterIds.Currencies.Length; i++)
      {
        var cur = KeymasterIds.Currencies[i];
        var mp = MoneyPlanner.Plan(cur, KeymasterSettings.Target(cur), a.InCell(i + 1), new StackRef[0]);
        if (mp.Excess > 0 && await a.ReturnExcess(cur, mp.Excess, i + 1)) money += $", {Swapper.Code(cur)} -{mp.Excess}";
      }
      if (moved == 0 && stuck == 0 && money.Length == 0) return (null, false);
      return ($"returned {moved} keys" + (stuck > 0 ? $", {stuck} left in the case (no room)" : "") + money, stuck > 0);
    }

    /// <summary>Runs the return on the menu inventory, logs its line and sends the moves to the server.</summary>
    internal static async Task RunOnMenu(string why)
    {
      try
      {
        if (!TarkovApplication.Exist(out var app)) return;
        var a = Swapper.MenuInventory(app);
        for (var i = 0; i < 50 && a?.HasStash != true; i++) { await Task.Delay(200); a = Swapper.MenuInventory(app); }
        if (a?.HasStash != true) { Plugin.Warn("no menu stash to return to"); return; }
        var (line, warn) = await Run(a);
        if (line == null) return;
        Plugin.Report((line + " (" + why + ")", warn));
        var sent = await app.Session.FlushOperationQueue();
        if (!sent.Succeed) Plugin.Warn("the server did not confirm the return: " + sent.Error);
      }
      catch (System.Exception ex) { Plugin.Warn("return failed: " + ex.Message); }
    }
  }

  /// <summary>Records the location a local game ended on; the hideout is not a raid.</summary>
  public class GameEndPatch : ModulePatch
  {
    internal static string EndedOn;
    // (profileId, savageProfile, location, result, ...): 1.3.5 adds an overload that takes the game world first.
    protected override MethodBase GetTargetMethod() => typeof(TarkovApplication).GetMethods(BindingFlags.Instance | BindingFlags.Public)
      .Single(m => m.Name == nameof(TarkovApplication.OnGameEnd) && m.GetParameters()[0].ParameterType == typeof(string));

    [PatchPrefix]
    static void Prefix(TarkovApplication __instance, JsonType.LocationSettings.Location location)
    {
      var id = location?.Id;
      // A transit reloads no menu: the server already swapped the case for the next map.
      EndedOn = string.IsNullOrEmpty(id) || id == "hideout" || 
#if SPT50
        __instance.TransitionStatus.InTransition
#else
        __instance.transitionStatus.InTransition
#endif
         ? null : id;
    }
  }

  /// <summary>Back in the menu after a raid: spare keys and excess money go home.</summary>
  public class MenuBackPatch : ModulePatch
  {
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(TarkovApplication), nameof(TarkovApplication.ComebackToMainMenu));

    [PatchPostfix]
#if SPT50
    static void Postfix(Il2CppSystem.Threading.Tasks.Task __result)
#else
    static void Postfix(Task __result)
#endif
    {
      var endedOn = GameEndPatch.EndedOn;
      GameEndPatch.EndedOn = null;
      if (endedOn == null) return;
#if SPT50
      // SPT's adapter makes the game's il2cpp task awaitable; the continuation resumes on the main thread.
      var menu = SPTushonka.Reflection.Il2Cpp.Il2CppTaskExtensions.AsManaged(__result);
#else
      var menu = __result;
#endif
      menu.ContinueWith(t => { if (!t.IsFaulted && !t.IsCanceled) _ = Returner.RunOnMenu("after " + endedOn); },
        TaskScheduler.FromCurrentSynchronizationContext());
    }
  }

  /// <summary>Keymaster entries on item context menus: dump excess on the equipped case, always-bring on keys, set target on the case's money.</summary>
  public class ContextMenuPatch : ModulePatch
  {
    const string Dump = "Dump excess", Bring = "Bring on every map", Stop = "Stop bringing", Target = "Set target";

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions));

    [PatchPostfix]
    static void Postfix(ItemContext itemContext, ContextInteractions<EItemInfoButton> __result)
    {
      var item = itemContext?.Item;
      if (__result == null || item == null) return;
      foreach (var key in new[] { Dump, Bring, Stop, Target }) __result.RemoveDynamicInteraction(key);

      var tpl = item.StringTemplateId;
      if (tpl == KeymasterIds.CaseTpl && IsMenuCase(item))
        Add(__result, "keymaster.dump", Dump, () => _ = Returner.RunOnMenu("dump excess"));
      else if (KeymasterIds.Currencies.Contains(tpl) && item.Parent?.Container?.ParentItem?.StringTemplateId == KeymasterIds.CaseTpl)
        Add(__result, "keymaster.target", Target, () => UI.MoneyTarget.Ask(tpl));
      else if (item.GetItemComponent<KeyComponent>() != null)
      {
        var always = KeymasterApi.State.AlwaysBring;
        if (always.Contains(tpl)) Add(__result, "keymaster.stop", Stop, () => { always.Remove(tpl); KeymasterApi.SaveState(); });
        else Add(__result, "keymaster.bring", Bring, () => { always.Add(tpl); KeymasterApi.SaveState(); });
      }
    }

    /// <summary>A dynamic entry on the menu: obfuscated method_2 on 4.1, AddDynamicInteraction with an il2cpp Action on 5.0.</summary>
    static void Add(ContextInteractions<EItemInfoButton> menu, string id, string key, System.Action onClick)
    {
#if SPT50
      menu.AddDynamicInteraction(id, key, Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(onClick));
#else
      menu.method_2(id, key, onClick);
#endif
    }

    /// <summary>The case the menu inventory has equipped (menu or hideout, never a raid), not a spare in the stash.</summary>
    static bool IsMenuCase(Item item) =>
      (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance.LocationId == "hideout")
      && TarkovApplication.Exist(out var app) && Swapper.MenuInventory(app)?.Case?.Id == item.Id;
  }
}
