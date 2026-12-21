using Keymaster.Shared;
using Xunit;

public class LearnVariantTests
{
  static (bool ok, string? use, string why) Run(string loc, string? variant, bool managed, string? choiceLoc, bool covers)
  { var ok = LearnVariant.TryChoose(loc, variant, managed, choiceLoc, covers, out var use, out var why); return (ok, use, why); }

  [Fact] public void Unmanaged_LearnsBare_EvenWithStaleChoice() { var r = Run("shoreline", "classic", false, "bigmap", false); Assert.True(r.ok); Assert.Null(r.use); }
  [Fact] public void Managed_NotDecided_Skips() => Assert.False(Run("bigmap", null, true, null, false).ok);
  [Fact] public void Managed_EmptyVariant_Skips() => Assert.False(Run("bigmap", "", true, "bigmap", true).ok);
  [Fact] public void Managed_ChoiceForOtherMap_Skips() => Assert.False(Run("factory4_day", "classic", true, "bigmap", false).ok);
  [Fact] public void Managed_SameLocation_UsesVariant() { var r = Run("bigmap", "classic", true, "bigmap", false); Assert.True(r.ok); Assert.Equal("classic", r.use); }
  [Fact] public void Managed_CoveredLocation_UsesVariant() { var r = Run("factory4_night", "halloween", true, "factory4_day", true); Assert.True(r.ok); Assert.Equal("halloween", r.use); }
  [Fact] public void Managed_Original_GivesBareKey() { var r = Run("bigmap", "original", true, "bigmap", true); Assert.True(r.ok); Assert.Equal("bigmap", KeyTable.EntryKey("bigmap", r.use)); }
  [Fact] public void LocationMatchIgnoresCase() => Assert.True(Run("BigMap", "classic", true, "bigmap", false).ok);

  [Theory]
  [InlineData("bigmap", "classic", "bigmap@classic")]
  [InlineData("factory4_day", "halloween", "factory4_day@halloween")]
  [InlineData("factory4_night", "classic", "factory4_night@classic")]
  public void KeysMatchTheDesign(string loc, string variant, string key) => Assert.Equal(key, KeyTable.EntryKey(loc, Run(loc, variant, true, loc, true).use));
}
