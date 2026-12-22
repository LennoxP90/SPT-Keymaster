using System.Text.Json;
using Keymaster.Shared;
using Xunit;

/// <summary>The shipped db/keys-seed.json itself.</summary>
public class SeedFileTests
{
  static readonly KeysFile Seed = JsonSerializer.Deserialize<KeysFile>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "keys-seed.json")), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

  static readonly HashSet<string> All = Seed.Entries.Values.SelectMany(e => e.Keys).Concat(Seed.Homes.Values.SelectMany(k => k)).ToHashSet();

  // Issue 1: sanatorium rooms 216 and 207 and the two village safes sat under Other, because no door on Shoreline uses them.
  [Theory]
  [InlineData("5a0ee76686f7743698200d5c")]
  [InlineData("5a0ec70e86f7742c0b518fba")]
  [InlineData("5a0f075686f7745bcc42ee12")]
  [InlineData("5a0f006986f7741ffd2fe484")]
  public void ShorelineKeysWithoutADoor_SitUnderShoreline_AndAreNotLoaded(string tpl)
  {
    // A learned list replaces the seed's, so the home must hold after a raid too.
    var learned = new KeysFile { Entries = { ["shoreline"] = Seed.Entries["shoreline"] } };
    var input = new KeyTableInput { Seed = Seed, Learned = learned, KnownTpls = All };
    var table = KeyTable.Build(input);
    var groups = MapTitle.Named(VaultGrouping.Group(new[] { tpl, Seed.Entries["shoreline"].Keys.Last() }, table, KeyTable.Homes(input)), id => id == "shoreline" ? "Shoreline" : null);
    Assert.Equal("Shoreline", Assert.Single(groups).Title);
    Assert.DoesNotContain(tpl, table["shoreline"]);
  }

  [Fact]
  public void HomesNameSeededMaps_AndOnlyKeysNoDoorUses()
  {
    var doors = Seed.Entries.Values.SelectMany(e => e.Keys).ToHashSet();
    Assert.All(Seed.Homes.Keys, map => Assert.Contains(map, Seed.Entries.Keys));
    var homeless = Seed.Homes.Values.SelectMany(k => k).ToList();
    Assert.DoesNotContain(homeless, doors.Contains);
    Assert.Equal(homeless.Count, homeless.Distinct().Count());
  }

  [Fact]
  public void ADoorKeyKeepsItsMapOverTheHomesList()
  {
    var input = new KeyTableInput
    {
      Seed = new KeysFile { Homes = { ["shoreline"] = new List<string> { "k" } } },
      Learned = new KeysFile { Entries = { ["woods"] = new KeysEntry { Keys = new List<string> { "k" } } } },
      KnownTpls = new HashSet<string> { "k" },
    };
    Assert.Equal("woods", KeyTable.Homes(input)["k"]);
  }
}
