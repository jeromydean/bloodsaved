using System.Text;

namespace BloodSaved.Parsing.Tests
{
  public class StatusDataTests
  {
    [Fact]
    public void AdditionalMaxValuesAreReadFromSave()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));

      Assert.Equal(500f, saveSlot.StatusData.AdditionalMaxHP);
      Assert.Equal(180f, saveSlot.StatusData.AdditionalMaxMP);
      Assert.Equal(85, saveSlot.StatusData.AdditionalMaxBullet);
    }

    [Theory]
    [InlineData(TestSavePaths.StorySaves.DenOfBehemoths)]
    [InlineData(TestSavePaths.StorySaves.AfterArvantvilleWarpRoomEntry)]
    [InlineData(TestSavePaths.StorySaves.StartOfNormalMiriamGame)]
    [InlineData("7406d05dcf770465515735cdc7ac4c531c7ae477b3b3f9cd7fcd2da9f17509f7")]
    public void AdditionalMaxValuesPersistThroughSave(string sha256Hex)
    {
      SaveSlot original = SaveSlot.Load(TestSavePaths.Story(sha256Hex));
      SaveSlot edited = SaveSlot.Load(TestSavePaths.Story(sha256Hex));
      edited.StatusData.AdditionalMaxHP = 1000f;
      edited.StatusData.AdditionalMaxMP = 1000f;
      edited.StatusData.AdditionalMaxBullet = 1000;

      SaveSlot reloaded = SaveAndReload(edited);

      Assert.Equal(1000f, reloaded.StatusData.AdditionalMaxHP);
      Assert.Equal(1000f, reloaded.StatusData.AdditionalMaxMP);
      Assert.Equal(1000, reloaded.StatusData.AdditionalMaxBullet);
      Assert.Equal(original.StatusData.TotalExperience, reloaded.StatusData.TotalExperience);
      Assert.Equal(original.StatusData.FamiliarTotalExperience, reloaded.StatusData.FamiliarTotalExperience);
      Assert.Equal(original.Info.TotalCoins, reloaded.Info.TotalCoins);
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void ExperiencePersistsThroughSave(string sha256Hex)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);
      saveSlot.StatusData.TotalExperience = 777;
      saveSlot.StatusData.FamiliarTotalExperience[Enums.ItemId.FamiliaCarabos] = 888;

      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      Assert.Equal(777, reloaded.StatusData.TotalExperience);
      Assert.Equal(saveSlot.StatusData.FamiliarTotalExperience, reloaded.StatusData.FamiliarTotalExperience);
      Assert.Equal(saveSlot.StatusData.AdditionalMaxHP, reloaded.StatusData.AdditionalMaxHP);
    }

    [Fact]
    public void AddingMissingAdditionalMaxValuesMatchesGameLayout()
    {
      //a real save that has all three properties, so the game wrote them in its own order
      SaveSlot withValues = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));
      byte[] expected = withValues.StatusData.Serialize();
      //the three properties are next to each other, followed by InitializedExtraMode
      byte[] stripped = RemoveProperties(expected, "AdditionalMaxHP", "InitializedExtraMode");

      Sections.StatusData statusData = Sections.StatusData.Deserialize(new Models.SaveSection { Data = stripped });
      Assert.Equal(0f, statusData.AdditionalMaxHP);
      Assert.Equal(0f, statusData.AdditionalMaxMP);
      Assert.Equal(0, statusData.AdditionalMaxBullet);
      Assert.Equal(stripped, statusData.Serialize());

      statusData.AdditionalMaxBullet = 85;
      statusData.AdditionalMaxMP = 180f;
      statusData.AdditionalMaxHP = 500f;

      Assert.Equal(expected, statusData.Serialize());
    }

    [Fact]
    public void AddingMissingExperienceMatchesGameLayout()
    {
      //a Bloodless save has no such property until the character earns experience
      SaveSlot withValue = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));
      byte[] expected = withValue.StatusData.Serialize();
      byte[] stripped = RemoveProperties(expected, "TotalExperience", "FamiliarTotalExperience");

      Sections.StatusData statusData = Sections.StatusData.Deserialize(new Models.SaveSection { Data = stripped });
      Assert.Equal(0, statusData.TotalExperience);
      Assert.Equal(stripped, statusData.Serialize());

      statusData.TotalExperience = withValue.StatusData.TotalExperience;

      Assert.Equal(expected, statusData.Serialize());
    }

    [Fact]
    public void UneditedStatusDataStaysByteIdenticalInEveryStoryFixture()
    {
      string storySaveDirectory = Path.GetDirectoryName(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths))!;
      foreach (string path in Directory.EnumerateFiles(storySaveDirectory, "*.sav"))
      {
        SaveSlot saveSlot = SaveSlot.Load(path);
        byte[] serialized = saveSlot.StatusData.Serialize();

        Assert.True(ReadPlainBytes(path).AsSpan().IndexOf(serialized) >= 0, $"StatusData changed in {Path.GetFileName(path)}.");
      }
    }

    private static byte[] ReadPlainBytes(string path)
    {
      byte[] data = File.ReadAllBytes(path);
      return data.AsSpan(0, 4).SequenceEqual("GVAS"u8) ? data : SaveSlot.Crypt(data);
    }

    /// <summary>Removes the properties from <paramref name="first"/> up to, but not including, <paramref name="next"/>.</summary>
    private static byte[] RemoveProperties(byte[] section, string first, string next)
    {
      int start = section.AsSpan().IndexOf(Encoding.UTF8.GetBytes($"{first}\0")) - 4;
      int end = section.AsSpan().IndexOf(Encoding.UTF8.GetBytes($"{next}\0")) - 4;
      byte[] stripped = [.. section[..start], .. section[end..]];

      //header: name, type, length (int32), 4 null bytes, element type, 1 null byte, count (int32)
      int lengthOffset = 4 + "StatusData\0".Length + 4 + "ArrayProperty\0".Length;
      int countOffset = lengthOffset + 8 + 4 + "ByteProperty\0".Length + 1;
      int removed = end - start;
      BitConverter.GetBytes(BitConverter.ToInt32(section, lengthOffset) - removed).CopyTo(stripped, lengthOffset);
      BitConverter.GetBytes(BitConverter.ToInt32(section, countOffset) - removed).CopyTo(stripped, countOffset);
      return stripped;
    }

    private static SaveSlot SaveAndReload(SaveSlot saveSlot)
    {
      string tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
      try
      {
        saveSlot.Save(tempPath);
        return SaveSlot.Load(tempPath);
      }
      finally
      {
        File.Delete(tempPath);
      }
    }
  }
}