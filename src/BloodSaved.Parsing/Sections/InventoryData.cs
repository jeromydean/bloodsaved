using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class InventoryData : ISerializableSection<InventoryData>
  {
    //the save groups items into these sets, in this order; skill shards are stored separately after them
    private static readonly IReadOnlyList<ItemCategory>[] s_inventorySets =
    [
      [ItemCategory.Weapon],
      [ItemCategory.Bullet],
      [ItemCategory.BodyArmor],
      [ItemCategory.HeadArmor],
      [ItemCategory.Accessory],
      [ItemCategory.Scarves],
      [ItemCategory.Potion, ItemCategory.Food],
      [ItemCategory.Materials, ItemCategory.Ingredients, ItemCategory.Seed],
      [ItemCategory.Key],
      [ItemCategory.Book],
      [ItemCategory.ConjureShards],
      [ItemCategory.ManipulativeShards],
      [ItemCategory.DirectionalShards],
      [ItemCategory.PassiveShards],
      [ItemCategory.FamiliarShards]
    ];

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
        saveReader.ReadTypedArrayProperty(SaveConstants.InventoryData, SaveConstants.ByteProperty, out int inventoryDataLength, out int inventoryDataCount);
        long inventoryDataCountOffset = saveReader.CurrentPosition - 4;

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

          while (inventorySetIndex < s_inventorySets.Length)
          {
            ItemId itemId = saveReader.ReadLengthPrefixedString().ToItemId();
            ItemCategory itemIdCategory = itemId.GetCategory();

            //verify the setIndexCategory and item category match
            if (!s_inventorySets[inventorySetIndex].Contains(itemIdCategory))
            {
              throw new InvalidDataException($"Item category ('{itemIdCategory}') does not match the inventory set category.");
            }

            inventoryData.Items.Add(ReadItem(saveReader, itemId));

            inventorySetCount++;
            if (inventorySetCount == inventorySetSize)
            {
              while (inventorySetIndex < s_inventorySets.Length)
              {
                inventorySetIndex++;
                if (inventorySetIndex < s_inventorySets.Length)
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
            inventoryData.Items.Add(ReadItem(saveReader, saveReader.ReadItemId(ItemCategory.SkillShards)));
          }
        }

        //0x04
        inventoryData._magicByte2 = saveReader.ReadByte();

        if (!saveReader.EndOfStream)
        {
          throw new InvalidDataException($"Expected end of 'InventoryData' section.");
        }

        saveReader.VerifyByteArrayLength(SaveConstants.InventoryData, inventoryDataCountOffset, inventoryDataLength, inventoryDataCount);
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

        foreach (IReadOnlyList<ItemCategory> inventorySet in s_inventorySets)
        {
          WriteItems(saveWriter, Items.Where(item => inventorySet.Contains(item.ItemId.GetCategory())));
        }

        saveWriter.Write(_magicByte1);

        WriteItems(saveWriter, Items.Where(item => item.ItemId.GetCategory() == ItemCategory.SkillShards));

        saveWriter.Write(_magicByte2);

        saveWriter.PatchByteArrayLength(inventoryDataLengthOffset, inventoryDataCountOffset);

        return saveWriter.ToArray();
      }
    }

    private static InventoryItem ReadItem(SaveReader saveReader, ItemId itemId)
    {
      return new InventoryItem
      {
        ItemId = itemId,
        Quantity = saveReader.ReadInt32(),
        Index = saveReader.ReadInt32(),
        FlagBytes = InventoryFlagBytes.Copy(saveReader.ReadBytes(InventoryFlagBytes.Size))
      };
    }

    private static void WriteItems(SaveWriter saveWriter, IEnumerable<InventoryItem> items)
    {
      List<InventoryItem> orderedItems = items.ToSaveOrder();
      saveWriter.Write(orderedItems.Count);
      for (int i = 0; i < orderedItems.Count; i++)
      {
        InventoryItem item = orderedItems[i];
        saveWriter.WriteItemId(item.ItemId);
        saveWriter.Write(item.Quantity);
        saveWriter.Write(i);
        //shards can't be eaten, so never write the flag that shows the eaten icon in game
        //earlier versions wrote the rank of skill shards over it, so this also repairs those saves
        saveWriter.Write(item.ItemId.GetCategory() >= ItemCategory.ConjureShards
          ? InventoryFlagBytes.WithoutEatenFlag(item.FlagBytes)
          : item.FlagBytes);
      }
    }
  }
}
