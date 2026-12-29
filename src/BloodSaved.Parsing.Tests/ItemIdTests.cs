using System.Text;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;

namespace BloodSaved.Parsing.Tests
{
  public class ItemIdTests
  {
    [Fact]
    public void EveryItemHasACategoryNameAndDescription()
    {
      Assert.All(Enum.GetValues<ItemId>(), itemId =>
      {
        Assert.True(Enum.IsDefined(itemId.GetCategory()), itemId.ToString());
        Assert.False(string.IsNullOrWhiteSpace(itemId.GetName()), itemId.ToString());
        Assert.False(string.IsNullOrWhiteSpace(itemId.GetDescription()), itemId.ToString());
      });
    }

    [Fact]
    public void EveryItemIdStringConvertsBackToTheSameItem()
    {
      Assert.All(Enum.GetValues<ItemId>(), itemId => Assert.Equal(itemId, itemId.GetIdString().ToItemId()));
    }

    [Fact]
    public void ItemsWithNonAsciiIdsAreTheOnlyOnesStoredAsUnicode()
    {
      Assert.All(Enum.GetValues<ItemId>(), itemId =>
      {
        Encoding expected = itemId.GetIdString().All(char.IsAscii) ? Encoding.UTF8 : Encoding.Unicode;
        Assert.Equal(expected, itemId.GetEncoding());
      });
    }

    [Theory]
    [InlineData("HeyI???mGrump", ItemId.HeyImGrump)]
    [InlineData("I???mNotSoGrump", ItemId.ImNotSoGrump)]
    [InlineData("Poisontoadeye", ItemId.PoisonToadEye)]
    [InlineData("SkilledResistMagic", ItemId.SkilledResistmagic)]
    public void OtherSpellingsFoundInSavesAreAccepted(string value, ItemId expected)
    {
      Assert.Equal(expected, value.ToItemId());
    }

    [Fact]
    public void UnknownItemIdIsRejectedWithItsName()
    {
      InvalidDataException exception = Assert.Throws<InvalidDataException>(() => "NotARealItem".ToItemId());

      Assert.Contains("NotARealItem", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryCategoryHasADescription()
    {
      Assert.All(Enum.GetValues<ItemCategory>(), category => Assert.False(string.IsNullOrWhiteSpace(category.GetDescription())));
      Assert.Equal("Keys/Recipes", ItemCategory.Key.GetDescription());
      Assert.Equal("Food", ItemCategory.Food.GetDescription());
    }
  }
}