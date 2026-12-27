using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class InventoryData : ISerializableSection<InventoryData>
  {
    private byte _magicByte1;
    private byte _magicByte2;

    public string[] EquippedItems { get; set; }

    public List<InventoryItem> Items { get; private set; }

    public InventoryData()
    {
      EquippedItems = new string[129];
      Items = new List<InventoryItem>();
    }

    public static InventoryData Deserialize(SaveSection saveSection)
    {
      InventoryData inventoryData = new InventoryData();
      using (SaveReader saveReader = new SaveReader(saveSection.Data))
      {
        saveReader.ReadArrayProperty(SaveConstants.InventoryData, out string inventoryDataArrayType, out int inventoryDataLength, out int inventoryDataCount);
        long inventoryDataCountOffset = saveReader.CurrentPosition - 4;

        if (!string.Equals(inventoryDataArrayType, SaveConstants.ByteProperty))
        {
          throw new InvalidDataException($"InventoryData array type of '{inventoryDataArrayType}' is not correct, expected ByteProperty.");
        }

        //equipped list
        {
          //yes, it took a lot of trial and error to finally realize 129 is the magic number here
          //tested on both PC and PS4 saves
          for (int i = 0; i < 129; i++)
          {
            inventoryData.EquippedItems[i] = saveReader.ReadLengthPrefixedString();
          }
        }

        //inventory
        {
          int inventorySetIndex = 0;
          int inventorySetCount = 0;
          int inventorySetSize = saveReader.ReadInt32();

          while (inventorySetIndex < 15)
          {
            HashSet<ItemCategory> setIndexCategories = new HashSet<ItemCategory>(new[] { (ItemCategory)inventorySetIndex });
            if (inventorySetIndex == 6)
            {
              setIndexCategories = new HashSet<ItemCategory>(new[] { ItemCategory.Potion, ItemCategory.Food });
            }
            else if (inventorySetIndex == 7)
            {
              setIndexCategories = new HashSet<ItemCategory>(new[] { ItemCategory.Materials, ItemCategory.Ingredients, ItemCategory.Seed });
            }
            else if (inventorySetIndex >= 8)
            {
              setIndexCategories = new HashSet<ItemCategory>(new[] { (ItemCategory)(inventorySetIndex + 3) });
            }

            ItemId itemId = saveReader.ReadLengthPrefixedString().ToItemId();
            ItemCategory itemIdCategory = itemId.GetCategory();

            //verify the setIndexCategory and item category match
            if (!setIndexCategories.Contains(itemIdCategory))
            {
              throw new InvalidDataException($"Item category ('{itemIdCategory}') does not match the inventory set category.");
            }

            inventoryData.Items.Add(new InventoryItem
            {
              ItemId = itemId,
              Quantity = saveReader.ReadInt32(),
              Index = saveReader.ReadInt32(),
              FlagBytes = InventoryFlagBytes.Copy(saveReader.ReadBytes(InventoryFlagBytes.Size))
            });

            inventorySetCount++;
            if (inventorySetCount == inventorySetSize)
            {
              while (inventorySetIndex < 15)
              {
                inventorySetIndex++;
                if (inventorySetIndex < 15)
                {
                  inventorySetSize = saveReader.ReadInt32();

                  if (inventorySetSize != 0)
                  {
                    inventorySetCount = 0;
                    break;
                  }
                }
              }
            }
          }
        }

        //normally 0x01
        inventoryData._magicByte1 = saveReader.ReadByte();

        //skill shards
        {
          int skillShardCount = saveReader.ReadInt32();
          for (int s = 0; s < skillShardCount; s++)
          {
            ItemId itemId = saveReader.ReadLengthPrefixedString().ToItemId();
            ItemCategory itemIdCategory = itemId.GetCategory();

            //verify the setIndexCategory and item category match
            if (ItemCategory.SkillShards != itemIdCategory)
            {
              throw new InvalidDataException($"Item category ('{itemIdCategory}') does not match the inventory set category ('{ItemCategory.SkillShards}').");
            }

            inventoryData.Items.Add(new InventoryItem
            {
              ItemId = itemId,
              Quantity = saveReader.ReadInt32(),
              Index = saveReader.ReadInt32(),
              FlagBytes = InventoryFlagBytes.Copy(saveReader.ReadBytes(InventoryFlagBytes.Size))
            });
          }
        }

        //0x04
        inventoryData._magicByte2 = saveReader.ReadByte();

        if (!saveReader.EndOfStream)
        {
          throw new InvalidDataException($"Expected end of 'InventoryData' section.");
        }

        int inventoryDataActualLength = (int)(saveReader.CurrentPosition - inventoryDataCountOffset);
        if (inventoryDataActualLength != inventoryDataLength)
        {
          throw new InvalidDataException($"InventoryData section has invalid length specified, specifed={inventoryDataLength}, actual={inventoryDataActualLength}.");
        }

        if (inventoryDataActualLength - 4 != inventoryDataCount)
        {
          throw new InvalidDataException($"InventoryData section has invalid count specified, specifed={inventoryDataCount}, actual={(inventoryDataActualLength - 4)}.");
        }
      }
      return inventoryData;
    }

    public byte[] Serialize()
    {
      using (SaveWriter saveWriter = new SaveWriter())
      {
        saveWriter.WriteArrayProperty(SaveConstants.InventoryData, SaveConstants.ByteProperty, out long inventoryDataLengthOffset, out long inventoryDataCountOffset);

        foreach (string equippedItem in EquippedItems)
        {
          saveWriter.WriteLengthPrefixedString(equippedItem);
        }

        for (int category = 0; category <= (int)ItemCategory.FamiliarShards; category++)
        {
          HashSet<ItemCategory> currentCategories = new HashSet<ItemCategory>(new[] { (ItemCategory)category });
          switch (category)
          {
            case 6:
              currentCategories = new HashSet<ItemCategory>(new[] { ItemCategory.Potion, ItemCategory.Food });
              break;
            case 8:
              currentCategories = new HashSet<ItemCategory>(new[] { ItemCategory.Materials, ItemCategory.Ingredients, ItemCategory.Seed });
              break;
          }

          List<InventoryItem> categoryItems = Items.Where(item => currentCategories.Contains(item.ItemId.GetCategory()))
            .OrderBy(item => item.Index).ThenBy(item => item.ItemId.ToString()).ToList();

          saveWriter.Write(categoryItems.Count());
          
          if (categoryItems.Any())
          {
            int currentItemIndex = 0;
            foreach (InventoryItem currentItem in categoryItems)
            {
              saveWriter.WriteItemId(currentItem.ItemId);
              saveWriter.Write(currentItem.Quantity);
              saveWriter.Write(currentItemIndex);
              //shards can't be eaten, so never write the flag that shows the eaten icon in game
              saveWriter.Write(currentItem.ItemId.GetCategory() >= ItemCategory.ConjureShards
                ? InventoryFlagBytes.WithoutEatenFlag(currentItem.FlagBytes)
                : currentItem.FlagBytes);

              currentItemIndex++;
            }
          }

          if (category == 6)
          {
            category++;
          }
          else if (category == 8)
          {
            category += 2;
          }
        }

        saveWriter.Write(_magicByte1);

        //skill shards
        {
          List<InventoryItem> skillShards = Items.Where(item => item.ItemId.GetCategory() == ItemCategory.SkillShards)
            .OrderBy(item => item.Index).ThenBy(item => item.ItemId.ToString()).ToList();
          saveWriter.Write(skillShards.Count);
          for (int s = 0; s < skillShards.Count; s++)
          {
            InventoryItem skillShard = skillShards[s];
            saveWriter.WriteItemId(skillShard.ItemId);
            saveWriter.Write(skillShard.Quantity);
            saveWriter.Write(s);
            //the rank and grade values are only stored in ShardPossession
            //earlier versions wrote the rank over the eaten flag, so clear it to repair those saves
            saveWriter.Write(InventoryFlagBytes.WithoutEatenFlag(skillShard.FlagBytes));
          }
        }

        saveWriter.Write(_magicByte2);

        //set length
        int inventoryDataLength = (int)(saveWriter.CurrentPosition - inventoryDataCountOffset);
        saveWriter.SetPosition(inventoryDataLengthOffset);
        saveWriter.Write(inventoryDataLength);
        saveWriter.SetPosition(inventoryDataCountOffset);
        saveWriter.Write(inventoryDataLength - 4);//count doesn't include it's own bytes

        return saveWriter.ToArray();
      }
    }
  }
}
