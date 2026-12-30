using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing.Tests
{
  public class InventoryTests
  {
    [Theory]
    [MemberData(nameof(StoryFixtures.Representative), MemberType = typeof(StoryFixtures))]
    public void AddAllPersistsEveryItemAndShard(string sha256Hex)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);
      string[] equippedBefore = [.. saveSlot.Inventory.EquippedItems];

      saveSlot.AddAll();
      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      Assert.Equal(
        Enum.GetValues<ItemId>().Order(),
        reloaded.Inventory.Items.Select(item => item.ItemId).Order());
      Assert.All(reloaded.Inventory.Items, item => Assert.Equal(999, item.Quantity));
      Assert.Equal(
        Enum.GetValues<ItemId>().Where(IsRegularShard).Order(),
        reloaded.ShardPossession.Shards.Select(shard => shard.ItemId).Order());
      Assert.Equal(
        Enum.GetValues<ItemId>().Where(itemId => itemId.GetCategory() == ItemCategory.SkillShards).Order(),
        reloaded.ShardPossession.Skills.Select(skill => skill.ItemId).Order());
      Assert.All(reloaded.ShardPossession.Shards.Concat(reloaded.ShardPossession.Skills), shard =>
      {
        Assert.Equal(999, shard.Quantity);
        Assert.Equal(999, shard.Rank);
      });
      Assert.Equal(equippedBefore, reloaded.Inventory.EquippedItems);
    }

    [Fact]
    public void UpdatingAnItemChangesOnlyThatItem()
    {
      SaveSlot original = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      InventoryItem target = saveSlot.Inventory.Items.First(item => item.ItemId.GetCategory() == ItemCategory.Weapon);

      saveSlot.AddOrUpdateInventory(new InventoryItem { ItemId = target.ItemId, Quantity = 88 });
      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      InventoryItem updated = Assert.Single(reloaded.Inventory.Items, item => item.ItemId == target.ItemId);
      Assert.Equal(88, updated.Quantity);
      Assert.Equal(target.FlagBytes, updated.FlagBytes);
      Assert.Equal(
        Describe(original).Where(item => item.ItemId != target.ItemId),
        Describe(reloaded).Where(item => item.ItemId != target.ItemId));
    }

    [Fact]
    public void WeaponCanBeAddedToASaveWithoutWeapons()
    {
      SaveSlot original = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);
      Assert.Equal(10, original.Inventory.Items.Count);
      Assert.DoesNotContain(original.Inventory.Items, item => item.ItemId.GetCategory() == ItemCategory.Weapon);
      ItemId weapon = Enum.GetValues<ItemId>().First(itemId => itemId.GetCategory() == ItemCategory.Weapon);

      saveSlot.AddOrUpdateInventory(new InventoryItem { ItemId = weapon, Quantity = 3 });
      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      Assert.Equal(3, Assert.Single(reloaded.Inventory.Items, item => item.ItemId == weapon).Quantity);
      Assert.Equal(Describe(original), Describe(reloaded).Where(item => item.ItemId != weapon));
      Assert.Equal(original.Inventory.EquippedItems, reloaded.Inventory.EquippedItems);
    }

    [Fact]
    public void InventoryWithoutAnyItemsKeepsItsBytes()
    {
      //129 empty equipment slots, 15 empty item sets, and no skill shards between the two marker bytes
      byte[] content =
      [
        .. Enumerable.Repeat(RawBytes.String("None"), 129).SelectMany(slot => slot),
        .. new byte[15 * 4],
        1,
        .. RawBytes.Int32(0),
        4,
      ];
      byte[] section = RawBytes.ArrayProperty("InventoryData", "ByteProperty", content.Length, content);

      InventoryData inventory = InventoryData.Deserialize(new SaveSection { Data = section });

      Assert.Empty(inventory.Items);
      Assert.Equal(section, inventory.Serialize());
    }

    [Fact]
    public void NewItemGoesToTheEndOfItsCategoryWithDefaultFlags()
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      ItemId newItem = Enum.GetValues<ItemId>().First(itemId => itemId.GetCategory() == ItemCategory.Weapon
        && saveSlot.Inventory.Items.All(item => item.ItemId != itemId));

      saveSlot.AddOrUpdateInventory(new InventoryItem { ItemId = newItem, Quantity = 1 });
      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      InventoryItem[] weapons = reloaded.Inventory.Items.Where(item => item.ItemId.GetCategory() == ItemCategory.Weapon).ToArray();
      Assert.Equal(newItem, weapons[^1].ItemId);
      Assert.Equal(Enumerable.Range(0, weapons.Length), weapons.Select(item => item.Index));
      Assert.Equal(InventoryFlagBytes.DefaultForNewInInventory(newItem), weapons[^1].FlagBytes);
    }

    [Fact]
    public void ItemsWithNonAsciiIdsPersistAsUnicode()
    {
      ItemId[] items = [ItemId.HeyImGrump, ItemId.ImNotSoGrump, ItemId.Consommé, ItemId.ChickenSauté, ItemId.EggSoufflé, ItemId.ForneusMeunière];
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.StartOfNormalMiriamGame);
      saveSlot.AddOrUpdateInventory(items.Select(itemId => new InventoryItem { ItemId = itemId, Quantity = 5 }));

      byte[] inventory = SaveTestHelper.SaveToRaw(saveSlot).Get("InventoryData").Data;

      Assert.All(items, itemId => Assert.True(inventory.AsSpan().IndexOf(RawBytes.UnicodeString(itemId.GetIdString())) > 0, itemId.ToString()));
      Assert.All(items, itemId => Assert.Equal(5, SaveTestHelper.Reload(saveSlot).Inventory.Items.Single(item => item.ItemId == itemId).Quantity));
    }

    [Theory]
    [InlineData(ItemCategory.ConjureShards)]
    [InlineData(ItemCategory.ManipulativeShards)]
    [InlineData(ItemCategory.DirectionalShards)]
    [InlineData(ItemCategory.PassiveShards)]
    [InlineData(ItemCategory.FamiliarShards)]
    public void EditingAShardKeepsTheOtherShardsAndItsEquippedState(ItemCategory category)
    {
      SaveSlot original = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      Shard[] candidates = saveSlot.ShardPossession.Shards.Where(shard => shard.ItemId.GetCategory() == category).ToArray();
      Shard target = candidates.FirstOrDefault(shard => shard.Equipped) ?? candidates[0];
      bool wasEquipped = target.Equipped;

      saveSlot.AddOrUpdateInventory(new Shard { ItemId = target.ItemId, Quantity = 4, Rank = 6, GradeValue = 1.5f, RankValue = 2.5f });
      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      Shard updated = Assert.Single(reloaded.ShardPossession.Shards, shard => shard.ItemId == target.ItemId);
      Assert.Equal((4, 6, 1.5f, 2.5f, wasEquipped), (updated.Quantity, updated.Rank, updated.GradeValue, updated.RankValue, updated.Equipped));
      Assert.Equal(
        DescribeShards(original).Where(shard => shard.ItemId != target.ItemId),
        DescribeShards(reloaded).Where(shard => shard.ItemId != target.ItemId));
      Assert.Equal(
        original.ShardPossession.ShardAttributes.Select(attribute => (attribute.Name, attribute.Value)),
        reloaded.ShardPossession.ShardAttributes.Select(attribute => (attribute.Name, attribute.Value)));
    }

    private static bool IsRegularShard(ItemId itemId)
    {
      return itemId.GetCategory() >= ItemCategory.ConjureShards && itemId.GetCategory() <= ItemCategory.FamiliarShards;
    }

    private static IEnumerable<(ItemId ItemId, int Quantity, int Index, string Flags)> Describe(SaveSlot saveSlot)
    {
      return saveSlot.Inventory.Items.Select(item => (item.ItemId, item.Quantity, item.Index, Convert.ToHexString(
        item.ItemId.GetCategory() >= ItemCategory.ConjureShards ? InventoryFlagBytes.WithoutEatenFlag(item.FlagBytes) : item.FlagBytes)));
    }

    private static IEnumerable<(ItemId ItemId, int Quantity, int Rank, float GradeValue, float RankValue, bool Equipped)> DescribeShards(SaveSlot saveSlot)
    {
      return saveSlot.ShardPossession.Shards.Concat(saveSlot.ShardPossession.Skills)
        .Select(shard => (shard.ItemId, shard.Quantity, shard.Rank, shard.GradeValue, shard.RankValue, shard.Equipped));
    }
  }
}