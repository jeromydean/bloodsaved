using System.Text;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Tests
{
  public class ShardFlagTests
  {
    [Theory]
    [InlineData(ItemId.Doublejump)]
    [InlineData(ItemId.Deepsinker)]
    [InlineData(ItemId.Invert)]
    [InlineData(ItemId.HighJump)]
    public void SettingSkillShardRankDoesNotChangeInventoryFlags(ItemId itemId)
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));
      byte[] flagsBefore = ReadInventoryFlags(SaveDecrypted(saveSlot), itemId);
      Assert.Equal(0, flagsBefore[InventoryFlagBytes.FirstTimeFoodBonusOffset]);

      saveSlot.AddOrUpdateInventory(new SkillShard { ItemId = itemId, Quantity = 9, Rank = 9 });
      byte[] saved = SaveDecrypted(saveSlot);

      Assert.Equal(flagsBefore, ReadInventoryFlags(saved, itemId));
      SaveSlot reloaded = Reload(saved);
      SkillShard skill = Assert.Single(reloaded.ShardPossession.Skills, s => s.ItemId == itemId);
      Assert.Equal(9, skill.Rank);
      Assert.Equal(9, skill.Quantity);
      Assert.Equal(9, Assert.Single(reloaded.Inventory.Items, i => i.ItemId == itemId).Quantity);
    }

    [Fact]
    public void AddingSkillShardWithRankWritesEmptyInventoryFlags()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame));
      Assert.DoesNotContain(saveSlot.Inventory.Items, i => i.ItemId == ItemId.Doublejump);

      saveSlot.AddOrUpdateInventory(new SkillShard { ItemId = ItemId.Doublejump, Quantity = 9, Rank = 9 });
      byte[] saved = SaveDecrypted(saveSlot);

      Assert.Equal(InventoryFlagBytes.CreateEmpty(), ReadInventoryFlags(saved, ItemId.Doublejump));
      Assert.Equal(9, Assert.Single(Reload(saved).ShardPossession.Skills, s => s.ItemId == ItemId.Doublejump).Rank);
    }

    [Fact]
    public void EditingSkillShardsKeepsTheirIsOnValues()
    {
      // This fixture has IsOn set on the 36 passive skills, but not on the 5 movement skills.
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.HairStyleChangesAndFairySong));
      Dictionary<ItemId, bool> isOnBefore = saveSlot.ShardPossession.Skills.ToDictionary(s => s.ItemId, s => s.IsOn);
      Assert.Equal(36, isOnBefore.Values.Count(isOn => isOn));
      Assert.Equal(5, isOnBefore.Values.Count(isOn => !isOn));

      saveSlot.AddOrUpdateInventory(isOnBefore.Keys.Select(itemId => new SkillShard { ItemId = itemId, Quantity = 9, Rank = 9 }));
      SaveSlot reloaded = Reload(SaveDecrypted(saveSlot));

      Assert.Equal(isOnBefore, reloaded.ShardPossession.Skills.ToDictionary(s => s.ItemId, s => s.IsOn));
      Assert.All(reloaded.ShardPossession.Skills, skill =>
      {
        Assert.Equal(9, skill.Quantity);
        Assert.Equal(9, skill.Rank);
      });
    }

    [Fact]
    public void SavingClearsEatenFlagLeftOnSkillShardsByEarlierVersions()
    {
      // This fixture has the flag set on all 41 skill shards.
      string path = TestSavePaths.Story(TestSavePaths.StorySaves.RootStorySlot0Baseline);
      byte[] original = SaveSlot.Crypt(File.ReadAllBytes(path));
      SaveSlot saveSlot = SaveSlot.Load(path);
      ItemId[] skillIds = Enum.GetValues<ItemId>()
        .Where(itemId => itemId.GetCategory() == ItemCategory.SkillShards)
        .ToArray();

      byte[] saved = SaveDecrypted(saveSlot);

      Assert.Equal(41, skillIds.Length);
      Assert.All(skillIds, itemId =>
      {
        byte[] expected = ReadInventoryFlags(original, itemId);
        Assert.Equal(1, expected[InventoryFlagBytes.FirstTimeFoodBonusOffset]);
        expected[InventoryFlagBytes.FirstTimeFoodBonusOffset] = 0;
        Assert.Equal(expected, ReadInventoryFlags(saved, itemId));
      });
      Assert.Equal(
        saveSlot.ShardPossession.Skills.Select(s => (s.ItemId, s.Quantity, s.Rank)),
        Reload(saved).ShardPossession.Skills.Select(s => (s.ItemId, s.Quantity, s.Rank)));
    }

    [Fact]
    public void SavingClearsEatenFlagOnShardsButNotFood()
    {
      // This fixture has the flag set on 110 regular shards.
      string path = TestSavePaths.Story(TestSavePaths.StorySaves.NativeAllQuestsComplete);
      SaveSlot original = SaveSlot.Load(path);
      InventoryItem[] flaggedShards = original.Inventory.Items
        .Where(i => IsShard(i.ItemId)
          && i.ItemId.GetCategory() != ItemCategory.SkillShards
          && InventoryFlagBytes.HasFirstTimeFoodBonus(i.FlagBytes))
        .ToArray();
      Assert.Equal(110, flaggedShards.Length);
      original.AddOrUpdateInventory(new InventoryItem
      {
        ItemId = ItemId.MisoRamen,
        Quantity = 1,
        FlagBytes = InventoryFlagBytes.ForFood(firstTimeBonusReceived: true, inStore: true)
      });

      SaveSlot reloaded = Reload(SaveDecrypted(original));

      Assert.Equal(original.Inventory.Items.Count, reloaded.Inventory.Items.Count);
      Assert.All(original.Inventory.Items, item =>
      {
        byte[] expected = InventoryFlagBytes.Copy(item.FlagBytes);
        if (IsShard(item.ItemId))
        {
          expected[InventoryFlagBytes.FirstTimeFoodBonusOffset] = 0;
        }

        Assert.Equal(expected, Assert.Single(reloaded.Inventory.Items, i => i.ItemId == item.ItemId).FlagBytes);
      });
      InventoryItem food = Assert.Single(reloaded.Inventory.Items, i => i.ItemId == ItemId.MisoRamen);
      Assert.True(InventoryFlagBytes.HasFirstTimeFoodBonus(food.FlagBytes));
    }

    [Fact]
    public void SettingRegularShardRankDoesNotSetEatenFlag()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.StartOfNormalMiriamGame));
      ItemId[] shardIds = Enum.GetValues<ItemId>()
        .Where(itemId => IsShard(itemId) && itemId.GetCategory() != ItemCategory.SkillShards)
        .ToArray();

      saveSlot.AddOrUpdateInventory(shardIds.Select(itemId => new Shard { ItemId = itemId, Quantity = 9, Rank = 9 }));
      SaveSlot reloaded = Reload(SaveDecrypted(saveSlot));

      Assert.All(shardIds, itemId =>
      {
        InventoryItem item = Assert.Single(reloaded.Inventory.Items, i => i.ItemId == itemId);
        Assert.False(InventoryFlagBytes.HasFirstTimeFoodBonus(item.FlagBytes));
        Assert.Equal(9, Assert.Single(reloaded.ShardPossession.Shards, s => s.ItemId == itemId).Rank);
      });
    }

    [Fact]
    public void SavingClearsWholeRankWrittenOverEatenFlag()
    {
      SaveSlot saveSlot = SaveSlot.Load(TestSavePaths.Story(TestSavePaths.StorySaves.DenOfBehemoths));
      InventoryItem item = Assert.Single(saveSlot.Inventory.Items, i => i.ItemId == ItemId.HighJump);
      byte[] expected = InventoryFlagBytes.Copy(item.FlagBytes);
      Assert.True(InventoryFlagBytes.IsInStore(expected));
      BitConverter.GetBytes(9999).CopyTo(item.FlagBytes, InventoryFlagBytes.FirstTimeFoodBonusOffset);

      byte[] saved = SaveDecrypted(saveSlot);

      Assert.Equal(expected, ReadInventoryFlags(saved, ItemId.HighJump));
    }

    private static bool IsShard(ItemId itemId) => itemId.GetCategory() >= ItemCategory.ConjureShards;

    private static byte[] SaveDecrypted(SaveSlot saveSlot)
    {
      using MemoryStream stream = new();
      saveSlot.Save(stream, forceEncryption: false);
      return stream.ToArray();
    }

    private static SaveSlot Reload(byte[] saveData)
    {
      string path = Path.Combine(Path.GetTempPath(), $"bloodsaved-skill-flags-test-{Guid.NewGuid():N}.sav");
      try
      {
        File.WriteAllBytes(path, saveData);
        return SaveSlot.Load(path);
      }
      finally
      {
        File.Delete(path);
      }
    }

    // Reads the bytes themselves, so the tests don't depend on how InventoryData names the fields.
    private static byte[] ReadInventoryFlags(byte[] saveData, ItemId itemId)
    {
      int section = IndexOf(saveData, "InventoryData\0", 0);
      byte[] name = Encoding.UTF8.GetBytes($"{itemId}\0");
      int row = IndexOf(saveData, $"{itemId}\0", section);
      Assert.Equal(name.Length, BitConverter.ToInt32(saveData, row - 4));
      int flags = row + name.Length + 8; // quantity and index come first
      return saveData[flags..(flags + InventoryFlagBytes.Size)];
    }

    private static int IndexOf(byte[] data, string value, int start)
    {
      int offset = data.AsSpan(start).IndexOf(Encoding.UTF8.GetBytes(value));
      Assert.True(offset >= 0, $"'{value.TrimEnd('\0')}' was not found.");
      return start + offset;
    }
  }
}