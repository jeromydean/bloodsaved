namespace BloodSaved.Parsing.Tests
{
  public class SaveContainerTests
  {
    [Fact]
    public void CryptIsItsOwnInverseAndLeavesItsInputAlone()
    {
      byte[] data = Enumerable.Range(0, 1000).Select(value => (byte)value).ToArray();
      byte[] original = [.. data];

      byte[] crypted = SaveSlot.Crypt(data);

      Assert.Equal(original, data);
      Assert.NotEqual(original, crypted);
      Assert.Equal(original, SaveSlot.Crypt(crypted));
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void ForcedEncryptionChangesTheEncodingButNotTheContent(string sha256Hex)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);

      RawSave encrypted = RawSave.Parse(SaveTestHelper.SaveToBytes(saveSlot, forceEncryption: true));
      byte[] plainBytes = SaveTestHelper.SaveToBytes(saveSlot, forceEncryption: false);
      RawSave plain = RawSave.Parse(plainBytes);

      Assert.True(encrypted.IsEncrypted);
      Assert.True(encrypted.HasValidChecksum);
      Assert.False(plain.IsEncrypted);
      Assert.True(plain.HasValidChecksum);
      Assert.Equal(encrypted.Header, plain.Header);
      Assert.Empty(SaveTestHelper.ChangedSections(encrypted, plain));

      //a save that was loaded unencrypted stays unencrypted
      Assert.Equal(plainBytes, SaveTestHelper.SaveToBytes(SaveTestHelper.LoadBytes(plainBytes)));
    }

    [Fact]
    public void SavingOverALongerFileLeavesNoOldBytesBehind()
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      string tempPath = Path.Combine(Path.GetTempPath(), $"bloodsaved-test-{Guid.NewGuid():N}.sav");
      try
      {
        File.WriteAllBytes(tempPath, new byte[5_000_000]);

        saveSlot.Save(tempPath);

        Assert.Equal(SaveTestHelper.SaveToBytes(saveSlot), File.ReadAllBytes(tempPath));
      }
      finally
      {
        File.Delete(tempPath);
      }
    }

    public static TheoryData<string, byte[]> UnknownSections => new()
    {
      { "struct", RawBytes.StructProperty("FutureSection", "FutureStruct", RawBytes.IntProperty("Value", 5)) },
      { "bool", RawBytes.BoolProperty("FutureSection", true) },
      { "name", RawBytes.NameProperty("FutureSection", "SomeName") },
      { "float", RawBytes.FloatProperty("FutureSection", 1.5f) },
      { "map", RawBytes.MapProperty("FutureSection", "NameProperty", "IntProperty", 1, RawBytes.String("Key"), RawBytes.Int32(3)) },
      { "array", RawBytes.ArrayProperty("FutureSection", "NameProperty", 1, RawBytes.String("Item")) },
    };

    [Theory]
    [MemberData(nameof(UnknownSections))]
    public void UnknownSectionKeepsItsBytesAndPosition(string kind, byte[] section)
    {
      RawSave original = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      int position = original.Sections.FindIndex(existing => existing.Name == "InventoryData");
      original.Sections.Insert(position, new RawProperty("FutureSection", kind, section, 0));

      SaveSlot saveSlot = SaveTestHelper.LoadBytes(original.ToFileBytes());
      saveSlot.Info.TotalCoins = 123;
      RawSave saved = SaveTestHelper.SaveToRaw(saveSlot);

      Assert.Equal("FutureSection", saved.Sections[position].Name);
      Assert.Equal(section, saved.Sections[position].Data);
      Assert.Equal(original.Sections.Select(existing => existing.Name), saved.Sections.Select(existing => existing.Name));
    }

    [Fact]
    public void MissingOptionalSectionsLoadAsNullAndStayMissing()
    {
      string[] optional =
      [
        "m_RoomInfo", "VisitedArea", "CompletedTutorials", "GameRecord",
        "EventListenerManager", "GraveManager", "QuestData", "ScenarioFlags",
      ];
      RawSave original = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      Assert.All(optional, name => Assert.NotNull(original.Find(name)));
      original.Sections.RemoveAll(section => optional.Contains(section.Name));

      SaveSlot saveSlot = SaveTestHelper.LoadBytes(original.ToFileBytes());

      Assert.Null(saveSlot.m_RoomInfo);
      Assert.Null(saveSlot.VisitedArea);
      Assert.Null(saveSlot.CompletedTutorials);
      Assert.Null(saveSlot.GameRecord);
      Assert.Null(saveSlot.EventListenerManager);
      Assert.Null(saveSlot.GraveManager);
      Assert.Null(saveSlot.QuestData);
      Assert.Null(saveSlot.ScenarioFlags);
      Assert.Equal(
        original.Sections.Select(section => section.Name),
        SaveTestHelper.SaveToRaw(saveSlot).Sections.Select(section => section.Name));
    }

    [Fact]
    public void AddedSectionsAreWrittenInGameOrder()
    {
      string[] created = ["m_RoomInfo", "VisitedArea", "EventListenerManager", "GraveManager", "QuestData", "ScenarioFlags"];
      RawSave original = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      string[] expectedOrder = original.Sections.Select(section => section.Name).ToArray();
      original.Sections.RemoveAll(section => created.Contains(section.Name));

      SaveSlot saveSlot = SaveTestHelper.LoadBytes(original.ToFileBytes());
      saveSlot.SetMapFullyDiscovered();
      saveSlot.CompleteAllQuests();

      Assert.Equal(expectedOrder, SaveTestHelper.SaveToRaw(saveSlot).Sections.Select(section => section.Name));
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.All), MemberType = typeof(StoryFixtures))]
    public void SectionsInRealSavesFollowTheOrderOfTheSectionsEnum(string sha256Hex)
    {
      int[] order = RawSave.Load(sha256Hex).Sections
        .Where(section => Enum.IsDefined(typeof(Enums.Sections), section.Name))
        .Select(section => (int)Enum.Parse<Enums.Sections>(section.Name))
        .ToArray();

      Assert.Equal(order.Order(), order);
    }

    [Fact]
    public void FileWithUnknownHeaderIsRejected()
    {
      byte[] data = new byte[100];

      Assert.Throws<InvalidDataException>(() => SaveTestHelper.LoadBytes(data));
    }

    [Fact]
    public void ExtraDataAtTheEndIsRejected()
    {
      byte[] data = [.. RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths).ToFileBytes(), 0];

      Assert.Throws<InvalidDataException>(() => SaveTestHelper.LoadBytes(data));
    }

    [Fact]
    public void UnknownSectionTypeIsRejected()
    {
      RawSave save = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      save.Sections.Add(new RawProperty("Future", "MysteryProperty", RawBytes.UnknownProperty("Future"), 0));

      InvalidDataException exception = Assert.Throws<InvalidDataException>(() => SaveTestHelper.LoadBytes(save.ToFileBytes()));

      Assert.Contains("MysteryProperty", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0a4462009c3cefef69ddfbce251cf9047515d3ea42ddbaa5aa1b33c089eee055")]
    [InlineData("957072e44e18486650b104d0adf1c98f2a885e7a6ad2b080c0922875fc3e395a")]
    [InlineData("d7641d00257edb2c52fe97eb4da7fdeda7f7d09ca244ce2666bf242c9f18b039")]
    public void SystemSaveIsRejected(string sha256Hex)
    {
      Assert.Throws<InvalidDataException>(() => SaveSlot.Load(TestSavePaths.System(sha256Hex)));
    }
  }
}