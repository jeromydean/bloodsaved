using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Tests
{
  /// <summary>Each edit may change only the sections it is about. Every other section must stay byte-identical.</summary>
  public class EditIsolationTests
  {
    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void EditingCoinsChangesOnlyInfo(string sha256Hex)
    {
      AssertChangesOnly(sha256Hex, saveSlot => saveSlot.Info.TotalCoins += 12345, "Info");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void EditingFamiliarExperienceChangesOnlyStatusData(string sha256Hex)
    {
      AssertChangesOnly(sha256Hex, saveSlot => saveSlot.StatusData.FamiliarTotalExperience[ItemId.FamiliaCarabos] = 4321, "StatusData");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void EditingAnItemChangesOnlyInventoryData(string sha256Hex)
    {
      AssertChangesOnly(
        sha256Hex,
        saveSlot => saveSlot.AddOrUpdateInventory(new InventoryItem { ItemId = ItemId.Ether, Quantity = 77 }),
        "InventoryData");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void EditingAShardChangesOnlyInventoryDataAndShardPossession(string sha256Hex)
    {
      AssertChangesOnly(
        sha256Hex,
        saveSlot => saveSlot.AddOrUpdateInventory(new Shard { ItemId = ItemId.FamiliaCarabos, Quantity = 7, Rank = 3 }),
        "InventoryData",
        "ShardPossession");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void EditingOneMapRoomChangesOnlyTraverse(string sha256Hex)
    {
      AssertChangesOnly(
        sha256Hex,
        saveSlot =>
        {
          MapRoom room = saveSlot.GetMapRooms()[0];
          saveSlot.SetMapRoomDiscovered(room.Index, !room.IsDiscovered);
        },
        "m_Traverse");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void EditingATechniqueChangesOnlyGameRecord(string sha256Hex)
    {
      AssertChangesOnly(sha256Hex, saveSlot => saveSlot.GameRecord!.SetArtsUseCount(ArtsId.Parry, 99), "GameRecord");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void DiscoveringTheWholeMapChangesOnlyMapSectionsAndGameRecord(string sha256Hex)
    {
      AssertChangesNothingBut(
        sha256Hex,
        saveSlot => saveSlot.SetMapFullyDiscovered(),
        "GameRecord",
        "VisitedArea",
        "m_RoomInfo",
        "m_Traverse");
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void CompletingAllQuestsChangesOnlyQuestSectionsAndGameRecord(string sha256Hex)
    {
      AssertChangesNothingBut(
        sha256Hex,
        saveSlot => saveSlot.CompleteAllQuests(),
        "EventListenerManager",
        "GameRecord",
        "GraveManager",
        "QuestData",
        "ScenarioFlags");
    }

    private static void AssertChangesOnly(string sha256Hex, Action<SaveSlot> edit, params string[] expectedSections)
    {
      Assert.Equal(expectedSections, GetChangedSections(sha256Hex, edit));
    }

    /// <summary>For edits that may have nothing left to do in some of their sections.</summary>
    private static void AssertChangesNothingBut(string sha256Hex, Action<SaveSlot> edit, params string[] allowedSections)
    {
      Assert.Empty(GetChangedSections(sha256Hex, edit).Except(allowedSections));
    }

    private static string[] GetChangedSections(string sha256Hex, Action<SaveSlot> edit)
    {
      RawSave unedited = SaveTestHelper.SaveToRaw(SaveTestHelper.LoadStory(sha256Hex));
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);

      edit(saveSlot);

      return SaveTestHelper.ChangedSections(unedited, SaveTestHelper.SaveToRaw(saveSlot));
    }
  }
}