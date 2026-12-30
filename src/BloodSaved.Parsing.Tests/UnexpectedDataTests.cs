using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing.Tests
{
  /// <summary>Data the parser doesn't expect must stop the load instead of being guessed at.</summary>
  public class UnexpectedDataTests
  {
    public static TheoryData<string> ArraySections =>
      ["InventoryData", "ShardPossession", "VisitedArea", "m_RoomInfo", "EventListenerManager", "GraveManager", "QuestData", "ScenarioFlags"];

    [Theory]
    [MemberData(nameof(ArraySections))]
    public void WrongElementTypeIsRejected(string sectionName)
    {
      byte[] section = RawBytes.ArrayProperty(sectionName, "DoubleProperty", 0);

      AssertRejected(sectionName, section, "DoubleProperty");
    }

    [Theory]
    [InlineData("QuestData", "Done")]
    [InlineData("QuestData", "Accepted")]
    [InlineData("GraveManager", "Graves")]
    [InlineData("EventListenerManager", "m_flagArray")]
    [InlineData("EventListenerManager", "m_intArray")]
    public void WrongInnerElementTypeIsRejected(string sectionName, string propertyName)
    {
      byte[] section = RawBytes.PropertyListSection(sectionName, RawBytes.ArrayProperty(propertyName, "DoubleProperty", 0));

      AssertRejected(sectionName, section, "DoubleProperty");
    }

    [Theory]
    [InlineData("QuestData")]
    [InlineData("GraveManager")]
    [InlineData("EventListenerManager")]
    [InlineData("StatusData")]
    [InlineData("GameRecord")]
    public void UnknownPropertyTypeIsRejected(string sectionName)
    {
      byte[] section = RawBytes.PropertyListSection(sectionName, RawBytes.UnknownProperty("Future"));

      AssertRejected(sectionName, section, $"Property 'Future' in {sectionName} has type 'MysteryProperty', expected one of: ");
    }

    [Fact]
    public void UnknownPropertyTypeInAStructIsRejected()
    {
      byte[] info = RawBytes.StructProperty("Info", "PBSaveGameDataInfo", RawBytes.UnknownProperty("Future"));
      byte[] gameRecord = RawBytes.PropertyListSection("GameRecord", RawBytes.StructProperty("PCInfo", "PBPCRecord", RawBytes.UnknownProperty("Future")));

      AssertRejected("Info", info, "Property 'Future' in Info has type 'MysteryProperty'");
      AssertRejected("GameRecord", gameRecord, "Property 'Future' in PCInfo has type 'MysteryProperty'");
    }

    [Fact]
    public void UnexpectedIntPropertyBytesAreRejected()
    {
      byte[] property = RawBytes.IntProperty("HitPoint", 7);
      property[^13] = 8;//the length, which is always 4 for an int

      AssertRejected("StatusData", RawBytes.PropertyListSection("StatusData", property), "int property 'HitPoint'");
    }

    [Theory]
    [InlineData("EPBGameLevel")]
    [InlineData("EPBGameModeType")]
    public void UnknownInfoEnumValueIsRejected(string enumName)
    {
      byte[] value = [.. RawBytes.String(enumName), 0, .. RawBytes.String($"{enumName}::Future")];

      AssertRejected("Info", RawBytes.StructProperty("Info", "PBSaveGameDataInfo", value), $"read '{enumName}::Future'");
    }

    [Fact]
    public void ErrorSaysWhereTheDataIsInTheFile()
    {
      RawSave save = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      byte[] unknownProperty = RawBytes.UnknownProperty("Future");
      save.Replace("StatusData", RawBytes.PropertyListSection("StatusData", RawBytes.IntProperty("HitPoint", 7), unknownProperty));
      byte[] fileBytes = save.ToFileBytes();
      int expectedOffset = fileBytes.AsSpan().IndexOf(unknownProperty);

      InvalidDataException exception = Assert.Throws<InvalidDataException>(() => SaveTestHelper.LoadBytes(fileBytes));

      Assert.EndsWith($"File offset: 0x{expectedOffset:X}.", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownItemErrorSaysWhereTheItemIs()
    {
      byte[] item = RawBytes.String("NotARealItem");
      byte[] section = RawBytes.PropertyListSection("StatusData", RawBytes.MapProperty("FamiliarTotalExperience", "NameProperty", "IntProperty", 1, item, RawBytes.Int32(5)));

      AssertRejected("StatusData", section, $"'NotARealItem'. File offset: 0x{section.AsSpan().IndexOf(item):X}.");
    }

    [Theory]
    [InlineData("Info")]
    [InlineData("m_Traverse")]
    [InlineData("StatusData")]
    [InlineData("InventoryData")]
    [InlineData("ShardPossession")]
    public void MissingRequiredSectionIsNamed(string sectionName)
    {
      RawSave save = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      save.Sections.Remove(save.Get(sectionName));

      InvalidDataException exception = Assert.Throws<InvalidDataException>(() => SaveTestHelper.LoadBytes(save.ToFileBytes()));

      Assert.Contains($"'{sectionName}'", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("InventoryData")]
    [InlineData("ShardPossession")]
    [InlineData("StatusData")]
    [InlineData("GameRecord")]
    [InlineData("CompletedTutorials")]
    [InlineData("Info")]
    [InlineData("m_Traverse")]
    [InlineData("m_RoomInfo")]
    [InlineData("VisitedArea")]
    public void ExtraBytesAfterASectionAreRejected(string sectionName)
    {
      byte[] section = [.. RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths).Get(sectionName).Data, 0];

      Assert.Throws<InvalidDataException>(() => Deserialize(sectionName, section));
    }

    [Fact]
    public void TraverseDataOfAnotherSizeIsRejected()
    {
      AssertRejected("m_Traverse", RawBytes.ArrayProperty("m_Traverse", "ByteProperty", 10, new byte[10]), "20000");
    }

    [Fact]
    public void RoomInfoWithAnotherStructIsRejected()
    {
      byte[] section = RawBytes.ArrayProperty("m_RoomInfo", "StructProperty", 0, RawBytes.StructProperty("m_RoomInfo", "OtherStruct"));

      AssertRejected("m_RoomInfo", section, "OtherStruct");
    }

    [Fact]
    public void TechniqueArrayOfAnotherSizeIsRejected()
    {
      byte[] section = RawBytes.PropertyListSection(
        "GameRecord",
        RawBytes.StructProperty("PCInfo", "PBPCRecord", RawBytes.ArrayProperty("m_ArtsUseNum", "IntProperty", 2, new byte[8])));

      AssertRejected("GameRecord", section, "48");
    }

    [Fact]
    public void ItemInTheWrongInventorySetIsRejected()
    {
      //129 empty equipment slots, then one potion in the weapon set
      byte[] content =
      [
        .. Enumerable.Repeat(RawBytes.String("None"), 129).SelectMany(slot => slot),
        .. RawBytes.Int32(1),
        .. RawBytes.String("Ether"),
        .. new byte[24],
      ];
      byte[] section = RawBytes.ArrayProperty("InventoryData", "ByteProperty", content.Length, content);

      AssertRejected("InventoryData", section, "Potion");
    }

    private static void AssertRejected(string sectionName, byte[] section, string expectedInMessage)
    {
      InvalidDataException exception = Assert.Throws<InvalidDataException>(() => Deserialize(sectionName, section));
      Assert.Contains(expectedInMessage, exception.Message, StringComparison.Ordinal);
    }

    private static object Deserialize(string sectionName, byte[] data)
    {
      SaveSection section = new() { Name = sectionName, Data = data };
      return sectionName switch
      {
        "Info" => Info.Deserialize(section),
        "StatusData" => StatusData.Deserialize(section),
        "InventoryData" => InventoryData.Deserialize(section),
        "ShardPossession" => ShardPossession.Deserialize(section),
        "CompletedTutorials" => CompletedTutorials.Deserialize(section),
        "GameRecord" => GameRecord.Deserialize(section),
        "m_Traverse" => m_Traverse.Deserialize(section),
        "m_RoomInfo" => m_RoomInfo.Deserialize(section),
        "VisitedArea" => VisitedArea.Deserialize(section),
        "EventListenerManager" => EventListenerManager.Deserialize(section),
        "GraveManager" => GraveManager.Deserialize(section),
        "QuestData" => QuestData.Deserialize(section),
        "ScenarioFlags" => ScenarioFlags.Deserialize(section),
        _ => throw new ArgumentOutOfRangeException(nameof(sectionName)),
      };
    }
  }
}