namespace BloodSaved.Parsing.Tests
{
  internal static class StoryFixtures
  {
    /// <summary>Hash of every story fixture, including ones without a constant in <see cref="TestSavePaths"/>.</summary>
    public static IEnumerable<object[]> All
    {
      get
      {
        string directory = Path.GetDirectoryName(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths))!;
        return Directory.EnumerateFiles(directory, "*.sav")
          .Select(path => Path.GetFileNameWithoutExtension(path))
          .OrderBy(hash => hash, StringComparer.Ordinal)
          .Select(hash => new object[] { hash });
      }
    }

    /// <summary>A new game (several sections missing), an early save, two late saves, and two played as Bloodless.</summary>
    public static IEnumerable<object[]> Representative =>
    [
      [TestSavePaths.StorySaves.StartOfNormalMiriamGame],
      [TestSavePaths.StorySaves.AfterArvantvilleWarpRoomEntry],
      [TestSavePaths.StorySaves.DenOfBehemoths],
      [TestSavePaths.StorySaves.NativeAllQuestsComplete],
      [TestSavePaths.StorySaves.StartOfNormalBloodlessGame],
      [TestSavePaths.StorySaves.BloodlessWithAbilities],
    ];
  }
}