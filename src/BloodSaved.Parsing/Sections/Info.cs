using System.Text;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing.Sections
{
  public class Info : ISerializableSection<Info>
  {
    private List<SaveSection> _saveSections;
    //Debug.WriteLine($"Info - name='{name}', type='{type}'");
    //Info - name='Version', type='IntProperty'
    //Info - name='SlotName', type='StrProperty'
    //Info - name='DateTime', type='StructProperty'
    //Info - name='RoomID', type='NameProperty'
    //Info - name='AreaID', type='NameProperty'
    //Info - name='Level', type='IntProperty'
    //Info - name='MapCompleteness', type='FloatProperty'
    //Info - name='GameLevel', type='ByteProperty'
    //Info - name='EPBGameLevel', type='
    //Info - name='TotalKills', type='IntProperty'
    //Info - name='TotalCoins', type='IntProperty'
    //Info - name='TotalPlaySec', type='FloatProperty'
    //Info - name='GameModeType', type='ByteProperty'
    //Info - name='EPBGameModeType', type='
    //Info -name='TrueEndCount', type='IntProperty'
    //Info - name='BadEndCount', type='IntProperty'
    //Info - name='CanInherite', type='BoolProperty'
    //Info - name='SavedToDisk', type='BoolProperty'
    //Info - name='HasDLCs', type='ArrayProperty'

    public int Version
    {
      get;
      private set;
    }

    public int TotalCoins
    {
      get;
      set;
    }

    public string? SlotName
    {
      get;
      private set;
    }

    public EPBGameLevel EPBGameLevel
    {
      get;
      set;
    }

    public EPBGameModeType EPBGameModeType
    {
      get;
      set;
    }

    /// <summary>The character being played. Normal Miriam saves leave the property out, so Miriam is the default.</summary>
    public EPBGameModePlayer PlayerType
    {
      get;
      private set;
    }

    public Info()
    {
      _saveSections = new List<SaveSection>();
    }

    public static Info Deserialize(SaveSection saveSection)
    {
      Info info = new Info();
      using (SaveReader saveReader = new SaveReader(saveSection.Data, saveSection.StartOffset))
      {
        saveReader.ReadStructProperty("Info", out _, out int infoLength, out _);

        while (true)
        {
          if (!saveReader.TryPeekProperty(out string name, out string type))
          {
            break;
          }

          if (string.Equals(name, "EPBGameLevel"))
          {
            saveReader.VerifyAndReadLengthPrefixedString("EPBGameLevel");
            saveReader.ReadByte();
            info.EPBGameLevel = ReadEnumValue<EPBGameLevel>(saveReader);
          }
          else if (string.Equals(name, "EPBGameModeType"))
          {
            saveReader.VerifyAndReadLengthPrefixedString("EPBGameModeType");
            saveReader.ReadByte();
            info.EPBGameModeType = ReadEnumValue<EPBGameModeType>(saveReader);
          }
          else
          {
            switch (type)
            {
              case "IntProperty" when string.Equals(name, "Version", StringComparison.OrdinalIgnoreCase):
                info.Version = saveReader.ReadIntProperty(name);
                break;
              case "IntProperty" when string.Equals(name, "TotalCoins", StringComparison.OrdinalIgnoreCase):
                info.TotalCoins = saveReader.ReadIntProperty(name);
                break;
              case "IntProperty":
                saveReader.ReadIntProperty(name);
                break;
              case "StrProperty":
                saveReader.ReadStrProperty(name);
                break;
              case "NameProperty":
                saveReader.ReadNameProperty(name);
                break;
              case "FloatProperty":
                saveReader.ReadFloatProperty(name);
                break;
              //the values of these two are read above, as if they were properties of their own
              case SaveConstants.ByteProperty when name is "GameLevel" or "GameModeType":
                saveReader.ReadByteProperty(name);
                break;
              case SaveConstants.ByteProperty when string.Equals(name, SaveConstants.PlayerType, StringComparison.Ordinal):
                info.PlayerType = saveReader.ReadEnumByteProperty<EPBGameModePlayer>(name);
                break;
              case SaveConstants.ByteProperty:
                saveReader.SkipByteProperty(name);
                break;
              case "BoolProperty":
                saveReader.ReadBoolProperty(name);
                break;
              case "EnumProperty":
                saveReader.ReadEnumProperty(name, out string enumType, out string enumValue);
                break;
              case SaveConstants.ArrayProperty:
                saveReader.SkipArrayProperty(name);
                break;
              case SaveConstants.StructProperty:
                saveReader.SkipStructProperty(name);
                break;
              default:
                throw saveReader.UnexpectedPropertyType(SaveConstants.Info, name, type,
                  SaveConstants.IntProperty, "StrProperty", SaveConstants.NameProperty, SaveConstants.FloatProperty, SaveConstants.ByteProperty, SaveConstants.BoolProperty, "EnumProperty", SaveConstants.ArrayProperty, SaveConstants.StructProperty);
            }
          }

          info._saveSections.Add(saveReader.CloneSectionFromCheckpoint(name, type));
        }

        saveReader.VerifyEndOfElement(SaveConstants.Info);
      }

      return info;
    }

    private static TEnum ReadEnumValue<TEnum>(SaveReader saveReader)
      where TEnum : struct, Enum
    {
      string prefix = $"{typeof(TEnum).Name}::";
      long valueOffset = saveReader.CurrentPosition;
      string value = saveReader.ReadLengthPrefixedString();
      if (!Enum.TryParse(value.Replace(prefix, string.Empty), out TEnum result))
      {
        throw saveReader.Unexpected($"Expected {prefix}{{{string.Join(", ", Enum.GetNames<TEnum>())}}} but read '{value}'.", valueOffset);
      }

      return result;
    }

    public byte[] Serialize()
    {
      //new games won't have the property set so we need to add it
      //let the writer write the data -- order doesn't seem to matter
      if (TotalCoins != 0
        && !_saveSections.Any(s => string.Equals(s.Name, "TotalCoins", StringComparison.OrdinalIgnoreCase)))
      {
        _saveSections.Add(new SaveSection
        {
          Name = "TotalCoins",
          Type = SaveConstants.IntProperty
        });
      }

      using (SaveWriter saveWriter = new SaveWriter())
      {
        saveWriter.WriteStructProperty("Info", "PBSaveGameDataInfo", Guid.Empty, out long infoLengthOffset);
        long infoContentOffset = saveWriter.CurrentPosition;

        foreach (SaveSection section in _saveSections)
        {
          if (string.Equals(section.Name, "TotalCoins"))
          {
            saveWriter.WriteIntProperty("TotalCoins", TotalCoins);
          }
          else if (string.Equals(section.Name, "GameLevel", StringComparison.Ordinal)
            && string.Equals(section.Type, SaveConstants.ByteProperty, StringComparison.Ordinal))
          {
            WriteGameLevelTag(saveWriter, section);
          }
          else if (string.Equals(section.Name, "EPBGameLevel"))
          {
            saveWriter.WriteLengthPrefixedString("EPBGameLevel");
            saveWriter.Write((byte)0x00);
            saveWriter.WriteLengthPrefixedString(EPBGameLevel.GetDescription());
          }
          else
          {
            saveWriter.Write(section.Data);
          }
        }

        saveWriter.WriteLengthPrefixedString(SaveConstants.None);

        saveWriter.PatchStructLength(infoLengthOffset, infoContentOffset);

        return saveWriter.ToArray();
      }
    }

    /// <summary>
    /// Writes the start of the GameLevel property. Its value is the EPBGameLevel section that follows,
    /// and the length stored here depends on which level that is.
    /// </summary>
    private void WriteGameLevelTag(SaveWriter saveWriter, SaveSection section)
    {
      //the section ends with the length (int32) and 4 more bytes
      const int lengthOffsetFromEnd = 8;

      saveWriter.Write(section.Data, 0, section.Data.Length - lengthOffsetFromEnd);
      saveWriter.Write(sizeof(int) + Encoding.UTF8.GetByteCount(EPBGameLevel.GetDescription()) + 1);
      saveWriter.Write(section.Data, section.Data.Length - sizeof(int), sizeof(int));
    }
  }
}