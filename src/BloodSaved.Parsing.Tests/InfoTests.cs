using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing.Tests
{
  public class InfoTests
  {
    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void TotalCoinsPersistThroughSave(string sha256Hex)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);
      saveSlot.Info.TotalCoins = 7654321;

      Assert.Equal(7654321, SaveTestHelper.Reload(saveSlot).Info.TotalCoins);
    }

    [Fact]
    public void TotalCoinsCanBeAddedToANewGame()
    {
      RawSave before = RawSave.Load(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      Assert.DoesNotContain(RawSave.ParseStruct(before.Get("Info")), property => property.Name == "TotalCoins");
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      saveSlot.Info.TotalCoins = 500;

      List<RawProperty> properties = RawSave.ParseStruct(SaveTestHelper.SaveToRaw(saveSlot).Get("Info"));

      Assert.Equal(RawBytes.IntProperty("TotalCoins", 500), properties.Single(property => property.Name == "TotalCoins").Data);
    }

    [Theory]
    [InlineData(EPBGameLevel.Normal)]
    [InlineData(EPBGameLevel.Hard)]
    [InlineData(EPBGameLevel.Nightmare)]
    public void GameLevelPersistsThroughSave(EPBGameLevel gameLevel)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      saveSlot.Info.EPBGameLevel = gameLevel;

      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      Assert.Equal(gameLevel, reloaded.Info.EPBGameLevel);
      Assert.Equal(saveSlot.Info.TotalCoins, reloaded.Info.TotalCoins);
      Assert.Equal(saveSlot.Info.EPBGameModeType, reloaded.Info.EPBGameModeType);
    }

    /// <summary>The lengths are the ones the game wrote in the story fixtures.</summary>
    [Theory]
    [InlineData(EPBGameLevel.Normal, 25)]
    [InlineData(EPBGameLevel.Hard, 23)]
    [InlineData(EPBGameLevel.Nightmare, 28)]
    public void ChangingGameLevelUpdatesItsLengthAndNothingElse(EPBGameLevel gameLevel, int expectedLength)
    {
      HashSet<EPBGameLevel> originalLevels = [];
      foreach (object[] fixture in StoryFixtures.All)
      {
        SaveSlot saveSlot = SaveTestHelper.LoadStory((string)fixture[0]);
        if (!originalLevels.Add(saveSlot.Info.EPBGameLevel))
        {
          continue;
        }

        List<RawProperty> before = RawSave.ParseStruct(SaveTestHelper.SaveToRaw(saveSlot).Get("Info"));
        saveSlot.Info.EPBGameLevel = gameLevel;

        List<RawProperty> after = RawSave.ParseStruct(SaveTestHelper.SaveToRaw(saveSlot).Get("Info"));

        RawProperty property = after.Single(other => other.Name == "GameLevel");
        Assert.Equal(expectedLength, property.Value.Length);
        Assert.Equal(RawBytes.String($"EPBGameLevel::{gameLevel}"), property.Value);
        Assert.Equal(
          before.Where(other => other.Name != "GameLevel").Select(other => Convert.ToHexString(other.Data)),
          after.Where(other => other.Name != "GameLevel").Select(other => Convert.ToHexString(other.Data)));
      }

      Assert.Equal(Enum.GetValues<EPBGameLevel>(), originalLevels.Order());
    }

    [Fact]
    public void SavingRepairsAWrongGameLevelLengthLeftByEarlierVersions()
    {
      RawSave original = RawSave.Load(TestSavePaths.StorySaves.DenOfBehemoths);
      byte[] expected = original.Get("Info").Data;
      byte[] damaged = [.. expected];
      byte[] nameAndType = [.. RawBytes.String("GameLevel"), .. RawBytes.String("ByteProperty")];
      int lengthOffset = damaged.AsSpan().IndexOf(nameAndType) + nameAndType.Length;
      Assert.Equal(25, damaged[lengthOffset]);
      damaged[lengthOffset] = 23;

      Assert.Equal(expected, Info.Deserialize(new SaveSection { Data = damaged }).Serialize());
    }

    [Fact]
    public void UnknownPropertiesKeepTheirBytesWhenCoinsChange()
    {
      byte[][] unknown =
      [
        RawBytes.IntProperty("FutureInt", 1),
        RawBytes.FloatProperty("FutureFloat", 2.5f),
        RawBytes.BoolProperty("FutureBool", true),
        RawBytes.NameProperty("FutureName", "Name"),
        RawBytes.ArrayProperty("FutureArray", "NameProperty", 1, RawBytes.String("Item")),
        RawBytes.StructProperty("FutureStruct", "SomeStruct", RawBytes.IntProperty("Inner", 9)),
      ];
      Info info = Info.Deserialize(new SaveSection
      {
        Data = RawBytes.StructProperty("Info", "PBSaveGameDataInfo", [.. unknown, RawBytes.IntProperty("TotalCoins", 10)]),
      });
      Assert.Equal(10, info.TotalCoins);

      info.TotalCoins = 20;

      Assert.Equal(
        RawBytes.StructProperty("Info", "PBSaveGameDataInfo", [.. unknown, RawBytes.IntProperty("TotalCoins", 20)]),
        info.Serialize());
    }
  }
}