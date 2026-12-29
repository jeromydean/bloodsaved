using BloodSaved.Parsing.Models;
using BloodSaved.Parsing.Sections;

namespace BloodSaved.Parsing.Tests
{
  /// <summary>Runs over every story fixture, so a new fixture is covered as soon as it is added.</summary>
  public class SaveRoundTripTests
  {
    /// <summary>
    /// Saving without edits changes three known things: eaten flags on shards are cleared on purpose,
    /// two item ids get the spelling used by <see cref="Enums.ItemId"/>, and an all-zero m_ArtsExperience
    /// is added where only m_ArtsUseNum exists (PARSE-6). Anything else is a bug.
    /// </summary>
    [Theory]
    [MemberData(nameof(StoryFixtures.All), MemberType = typeof(StoryFixtures))]
    public void UneditedSaveOnlyHasTheKnownChanges(string sha256Hex)
    {
      RawSave original = RawSave.Load(sha256Hex);
      original.Replace("InventoryData", ClearShardEatenFlags(original.Get("InventoryData")));
      original.Replace("InventoryData", NormalizeItemIds(original.Get("InventoryData").Data));
      original.Replace("ShardPossession", NormalizeItemIds(original.Get("ShardPossession").Data));
      original.Replace("GameRecord", AddMissingArtsExperience(original.Get("GameRecord")));

      RawSave saved = SaveTestHelper.SaveToRaw(SaveTestHelper.LoadStory(sha256Hex));

      Assert.True(saved.HasValidChecksum);
      Assert.Equal(original.IsEncrypted, saved.IsEncrypted);
      Assert.Equal(original.Header, saved.Header);
      Assert.Equal(original.Sections.Select(section => section.Name), saved.Sections.Select(section => section.Name));
      Assert.Empty(SaveTestHelper.ChangedSections(original, saved));
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.All), MemberType = typeof(StoryFixtures))]
    public void SavingAReloadedSaveProducesTheSameBytes(string sha256Hex)
    {
      byte[] first = SaveTestHelper.SaveToBytes(SaveTestHelper.LoadStory(sha256Hex));
      byte[] second = SaveTestHelper.SaveToBytes(SaveTestHelper.LoadBytes(first));

      Assert.True(first.AsSpan().SequenceEqual(second));
    }

    [Theory]
    [MemberData(nameof(StoryFixtures.All), MemberType = typeof(StoryFixtures))]
    public void SavingTheSameSlotTwiceProducesTheSameBytes(string sha256Hex)
    {
      SaveSlot saveSlot = SaveTestHelper.LoadStory(sha256Hex);

      byte[] first = SaveTestHelper.SaveToBytes(saveSlot);
      byte[] second = SaveTestHelper.SaveToBytes(saveSlot);

      Assert.True(first.AsSpan().SequenceEqual(second));
    }

    /// <summary>
    /// A normal save copies the original bytes of these sections, which hides mistakes in their
    /// Serialize until a user edits something. This calls Serialize on every one of them.
    /// </summary>
    [Theory]
    [MemberData(nameof(StoryFixtures.All), MemberType = typeof(StoryFixtures))]
    public void SectionsThatAreNormallyCopiedSerializeToTheirOriginalBytes(string sha256Hex)
    {
      RawSave original = RawSave.Load(sha256Hex);

      AssertSerializesUnchanged(original, "m_RoomInfo", m_RoomInfo.Deserialize);
      AssertSerializesUnchanged(original, "m_Traverse", m_Traverse.Deserialize);
      AssertSerializesUnchanged(original, "VisitedArea", VisitedArea.Deserialize);
      AssertSerializesUnchanged(original, "ScenarioFlags", ScenarioFlags.Deserialize);
    }

    /// <summary>The game leaves out properties that still have their default value; Serialize always writes them.</summary>
    [Theory]
    [MemberData(nameof(StoryFixtures.All), MemberType = typeof(StoryFixtures))]
    public void QuestSectionsSerializeWithoutChangingExistingProperties(string sha256Hex)
    {
      RawSave original = RawSave.Load(sha256Hex);

      AssertKeepsExistingProperties(original, "EventListenerManager", EventListenerManager.Deserialize, "m_flagArray", "m_intArray");
      AssertKeepsExistingProperties(original, "GraveManager", GraveManager.Deserialize, "Graves");

      //QuestData reads only the first accepted quest (QUEST-2), so saves with more can't round-trip yet
      RawProperty? accepted = original.Find("QuestData") is RawProperty questData
        ? RawSave.ParsePropertyList(questData.Data).SingleOrDefault(property => property.Name == "Accepted")
        : null;
      if (accepted == null || BitConverter.ToInt32(accepted.Value, 0) == 1)
      {
        AssertKeepsExistingProperties(original, "QuestData", QuestData.Deserialize, "Done");
      }
    }

    private static void AssertKeepsExistingProperties<T>(
      RawSave save,
      string sectionName,
      Func<SaveSection, T> deserialize,
      params string[] mayBeAdded)
      where T : ISerializableSection<T>
    {
      RawProperty? section = save.Find(sectionName);
      if (section == null)
      {
        return;
      }

      byte[] serialized = deserialize(new SaveSection { Name = section.Name, Type = section.Type, Data = section.Data }).Serialize();
      List<RawProperty> before = RawSave.ParsePropertyList(section.Data);
      List<RawProperty> after = RawSave.ParsePropertyList(serialized);

      Assert.All(before, property => Assert.Equal(property.Data, after.Single(other => other.Name == property.Name).Data));
      Assert.All(after.ExceptBy(before.Select(property => property.Name), property => property.Name), added =>
      {
        Assert.Contains(added.Name, mayBeAdded);
        Assert.All(added.Value[4..], value => Assert.Equal(0, value));
      });
    }

    private static void AssertSerializesUnchanged<T>(RawSave save, string sectionName, Func<SaveSection, T> deserialize)
      where T : ISerializableSection<T>
    {
      RawProperty? section = save.Find(sectionName);
      if (section == null)
      {
        return;
      }

      byte[] serialized = deserialize(new SaveSection { Name = section.Name, Type = section.Type, Data = section.Data }).Serialize();
      Assert.True(section.Data.AsSpan().SequenceEqual(serialized), $"{sectionName} changed ({section.Data.Length} bytes before, {serialized.Length} after).");
    }

    private static byte[] ClearShardEatenFlags(RawProperty inventory)
    {
      const int equipmentSlotCount = 129;
      const int itemSetCount = 15;
      const int firstShardSet = 10;

      byte[] data = [.. inventory.Data];
      int offset = inventory.ValueOffset + 4;
      for (int i = 0; i < equipmentSlotCount; i++)
      {
        RawSave.ReadString(data, ref offset);
      }

      for (int set = 0; set < itemSetCount; set++)
      {
        ReadItems(data, ref offset, clearEatenFlag: set >= firstShardSet);
      }

      offset++;
      ReadItems(data, ref offset, clearEatenFlag: true);//skill shards
      Assert.Equal(data.Length - 1, offset);
      return data;
    }

    private static byte[] NormalizeItemIds(byte[] section)
    {
      byte[] data = [.. section];
      ReplaceAll(data, "Poisontoadeye\0"u8, "PoisonToadEye\0"u8);
      ReplaceAll(data, "SkilledResistMagic\0"u8, "SkilledResistmagic\0"u8);
      return data;
    }

    private static void ReplaceAll(Span<byte> data, ReadOnlySpan<byte> oldValue, ReadOnlySpan<byte> newValue)
    {
      int index;
      while ((index = data.IndexOf(oldValue)) >= 0)
      {
        newValue.CopyTo(data[index..]);
      }
    }

    private static byte[] AddMissingArtsExperience(RawProperty gameRecord)
    {
      List<byte[]> properties = [];
      foreach (RawProperty property in RawSave.ParsePropertyList(gameRecord.Data))
      {
        if (property.Name != "PCInfo")
        {
          properties.Add(property.Data);
          continue;
        }

        List<RawProperty> pcInfo = RawSave.ParseStruct(property);
        List<byte[]> pcInfoData = pcInfo.Select(inner => inner.Data).ToList();
        int useIndex = pcInfo.FindIndex(inner => inner.Name == "m_ArtsUseNum");
        if (useIndex >= 0 && pcInfo.All(inner => inner.Name != "m_ArtsExperience"))
        {
          pcInfoData.Insert(useIndex + 1, RawBytes.ArrayProperty("m_ArtsExperience", "IntProperty", 48, new byte[48 * 4]));
        }

        properties.Add(RawBytes.StructProperty("PCInfo", "PBPCRecord", [.. pcInfoData]));
      }

      return RawBytes.PropertyListSection("GameRecord", [.. properties]);
    }

    private static void ReadItems(byte[] data, ref int offset, bool clearEatenFlag)
    {
      int count = BitConverter.ToInt32(data, offset);
      offset += 4;
      for (int i = 0; i < count; i++)
      {
        RawSave.ReadString(data, ref offset);
        offset += 8;//quantity and index
        if (clearEatenFlag)
        {
          data.AsSpan(offset, 4).Clear();
        }

        offset += 16;
      }
    }
  }
}