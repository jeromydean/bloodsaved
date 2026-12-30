using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class ShardPossession : ISerializableSection<ShardPossession>
  {
    //the save stores passive shards separately, after m_UpStatus
    private static readonly ItemCategory[] s_possessionCategories =
    [
      ItemCategory.ConjureShards,
      ItemCategory.DirectionalShards,
      ItemCategory.FamiliarShards,
      ItemCategory.ManipulativeShards
    ];

    private bool _shardIsUpperCase;

    public List<Shard> Shards { get; set; }

    public List<SkillShard> Skills { get; set; }

    public List<ShardAttribute> ShardAttributes { get; set; }

    public ShardPossession()
    {
      Shards = new List<Shard>();
      Skills = new List<SkillShard>();
      ShardAttributes = new List<ShardAttribute>();
    }

    public static ShardPossession Deserialize(SaveSection saveSection)
    {
      ShardPossession shardPossession = new ShardPossession();
      using (SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset))
      {
        saveReader.ReadTypedArrayProperty(SaveConstants.ShardPossession, SaveConstants.ByteProperty, out int shardPossessionLength, out int shardPossessionCount);
        long shardPossessionCountOffset = saveReader.CurrentPosition - 4;

        saveReader.VerifyAndReadLengthPrefixedString(SaveConstants.None);
        saveReader.VerifyNullPadBytes(4);

        foreach (ItemCategory category in s_possessionCategories)
        {
          shardPossession.ReadPossession(saveReader, category);
        }

        //skill shards
        {
          if (string.Equals(saveReader.PeekLengthPrefixedString(), SaveConstants.m_Skill))
          {
            saveReader.ReadMapProperty(SaveConstants.m_Skill, out _, out _, out _, out int m_SkillCount);
            for (int i = 0; i < m_SkillCount; i++)
            {
              ItemId itemId = saveReader.ReadItemId(ItemCategory.SkillShards);
              bool isOn = saveReader.ReadBoolProperty(SaveConstants.IsOn);

              //can be lowercase "shard" or "Shard"
              string shardString = saveReader.PeekLengthPrefixedString();
              if (string.Equals(shardString, SaveConstants.shard))
              {
                saveReader.ReadNameProperty(SaveConstants.shard);
              }
              else
              {
                saveReader.ReadNameProperty("Shard");
                shardPossession._shardIsUpperCase = true;
              }

              saveReader.ReadStructProperty(SaveConstants.PossessionData, out _, out _, out _);

              SkillShard skillShard = new SkillShard { Index = i, ItemId = itemId, IsOn = isOn };
              ReadPossessionData(saveReader, skillShard);
              shardPossession.Skills.Add(skillShard);

              saveReader.VerifyAndReadLengthPrefixedString(SaveConstants.None);
            }
          }
        }

        saveReader.ReadMapProperty(SaveConstants.m_UpStatus, out _, out _, out _, out int m_UpStatusCount);
        for (int i = 0; i < m_UpStatusCount; i++)
        {
          shardPossession.ShardAttributes.Add(new ShardAttribute
          {
            Name = saveReader.ReadLengthPrefixedString(),
            Value = saveReader.ReadSingle()
          });
        }

        shardPossession.ReadPossession(saveReader, ItemCategory.PassiveShards);

        saveReader.VerifyEndOfElement(SaveConstants.ShardPossession);
        saveReader.VerifyByteArrayLength(SaveConstants.ShardPossession, shardPossessionCountOffset, shardPossessionLength, shardPossessionCount);
      }
      return shardPossession;
    }

    public byte[] Serialize()
    {
      using (SaveWriter saveWriter = new SaveWriter())
      {
        saveWriter.WriteArrayProperty(SaveConstants.ShardPossession, SaveConstants.ByteProperty, out long shardPossessionLengthOffset, out long shardPossessionCountOffset);

        saveWriter.WriteLengthPrefixedString(SaveConstants.None);
        saveWriter.Write(0);

        foreach (ItemCategory category in s_possessionCategories)
        {
          WritePossession(saveWriter, category);
        }

        //skill shards
        {
          List<SkillShard> skillShards = Skills.Where(s => s.ItemId.GetCategory() == ItemCategory.SkillShards).ToSaveOrder();

          if (skillShards.Any())
          {
            saveWriter.WriteMapProperty(SaveConstants.m_Skill, SaveConstants.NameProperty,
              SaveConstants.StructProperty, out long m_SkillLengthOffset, out long m_SkillCountOffset, count: skillShards.Count);

            foreach (SkillShard skillShard in skillShards)
            {

              saveWriter.WriteItemId(skillShard.ItemId);
              saveWriter.WriteBoolProperty(SaveConstants.IsOn, skillShard.IsOn);

              saveWriter.WriteNameProperty(_shardIsUpperCase ? "Shard" : SaveConstants.shard, skillShard.ItemId);
              saveWriter.WriteStructProperty(SaveConstants.PossessionData, SaveConstants.PBShardPossessionData,
                Guid.Empty, out long possessionRawOffset);

              long possessionDataOffset = saveWriter.CurrentPosition;
              WritePossessionData(saveWriter, skillShard);
              saveWriter.PatchStructLength(possessionRawOffset, possessionDataOffset);

              saveWriter.WriteLengthPrefixedString(SaveConstants.None);
            }

            saveWriter.PatchMapLength(m_SkillLengthOffset, m_SkillCountOffset);
          }
        }

        //m_UpStatus
        {
          saveWriter.WriteMapProperty(SaveConstants.m_UpStatus, SaveConstants.ByteProperty,
            SaveConstants.FloatProperty, out long m_UpStatusLengthOffset, out long m_UpStatusCountOffset, count: ShardAttributes.Count);

          foreach (ShardAttribute shardAttribute in ShardAttributes)
          {
            saveWriter.WriteLengthPrefixedString(shardAttribute.Name);
            saveWriter.Write(shardAttribute.Value);
          }

          saveWriter.PatchMapLength(m_UpStatusLengthOffset, m_UpStatusCountOffset);
        }

        WritePossession(saveWriter, ItemCategory.PassiveShards);

        saveWriter.PatchByteArrayLength(shardPossessionLengthOffset, shardPossessionCountOffset);

        return saveWriter.ToArray();
      }
    }

    /// <summary>Reads the shards of one category. The save has no m_Possession for a category without shards.</summary>
    private void ReadPossession(SaveReader saveReader, ItemCategory category)
    {
      if (string.Equals(saveReader.PeekLengthPrefixedString(), SaveConstants.m_Possession))
      {
        saveReader.ReadMapProperty(SaveConstants.m_Possession, out _, out _, out _, out int count);
        for (int i = 0; i < count; i++)
        {
          Shard shard = new Shard { Index = i, ItemId = saveReader.ReadItemId(category) };
          ReadPossessionData(saveReader, shard);
          Shards.Add(shard);
        }
      }

      saveReader.VerifyAndReadLengthPrefixedString(SaveConstants.None);
      saveReader.VerifyNullPadBytes(4);
    }

    private void WritePossession(SaveWriter saveWriter, ItemCategory category)
    {
      List<Shard> shards = Shards.Where(s => s.ItemId.GetCategory() == category).ToSaveOrder();
      if (shards.Any())
      {
        saveWriter.WriteMapProperty(SaveConstants.m_Possession, SaveConstants.NameProperty,
          SaveConstants.StructProperty, out long lengthOffset, out long countOffset, count: shards.Count);

        foreach (Shard shard in shards)
        {
          saveWriter.WriteItemId(shard.ItemId);
          WritePossessionData(saveWriter, shard);
        }

        saveWriter.PatchMapLength(lengthOffset, countOffset);
      }

      saveWriter.WriteLengthPrefixedString(SaveConstants.None);
      saveWriter.Write(0);
    }

    private static void ReadPossessionData(SaveReader saveReader, Shard shard)
    {
      shard.Rank = saveReader.ReadIntProperty(SaveConstants.Rank);
      shard.Quantity = saveReader.ReadIntProperty(SaveConstants.Grade);
      shard.Equipped = saveReader.ReadBoolProperty(SaveConstants.Equipped);
      shard.GradeValue = saveReader.ReadFloatProperty(SaveConstants.GradeValue);
      shard.RankValue = saveReader.ReadFloatProperty(SaveConstants.RankValue);
      saveReader.VerifyAndReadLengthPrefixedString(SaveConstants.None);
    }

    private static void WritePossessionData(SaveWriter saveWriter, Shard shard)
    {
      saveWriter.WriteIntProperty(SaveConstants.Rank, shard.Rank);
      saveWriter.WriteIntProperty(SaveConstants.Grade, shard.Quantity);
      saveWriter.WriteBoolProperty(SaveConstants.Equipped, shard.Equipped);
      saveWriter.WriteFloatProperty(SaveConstants.GradeValue, shard.GradeValue);
      saveWriter.WriteFloatProperty(SaveConstants.RankValue, shard.RankValue);
      saveWriter.WriteLengthPrefixedString(SaveConstants.None);
    }
  }
}
