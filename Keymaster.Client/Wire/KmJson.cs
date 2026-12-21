namespace Keymaster.Client.Wire
{
  /// <summary>The client's serialiser: Newtonsoft on 4.1, where the game ships it; System.Text.Json on 5.0, which has none.</summary>
  internal static class KmJson
  {
#if SPT50
    public static T Read<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json);
    public static string Write<T>(T value) => System.Text.Json.JsonSerializer.Serialize(value);
#else
    public static T Read<T>(string json) => Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);
    public static string Write<T>(T value) => Newtonsoft.Json.JsonConvert.SerializeObject(value);
#endif
  }
}
