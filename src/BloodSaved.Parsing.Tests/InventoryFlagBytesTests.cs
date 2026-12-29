using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;

namespace BloodSaved.Parsing.Tests
{
  public class InventoryFlagBytesTests
  {
    //one row per category, so changing the default of any of them is noticed
    [Theory]
    [InlineData(ItemCategory.Weapon, true, true)]
    [InlineData(ItemCategory.Bullet, true, true)]
    [InlineData(ItemCategory.BodyArmor, true, true)]
    [InlineData(ItemCategory.HeadArmor, true, true)]
    [InlineData(ItemCategory.Accessory, true, false)]
    [InlineData(ItemCategory.Scarves, true, true)]
    [InlineData(ItemCategory.Potion, true, true)]
    [InlineData(ItemCategory.Food, false, true)]
    [InlineData(ItemCategory.Materials, true, false)]
    [InlineData(ItemCategory.Ingredients, true, true)]
    [InlineData(ItemCategory.Seed, false, false)]
    [InlineData(ItemCategory.Key, true, false)]
    [InlineData(ItemCategory.Book, false, false)]
    [InlineData(ItemCategory.ConjureShards, true, true)]
    [InlineData(ItemCategory.ManipulativeShards, true, true)]
    [InlineData(ItemCategory.DirectionalShards, true, true)]
    [InlineData(ItemCategory.PassiveShards, true, true)]
    [InlineData(ItemCategory.FamiliarShards, true, true)]
    [InlineData(ItemCategory.SkillShards, false, false)]
    public void NewItemsGetTheDefaultFlagsOfTheirCategory(ItemCategory category, bool isAcquired, bool isInStore)
    {
      ItemId[] items = Enum.GetValues<ItemId>()
        .Where(itemId => itemId.GetCategory() == category && itemId != ItemId.Corn)
        .ToArray();

      Assert.NotEmpty(items);
      Assert.All(items, itemId =>
      {
        byte[] flags = InventoryFlagBytes.DefaultForNewInInventory(itemId);
        Assert.False(InventoryFlagBytes.HasFirstTimeFoodBonus(flags));
        Assert.Equal(isAcquired, InventoryFlagBytes.IsAcquired(flags));
        Assert.Equal(isInStore, InventoryFlagBytes.IsInStore(flags));
        Assert.True(InventoryFlagBytes.IsKnownPattern(category, flags));
      });
    }

    [Fact]
    public void CornIsNotInStoreUnlikeOtherIngredients()
    {
      byte[] flags = InventoryFlagBytes.DefaultForNewInInventory(ItemId.Corn);

      Assert.True(InventoryFlagBytes.IsAcquired(flags));
      Assert.False(InventoryFlagBytes.IsInStore(flags));
    }

    [Fact]
    public void AddAllMarksOnlyFoodAsEaten()
    {
      Assert.All(Enum.GetValues<ItemId>(), itemId => Assert.Equal(
        itemId.GetCategory() == ItemCategory.Food,
        InventoryFlagBytes.HasFirstTimeFoodBonus(InventoryFlagBytes.DefaultForAddAll(itemId))));
    }

    [Fact]
    public void ResolveKeepsExistingFlagsAndFillsInEmptyOnes()
    {
      byte[] existing = InventoryFlagBytes.CreateEmpty();
      existing[15] = 0x7F;

      byte[] resolved = InventoryFlagBytes.ResolveForInventoryItem(ItemId.Ether, existing);

      Assert.Equal(existing, resolved);
      Assert.NotSame(existing, resolved);
      Assert.Equal(
        InventoryFlagBytes.DefaultForNewInInventory(ItemId.Ether),
        InventoryFlagBytes.ResolveForInventoryItem(ItemId.Ether, InventoryFlagBytes.CreateEmpty()));
    }

    [Fact]
    public void WithoutEatenFlagClearsOnlyTheFirstFourBytes()
    {
      byte[] flags = Enumerable.Repeat((byte)0xFF, InventoryFlagBytes.Size).ToArray();

      byte[] cleared = InventoryFlagBytes.WithoutEatenFlag(flags);

      Assert.Equal(new byte[4], cleared[..4]);
      Assert.Equal(flags[4..], cleared[4..]);
      Assert.Equal(0xFF, flags[0]);
    }

    [Fact]
    public void UnknownFlagsAreNotAKnownPattern()
    {
      byte[] unknownOffset = InventoryFlagBytes.CreateEmpty();
      unknownOffset[12] = 1;
      byte[] eaten = InventoryFlagBytes.ForFood(firstTimeBonusReceived: true, inStore: false);

      Assert.False(InventoryFlagBytes.IsKnownPattern(ItemCategory.Food, unknownOffset));
      Assert.True(InventoryFlagBytes.IsKnownPattern(ItemCategory.Food, eaten));
      Assert.False(InventoryFlagBytes.IsKnownPattern(ItemCategory.Weapon, eaten));
    }
  }
}