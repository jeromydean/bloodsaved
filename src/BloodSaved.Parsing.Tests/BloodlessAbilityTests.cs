using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Tests
{
  public class BloodlessAbilityTests
  {
    [Fact]
    public void EveryAbilityHasItsOwnMaterial()
    {
      Assert.Equal(53, BloodlessAbilities.All.Count);
      Assert.Equal(53, BloodlessAbilities.All.Select(ability => ability.Id).Distinct(StringComparer.Ordinal).Count());
      Assert.Equal(53, BloodlessAbilities.All.Select(ability => ability.Material).Distinct().Count());
      Assert.All(BloodlessAbilities.All, ability => Assert.Equal(ItemCategory.Materials, ability.Material.GetCategory()));
    }

    [Fact]
    public void AbilitiesInASaveAreFoundByTheirMaterials()
    {
      //sliding, Scarlet Thrust, an MND upgrade and Guillotine Umbrella were picked up in the game
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);

      Assert.Empty(MaterialsOf(SaveTestHelper.LoadStory(TestSavePaths.StorySaves.StartOfNormalBloodlessGame)));
      Assert.Equal(
        ["GUILLOTINE_UMBRELLA", "MND_UP_1", "SCARLET_THRUST", "SLIDE"],
        MaterialsOf(saveSlot).Select(material => BloodlessAbilities.All.Single(ability => ability.Material == material).Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void RemovingAnAbilityRemovesOnlyItsMaterial()
    {
      SaveSlot original = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);

      saveSlot.SetBloodlessAbility(Find("SCARLET_THRUST"), isUnlocked: false);
      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);

      Assert.Equal(MaterialsOf(original).Where(material => material != ItemId.Obsidian), MaterialsOf(reloaded));
      Assert.Equal(["InventoryData"], SaveTestHelper.ChangedSections(RawSave.Load(TestSavePaths.StorySaves.BloodlessWithAbilities), SaveTestHelper.SaveToRaw(saveSlot)));
    }

    [Fact]
    public void AddedAbilitiesAreStoredLikeTheOnesTheGameWrote()
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);
      byte[] gameFlags = saveSlot.Inventory.Items.Single(item => item.ItemId == ItemId.Obsidian).FlagBytes;

      foreach (BloodlessAbility ability in BloodlessAbilities.All)
      {
        saveSlot.SetBloodlessAbility(ability, isUnlocked: true);
      }

      SaveSlot reloaded = SaveTestHelper.Reload(saveSlot);
      InventoryItem[] materials = reloaded.Inventory.Items.Where(item => item.ItemId.GetCategory() == ItemCategory.Materials).ToArray();

      Assert.Equal(BloodlessAbilities.All.Select(ability => ability.Material).Order(), materials.Select(item => item.ItemId).Order());
      Assert.All(materials, item => Assert.Equal(1, item.Quantity));
      Assert.All(materials, item => Assert.Equal(gameFlags, item.FlagBytes));
      Assert.Equal(["InventoryData"], SaveTestHelper.ChangedSections(RawSave.Load(TestSavePaths.StorySaves.BloodlessWithAbilities), SaveTestHelper.SaveToRaw(saveSlot)));
    }

    [Fact]
    public void UnlockingAnAbilityThatIsAlreadyUnlockedChangesNothing()
    {
      byte[] expected = SaveTestHelper.SaveToBytes(SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities));
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.BloodlessWithAbilities);

      saveSlot.SetBloodlessAbility(Find("SCARLET_THRUST"), isUnlocked: true);

      Assert.Equal(expected, SaveTestHelper.SaveToBytes(saveSlot));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AbilitiesOfAnotherCharacterCanNotBeChanged(bool isUnlocked)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(TestSavePaths.StorySaves.DenOfBehemoths);
      ItemId[] before = MaterialsOf(saveSlot);

      Assert.Throws<InvalidOperationException>(() => saveSlot.SetBloodlessAbility(Find("HIGH_JUMP"), isUnlocked));

      Assert.Equal(before, MaterialsOf(saveSlot));
    }

    private static BloodlessAbility Find(string id)
    {
      return BloodlessAbilities.All.Single(ability => ability.Id == id);
    }

    private static ItemId[] MaterialsOf(SaveSlot saveSlot)
    {
      return saveSlot.Inventory.Items
        .Where(item => item.ItemId.GetCategory() == ItemCategory.Materials)
        .Select(item => item.ItemId)
        .ToArray();
    }
  }
}