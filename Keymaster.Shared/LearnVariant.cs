using System;

namespace Keymaster.Shared
{
  /// <summary>Which variant a learn is filed under. A variant counts only for the map it was chosen for: a choice left over
  /// from another map, or none yet on a map Classic Maps manages, must not turn into a bare or wrong entry key.</summary>
  public static class LearnVariant
  {
    /// <param name="variant">Classic Maps' current variant, null when not decided.</param>
    /// <param name="managed">Classic Maps manages this raid's location.</param>
    /// <param name="choiceLocation">The location the choice was made for.</param>
    /// <param name="covers">Classic Maps says the choice's map covers this raid's location (Factory day and night are one map).</param>
    public static bool TryChoose(string location, string? variant, bool managed, string? choiceLocation, bool covers, out string? use, out string reason)
    {
      use = null;
      if (!managed) { reason = "map not managed by Classic Maps"; return true; }
      if (string.IsNullOrEmpty(variant)) { reason = "choice not decided yet"; return false; }
      var forThisMap = covers || string.Equals(choiceLocation, location, StringComparison.OrdinalIgnoreCase);
      if (!forThisMap) { reason = $"choice '{variant}' was made for '{choiceLocation}', not '{location}'"; return false; }
      use = variant;
      reason = "choice made for this map";
      return true;
    }
  }
}
