using System.Reflection;
using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing.Tests
{
  public class GameRecordPreservationTests
  {
    public static TheoryData<string, string> Counters => new()
    {
      { nameof(GameRecord.TotalSalesGold), "m_TotalSalesGold" },
      { nameof(GameRecord.BorrowBooksCount), "m_BorrowBooksCount" },
      { nameof(GameRecord.CookedDishesType), "m_CookedDishesType" },
      { nameof(GameRecord.AlchemyCraftCount), "m_AlchemyCraftCount" },
      { nameof(GameRecord.AlchemyDismantleCount), "m_AlchemyDismantleCount" },
      { nameof(GameRecord.QuestClearCount), "m_QuestClearCount" },
      { nameof(GameRecord.OpenTreasureBoxCount), "m_OpenTreasureBoxCount" },
      { nameof(GameRecord.DestroyedCandleCount), "m_DestroyedCandleCount" },
      { nameof(GameRecord.TotalHairStyleChange), "m_TotalHairStyleChange" },
      { nameof(GameRecord.TotalODChairAction), "m_TotalODChairAction" },
      { nameof(GameRecord.TotalListenFairySong), "m_TotalListenFairySong" },
      { nameof(GameRecord.TotalBrokenWall), "m_TotalBrokenWall" },
      { nameof(GameRecord.TotalRoomInCount), "m_TotalRoomInCount" },
      { nameof(GameRecord.TotalKillCount), "m_TotalKillCount" },
    };

    [Theory]
    [MemberData(nameof(Counters))]
    public void CounterIsWrittenToItsOwnPropertyOnly(string counter, string saveName)
    {
      PropertyInfo property = typeof(GameRecord).GetProperty(counter)!;
      foreach (object[] fixture in StoryFixtures.Representative)
      {
        SaveSlot saveSlot = SaveTestHelper.LoadStory((string)fixture[0]);
        List<RawProperty> before = RawSave.ParsePropertyList(saveSlot.GameRecord!.Serialize());

        property.SetValue(saveSlot.GameRecord, 54321);
        byte[] serialized = saveSlot.GameRecord.Serialize();

        List<RawProperty> after = RawSave.ParsePropertyList(serialized);
        Assert.Equal(RawBytes.IntProperty(saveName, 54321), after.Single(other => other.Name == saveName).Data);
        Assert.Equal(
          before.Where(other => other.Name != saveName).Select(other => Convert.ToHexString(other.Data)),
          after.Where(other => other.Name != saveName).Select(other => Convert.ToHexString(other.Data)));
        Assert.Equal(54321, property.GetValue(GameRecord.Deserialize(new SaveSection { Data = serialized })));
      }
    }

    [Fact]
    public void UnknownPropertiesKeepTheirBytesAndOrder()
    {
      byte[][] unknown =
      [
        RawBytes.IntProperty("FutureInt", 1),
        RawBytes.FloatProperty("FutureFloat", 2.5f),
        RawBytes.BoolProperty("FutureBool", true),
        RawBytes.NameProperty("FutureName", "Name"),
        RawBytes.ArrayProperty("FutureArray", "NameProperty", 1, RawBytes.String("Item")),
        RawBytes.MapProperty("FutureMap", "NameProperty", "IntProperty", 1, RawBytes.String("Key"), RawBytes.Int32(3)),
        RawBytes.StructProperty("FutureStruct", "SomeStruct", RawBytes.IntProperty("Inner", 9)),
      ];
      GameRecord gameRecord = GameRecord.Deserialize(new SaveSection
      {
        Data = RawBytes.PropertyListSection(
          "GameRecord",
          [
            RawBytes.StructProperty("PCInfo", "PBPCRecord", [RawBytes.FloatProperty("m_TotalMoveDistance", 10f), .. unknown]),
            .. unknown,
            RawBytes.IntProperty("m_TotalKillCount", 5),
          ]),
      });

      gameRecord.TotalKillCount = 6;
      gameRecord.PcInfo.TotalMoveDistance = 20f;

      Assert.Equal(
        RawBytes.PropertyListSection(
          "GameRecord",
          [
            RawBytes.StructProperty("PCInfo", "PBPCRecord", [RawBytes.FloatProperty("m_TotalMoveDistance", 20f), .. unknown]),
            .. unknown,
            RawBytes.IntProperty("m_TotalKillCount", 6),
          ]),
        gameRecord.Serialize());
    }

    [Theory]
    [InlineData("m_TotalRoomIn")]
    [InlineData("m_TotalItem")]
    [InlineData("m_TotalDropCount")]
    public void MapsWithUnexpectedValueTypesKeepTheirBytes(string mapName)
    {
      byte[] section = RawBytes.PropertyListSection(
        "GameRecord",
        RawBytes.MapProperty(mapName, "NameProperty", "FloatProperty", 1, RawBytes.String("Key"), BitConverter.GetBytes(1.5f)));

      Assert.Equal(section, GameRecord.Deserialize(new SaveSection { Data = section }).Serialize());
    }
  }
}