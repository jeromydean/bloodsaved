using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;

namespace BloodSaved.Parsing.Tests
{
  public class TechniqueTests
  {
    [Fact]
    public void EveryTechniqueHasItsOwnArrayIndex()
    {
      ArtsId[] techniques = Enum.GetValues<ArtsId>();

      Assert.Equal(techniques.Length, techniques.Select(artsId => artsId.GetArrayIndex()).Distinct().Count());
      Assert.All(techniques, artsId =>
      {
        Assert.InRange(artsId.GetArrayIndex(), 0, TechniqueConstants.ArtsSlotCount - 1);
        Assert.True(ArtsIdExtensions.TryGetArtsIdForArrayIndex(artsId.GetArrayIndex(), out ArtsId found));
        Assert.Equal(artsId, found);
      });
      Assert.False(ArtsIdExtensions.TryGetArtsIdForArrayIndex(0, out _));
    }

    [Fact]
    public void EveryTechniqueMapsToACommandSlotAndBack()
    {
      Assert.All(Enum.GetValues<ArtsId>(), artsId =>
      {
        TechniqueCommandSlot? slot = artsId.GetCommandSlot();
        Assert.NotNull(slot);
        Assert.Equal(artsId, slot.Value.GetArtsId());
        Assert.False(string.IsNullOrWhiteSpace(artsId.GetTechniqueName()));
      });
      Assert.Null(TechniqueCommandSlot.ThrowWeapon.GetArtsId());
    }

    [Fact]
    public void EveryArchiveKeyConvertsBackToTheSameTechnique()
    {
      Assert.All(Enum.GetValues<ArtsId>().Where(artsId => artsId.HasCodexKey()), artsId =>
      {
        Assert.True(ArtsIdExtensions.TryParseArtsIdKey(artsId.GetArtsIdKey(), out ArtsId parsed));
        Assert.Equal(artsId, parsed);
      });
      Assert.False(ArtsIdExtensions.TryParseArtsIdKey("Arts999", out _));
    }

    [Fact]
    public void NativeMasteredValuesReachTheMasteryThreshold()
    {
      Assert.All(Enum.GetValues<ArtsId>(), artsId =>
      {
        bool hasValues = TechniqueConstants.TryGetNativeMasteredValues(artsId, out int useCount, out int experience);

        Assert.Equal(artsId.HasMastery(), hasValues);
        Assert.Equal(artsId.HasMastery(), TechniqueConstants.IsMasteredExperience(artsId, experience));
        Assert.Equal(artsId.HasMastery(), useCount > 0);
        Assert.False(artsId.HasMastery() && TechniqueConstants.IsMasteredExperience(artsId, TechniqueConstants.GetMasteryExperience(artsId) - 1));
      });
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void MasteringEveryTechniquePersistsAndCanBeUndone(string sha256Hex)
    {
      ArtsId[] techniques = Enum.GetValues<ArtsId>().Where(artsId => artsId.HasMastery()).ToArray();
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);
      foreach (ArtsId artsId in techniques)
      {
        saveSlot.GameRecord!.SetArtsMastered(artsId, mastered: true);
      }

      SaveSlot mastered = SaveTestHelper.Reload(saveSlot);

      Assert.All(techniques, artsId =>
      {
        Assert.True(mastered.GameRecord!.IsArtsMastered(artsId));
        Assert.True(mastered.GameRecord.GetArtsCodexOpenCount(artsId) >= 1);
        Assert.True(mastered.GameRecord.GetArtsCodexOpenCounts().ContainsKey(artsId));
      });

      foreach (ArtsId artsId in techniques)
      {
        mastered.GameRecord!.SetArtsMastered(artsId, mastered: false);
      }

      SaveSlot undone = SaveTestHelper.Reload(mastered);
      Assert.All(techniques, artsId =>
      {
        Assert.False(undone.GameRecord!.IsArtsMastered(artsId));
        Assert.Equal(0, undone.GameRecord.GetArtsUseCount(artsId));
        Assert.Equal(0, undone.GameRecord.GetArtsExperience(artsId));
      });
    }

    [Fact]
    public void CommandSlotOverloadsReadAndWriteTheMatchingTechnique()
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      GameRecordSnapshot before = new(saveSlot);

      saveSlot.GameRecord!.SetArtsUseCount(TechniqueCommandSlot.Parry, 11);
      saveSlot.GameRecord.SetArtsExperience(TechniqueCommandSlot.Parry, 22);
      saveSlot.GameRecord.SetArtsUseCount(TechniqueCommandSlot.ThrowWeapon, 33);
      saveSlot.GameRecord.SetArtsExperience(TechniqueCommandSlot.ThrowWeapon, 44);

      Assert.Equal(11, saveSlot.GameRecord.GetArtsUseCount(ArtsId.Parry));
      Assert.Equal(11, saveSlot.GameRecord.GetArtsUseCount(TechniqueCommandSlot.Parry));
      Assert.Equal(22, saveSlot.GameRecord.GetArtsExperience(ArtsId.Parry));
      Assert.Equal(22, saveSlot.GameRecord.GetArtsExperience(TechniqueCommandSlot.Parry));
      Assert.Equal(0, saveSlot.GameRecord.GetArtsUseCount(TechniqueCommandSlot.ThrowWeapon));

      int parryIndex = ArtsId.Parry.GetArrayIndex();
      GameRecordSnapshot after = new(saveSlot);
      Assert.All(
        Enumerable.Range(0, TechniqueConstants.ArtsSlotCount).Where(index => index != parryIndex),
        index => Assert.Equal((before.Use[index], before.Experience[index]), (after.Use[index], after.Experience[index])));
    }

    [Fact]
    public void ArchiveEntryCanBeRemovedAndTheRemovalPersists()
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.NativeAllQuestsComplete);
      saveSlot.GameRecord!.SetArtsCodexOpenCount(ArtsId.Parry, 3);
      SaveSlot withEntry = SaveTestHelper.Reload(saveSlot);
      Assert.Equal(3, withEntry.GameRecord!.GetArtsCodexOpenCount(ArtsId.Parry));

      withEntry.GameRecord.SetArtsCodexOpenCount(ArtsId.Parry, 0);

      Assert.DoesNotContain(ArtsId.Parry.GetArtsIdKey(), SaveTestHelper.Reload(withEntry).GameRecord!.TotalBookshelfDiary.Keys);
    }

    private sealed class GameRecordSnapshot(SaveSlot saveSlot)
    {
      public int[] Use { get; } = [.. saveSlot.GameRecord!.PcInfo.ArtsUseNum];
      public int[] Experience { get; } = [.. saveSlot.GameRecord.PcInfo.ArtsExperience];
    }
  }
}