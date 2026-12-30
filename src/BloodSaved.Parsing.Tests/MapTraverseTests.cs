using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Tests
{
  public class MapTraverseTests
  {
    [Fact]
    public void EnteringWarpRoomAddsWarpRoomVisitState()
    {
      SaveSlot before = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.BeforeArvantvilleWarpRoomEntry));
      SaveSlot after = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.AfterArvantvilleWarpRoomEntry));

      Assert.DoesNotContain(before.m_RoomInfo!.Rooms, room => room.RoomName == "m02VIL_1100");
      Assert.DoesNotContain("m02VIL_1100", before.GameRecord!.TotalRoomIn.Keys);

      Assert.Contains(after.m_RoomInfo!.Rooms, room => room.RoomName == "m02VIL_1100" && room.IsCompleted);
      Assert.Equal(1, after.GameRecord!.TotalRoomIn["m02VIL_1100"]);
      Assert.False(before.ScenarioFlags!.Flags[7258]);
      Assert.True(after.ScenarioFlags!.Flags[7258]);
    }

    [Fact]
    public void SetMapFullyDiscoveredIncludesWarpRoomsObservedInStoryFixtures()
    {
      string storySaveDirectory = Path.GetDirectoryName(TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame))!;
      string[] observedWarpRooms = Directory
        .EnumerateFiles(storySaveDirectory, "*.sav")
        .Select(SaveSlot.Load)
        .SelectMany(saveSlot => (saveSlot.m_RoomInfo?.Rooms.Select(room => room.RoomName) ?? Enumerable.Empty<string>())
          .Concat(saveSlot.GameRecord?.TotalRoomIn.Keys ?? Enumerable.Empty<string>()))
        .Where(IsWarpRoomName)
        .Distinct(StringComparer.Ordinal)
        .OrderBy(roomName => roomName, StringComparer.Ordinal)
        .ToArray();

      SaveSlot completed = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame));
      completed.SetMapFullyDiscovered();
      HashSet<string> completedRoomInfo = completed.m_RoomInfo!.Rooms
        .Select(room => room.RoomName)
        .ToHashSet(StringComparer.Ordinal);
      HashSet<string> completedRoomIn = completed.GameRecord!.TotalRoomIn.Keys.ToHashSet(StringComparer.Ordinal);

      Assert.Equal(16, observedWarpRooms.Length);
      Assert.Contains("m11UGD_1101", observedWarpRooms);
      foreach (string warpRoom in observedWarpRooms)
      {
        Assert.Contains(warpRoom, completedRoomInfo);
        Assert.Contains(warpRoom, completedRoomIn);
      }
    }

    [Fact]
    public void GetMapRoomsMatchesTraverseDataAndSvgPositions()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));

      IReadOnlyList<MapRoom> rooms = saveSlot.GetMapRooms();
      string svg = saveSlot.GenerateSvgMap();

      Assert.Equal(1553, rooms.Count);
      Assert.Equal(saveSlot.GetTraversedRoomCount(), rooms.Count(room => room.IsDiscovered));
      Assert.All(rooms, room =>
      {
        string fill = room.IsDiscovered ? "completed" : "missing";
        Assert.Contains($@"x=""{room.X * 20}"" y=""{room.Y * 10}"" fill=""url(#{fill})""", svg);
      });
    }

    [Fact]
    public void GetMapRoomsReflectsRoomChange()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));
      MapRoom discovered = saveSlot.GetMapRooms().First(room => room.IsDiscovered);

      saveSlot.SetMapRoomDiscovered(discovered.Index, false);

      MapRoom changed = Assert.Single(saveSlot.GetMapRooms(), room => room.Index == discovered.Index);
      Assert.Equal(discovered with { IsDiscovered = false }, changed);
    }

    [Fact]
    public void SetMapFullyDiscoveredReachesCompleteMapRoomCount()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));
      saveSlot.SetMapFullyDiscovered();

      Assert.Equal(1553, saveSlot.GetTraversedRoomCount());
    }

    [Fact]
    public void SetMapFullyDiscoveredMarksEveryMapRoom()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));
      int before = saveSlot.GetTraversedRoomCount();

      saveSlot.SetMapFullyDiscovered();

      Assert.True(saveSlot.GetTraversedRoomCount() > before);
    }

    [Fact]
    public void SetMapFullyDiscoveredCompletesRoomInfoEntries()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));

      Assert.NotNull(saveSlot.m_RoomInfo);
      Assert.Contains(saveSlot.m_RoomInfo.Rooms, room => !room.IsCompleted);

      saveSlot.SetMapFullyDiscovered();

      Assert.True(saveSlot.m_RoomInfo.Rooms.Count >= 494);
      Assert.All(saveSlot.m_RoomInfo.Rooms, room => Assert.True(room.IsCompleted));
      Assert.Equal(4, saveSlot.m_RoomInfo.Rooms.Count(room => room.RoomName == "m01SIP"));
      Assert.Contains(saveSlot.m_RoomInfo.Rooms, room => room.RoomName == "m02VIL_1100");
    }

    [Fact]
    public void SetMapFullyDiscoveredSynthesizesRoomInfoEntriesForNewGameSave()
    {
      string savePath = TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      SaveSlot saveSlot = SaveSlot.Load(savePath);

      Assert.True(saveSlot.m_RoomInfo == null || saveSlot.m_RoomInfo.Rooms.Count == 0);

      saveSlot.SetMapFullyDiscovered();

      Assert.NotNull(saveSlot.m_RoomInfo);
      Assert.Equal(494, saveSlot.m_RoomInfo.Rooms.Count);
      Assert.All(saveSlot.m_RoomInfo.Rooms, room => Assert.True(room.IsCompleted));
      Assert.Contains(saveSlot.m_RoomInfo.Rooms, room => room.RoomName == "m02VIL");
      Assert.Contains(saveSlot.m_RoomInfo.Rooms, room => room.RoomName == "m02VIL_1100");
      Assert.Contains(saveSlot.m_RoomInfo.Rooms, room => room.RoomName == "m11UGD_1101");
    }

    [Fact]
    public void SetMapFullyDiscoveredSynthesizesVisitedAreasForNewGameSave()
    {
      string savePath = TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      SaveSlot saveSlot = SaveSlot.Load(savePath);

      Assert.Null(saveSlot.VisitedArea);
      Assert.Empty(saveSlot.GameRecord!.TotalRoomIn);

      saveSlot.SetMapFullyDiscovered();

      Assert.NotNull(saveSlot.VisitedArea);
      Assert.Equal(BloodSaved.Parsing.Sections.VisitedArea.CompleteMapAreas, saveSlot.VisitedArea.Areas);
      Assert.Equal(416, saveSlot.GameRecord.TotalRoomIn.Count);
      Assert.Equal(1, saveSlot.GameRecord.TotalRoomIn["m02VIL"]);
      Assert.Equal(1, saveSlot.GameRecord.TotalRoomIn["m02VIL_1100"]);
      Assert.Equal(1, saveSlot.GameRecord.TotalRoomIn["m11UGD_1101"]);
    }

    [Fact]
    public void SetMapFullyDiscoveredAddsMissingVisitedAreasWithoutRemovingExistingAreas()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));

      Assert.NotNull(saveSlot.VisitedArea);
      Assert.Equal(["ACT01_SIP", "ACT02_VIL"], saveSlot.VisitedArea.Areas);

      saveSlot.SetMapFullyDiscovered();

      Assert.Equal(BloodSaved.Parsing.Sections.VisitedArea.CompleteMapAreas, saveSlot.VisitedArea.Areas);
    }

    [Fact]
    public void SetMapFullyDiscoveredPersistsRoomInfoEntriesThroughSave()
    {
      string savePath = TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      SaveSlot saveSlot = SaveSlot.Load(savePath);
      saveSlot.SetMapFullyDiscovered();

      string tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
      try
      {
        saveSlot.Save(tempPath);

        SaveSlot reloaded = SaveSlot.Load(tempPath);
        Assert.NotNull(reloaded.m_RoomInfo);
        Assert.Equal(494, reloaded.m_RoomInfo.Rooms.Count);
        Assert.All(reloaded.m_RoomInfo.Rooms, room => Assert.True(room.IsCompleted));
        Assert.NotNull(reloaded.VisitedArea);
        Assert.Equal(BloodSaved.Parsing.Sections.VisitedArea.CompleteMapAreas, reloaded.VisitedArea.Areas);
        Assert.Equal(416, reloaded.GameRecord!.TotalRoomIn.Count);
        Assert.Equal(1, reloaded.GameRecord.TotalRoomIn["m02VIL"]);
        Assert.Equal(1, reloaded.GameRecord.TotalRoomIn["m02VIL_1100"]);
        Assert.Equal(1, reloaded.GameRecord.TotalRoomIn["m11UGD_1101"]);
      }
      finally
      {
        if (File.Exists(tempPath))
        {
          File.Delete(tempPath);
        }
      }
    }

    [Fact]
    public void SetMapFullyDiscoveredPersistsThroughSave()
    {
      string savePath = TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus);
      SaveSlot saveSlot = SaveSlot.Load(savePath);
      saveSlot.SetMapFullyDiscovered();
      int expectedCount = saveSlot.GetTraversedRoomCount();

      string tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
      try
      {
        saveSlot.Save(tempPath);

        SaveSlot reloaded = SaveSlot.Load(tempPath);
        Assert.Equal(expectedCount, reloaded.GetTraversedRoomCount());
      }
      finally
      {
        if (File.Exists(tempPath))
        {
          File.Delete(tempPath);
        }
      }
    }

    [Fact]
    public void UnmodifiedTraverseSectionRoundTripsThroughSerialize()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));
      byte[] originalTraverseSection = saveSlot.GetTraverseSectionData();
      byte[] serializedTraverse = saveSlot.m_Traverse.Serialize();

      Assert.Equal(originalTraverseSection, serializedTraverse);
    }

    [Fact]
    public void UnmodifiedSaveRoundTripPreservesMapData()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));
      byte[] original = (byte[])saveSlot.m_Traverse.TraverseData.Clone();
      string tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
      try
      {
        saveSlot.Save(tempPath);
        Assert.Equal(original, SaveSlot.Load(tempPath).m_Traverse.TraverseData);
      }
      finally
      {
        if (File.Exists(tempPath))
        {
          File.Delete(tempPath);
        }
      }
    }

    [Fact]
    public void UndiscoveringOneRoomChangesOnlyItsTraversalCell()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));
      saveSlot.SetMapFullyDiscovered();
      byte[] before = (byte[])saveSlot.m_Traverse.TraverseData.Clone();
      int selected = Array.FindIndex(before, value => value != 0);

      Assert.True(saveSlot.SetMapRoomDiscovered(selected, false));
      Assert.Equal(1552, saveSlot.GetTraversedRoomCount());
      Assert.Equal(1, before.Zip(saveSlot.m_Traverse.TraverseData).Count(pair => pair.First != pair.Second));
      Assert.False(saveSlot.SetMapRoomDiscovered(selected, true));
      Assert.Equal(before, saveSlot.m_Traverse.TraverseData);
    }

    [Fact]
    public void SelectiveRoomChangesPersistAndCanBeReversedWithoutChangingOtherMapCells()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.ArvantvilleNoCheatNoBonus));
      saveSlot.SetMapFullyDiscovered();
      byte[] before = (byte[])saveSlot.m_Traverse.TraverseData.Clone();
      int[] selected = Enumerable.Range(0, before.Length).Where(index => before[index] != 0).Take(3).ToArray();
      Assert.Equal(3, selected.Length);

      foreach (int index in selected)
      {
        saveSlot.SetMapRoomDiscovered(index, false);
      }

      Assert.Equal(1553 - selected.Length, saveSlot.GetTraversedRoomCount());
      for (int i = 0; i < before.Length; i++)
      {
        Assert.Equal(selected.Contains(i) ? (byte)0 : before[i], saveSlot.m_Traverse.TraverseData[i]);
      }

      string tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
      try
      {
        saveSlot.Save(tempPath);
        SaveSlot reloaded = SaveSlot.Load(tempPath);
        Assert.Equal(saveSlot.GetTraversedRoomCount(), reloaded.GetTraversedRoomCount());
        Assert.Equal(saveSlot.m_Traverse.TraverseData, reloaded.m_Traverse.TraverseData);
        foreach (int index in selected)
        {
          reloaded.SetMapRoomDiscovered(index, true);
        }
        Assert.Equal(before, reloaded.m_Traverse.TraverseData);
      }
      finally
      {
        if (File.Exists(tempPath))
        {
          File.Delete(tempPath);
        }
      }
    }

    private static bool IsWarpRoomName(string roomName)
    {
      return roomName.Length >= 5
        && roomName[^5] == '_'
        && roomName[^4] == '1'
        && roomName[^3] == '1'
        && char.IsDigit(roomName[^2])
        && char.IsDigit(roomName[^1]);
    }
  }
}
