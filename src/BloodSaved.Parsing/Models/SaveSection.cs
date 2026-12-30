namespace BloodSaved.Parsing.Models
{
  public class SaveSection
  {
    public bool IsLegacyVersion { get; set;  }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public long StartOffset { get; set; }
    public long EndOffset { get; set; }
    /// <summary>
    /// Unset for a property the editor adds. Not defaulted to an empty array, so that writing it by mistake throws
    /// instead of leaving the property out of the save.
    /// </summary>
    public byte[] Data { get; set; } = null!;
  }
}