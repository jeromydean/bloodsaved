namespace BloodSaved.Parsing.Tests
{
  internal static class SaveTestHelper
  {
    public static SaveSlot LoadStory(string sha256Hex)
    {
      return SaveSlot.Load(TestSavePaths.Story(sha256Hex));
    }

    public static SaveSlot LoadBytes(byte[] fileBytes)
    {
      string tempPath = Path.Combine(Path.GetTempPath(), $"bloodsaved-test-{Guid.NewGuid():N}.sav");
      try
      {
        File.WriteAllBytes(tempPath, fileBytes);
        return SaveSlot.Load(tempPath);
      }
      finally
      {
        File.Delete(tempPath);
      }
    }

    public static byte[] SaveToBytes(SaveSlot saveSlot, bool? forceEncryption = null)
    {
      using MemoryStream stream = new();
      saveSlot.Save(stream, forceEncryption);
      return stream.ToArray();
    }

    public static SaveSlot Reload(SaveSlot saveSlot)
    {
      return LoadBytes(SaveToBytes(saveSlot));
    }

    public static RawSave SaveToRaw(SaveSlot saveSlot)
    {
      return RawSave.Parse(SaveToBytes(saveSlot));
    }

    /// <summary>Names of the sections that were added, removed or changed between two saves.</summary>
    public static string[] ChangedSections(RawSave before, RawSave after)
    {
      return before.Sections.Select(section => section.Name)
        .Union(after.Sections.Select(section => section.Name), StringComparer.Ordinal)
        .Where(name => !(before.Find(name)?.Data ?? []).AsSpan().SequenceEqual(after.Find(name)?.Data ?? []))
        .Order(StringComparer.Ordinal)
        .ToArray();
    }
  }
}