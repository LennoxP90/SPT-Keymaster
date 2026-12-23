using System.Reflection;
using EFT.InventoryLogic;
using EFT.Settings.Game;
using EFT.UI;
using HarmonyLib;

namespace Keymaster.Client.UI
{
  /// <summary>The case and the vault open in the game's own container window, with the Keymaster panel as its content.</summary>
  public class WindowShowPatch : ModulePatch
  {
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridWindow), nameof(GridWindow.Show),
      new[] { typeof(CompoundItem), typeof(ItemContext), typeof(ItemController), typeof(ItemUiContext), typeof(GameSettingsGroup.EPriorityWindowMode) });

#if SPT50
    // 48982 inlines ShowGrids into Show and ShowContents; WindowGridsPatch.Hosting stops the grids view while either runs.
    [PatchPrefix]
    static void Prefix(CompoundItem compoundItem) => WindowGridsPatch.Hosting = KeymasterPanel.Hosts(compoundItem);

    [PatchFinalizer]
    static void Finalizer() => WindowGridsPatch.Hosting = false;

#endif
    [PatchPostfix]
    static void Postfix(GridWindow __instance, CompoundItem compoundItem, ItemContext itemContext, ItemController itemController, ItemUiContext itemUiContext)
    {
      if (KeymasterPanel.Hosts(compoundItem)) KeymasterPanel.Attach(__instance, compoundItem, itemContext, itemController, itemUiContext);
    }
  }

  /// <summary>The panel's item views go back to the pool as the window closes, before it is destroyed, as the stock grids' do.</summary>
  public class WindowClosePatch : ModulePatch
  {
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridWindow), nameof(GridWindow.Close));

    [PatchPrefix]
    static void Prefix(GridWindow __instance)
    {
      var panel = __instance.GetComponentInChildren<KeymasterPanel>(true);
      if (panel != null) panel.Release(true);
    }
  }

#if SPT50
  /// <summary>5.0: 48982 inlines ShowGrids into Show and ShowContents, and ShowContents into Show, so neither has a patchable body
  /// of its own. Show's prefix raises Hosting; the grids views' own Show (GridsViewShowPatch) stops while it is up.</summary>
  public static class WindowGridsPatch
  {
    internal static bool Hosting;
  }

  /// <summary>5.0: the grids view a window shows, skipped while a hosting window's Show runs.</summary>
  public class GridsViewShowPatch : ModulePatch
  {
    readonly System.Type _view;
    public GridsViewShowPatch(System.Type view) => _view = view;

    protected override MethodBase GetTargetMethod() => AccessTools.Method(_view, "Show",
      new[] { typeof(CompoundItem), typeof(ItemContext), typeof(ItemController), typeof(FilterPanel), typeof(ItemUiContext), typeof(bool) });

    [PatchPrefix]
    static bool Prefix() => !WindowGridsPatch.Hosting;
  }
#else
  /// <summary>The window never builds its stock grid views for the case or the vault: 2000-cell hidden grids the panel replaces.</summary>
  public class WindowGridsPatch : ModulePatch
  {
    static readonly AccessTools.FieldRef<GridWindow, CompoundItem> Item = AccessTools.FieldRefAccess<GridWindow, CompoundItem>("_item");

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridWindow), nameof(GridWindow.ShowGrids));

    [PatchPrefix]
    static bool Prefix(GridWindow __instance) => !KeymasterPanel.Hosts(Item(__instance));
  }
#endif
}
