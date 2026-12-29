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
    public void UnknownPropertyTypeIsRejected(string sectionName)
    {
      byte[] section = RawBytes.PropertyListSection(sectionName, RawBytes.UnknownProperty("Future"));

      AssertRejected(sectionName, section, "MysteryProperty");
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