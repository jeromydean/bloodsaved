using System.Text;
using BloodSaved.Parsing.Enums;
using BloodSaved.Parsing.Extensions;
using BloodSaved.Parsing.Models;

namespace BloodSaved.Parsing
{
  internal class SaveReader : BinaryReader
  {
    private static readonly IReadOnlyList<byte> s_intPropertyBytes = [0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
    private static readonly IReadOnlyList<byte> s_floatPropertyBytes = [0x04, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];

    public long Checkpoint
    {
      get;
      private set;
    }

    public long CurrentPosition
    {
      get
      {
        return BaseStream.Position;
      }
    }

    public bool EndOfStream
    {
      get
      {
        return BaseStream.Position == BaseStream.Length;
      }
    }

    private readonly long _fileOffset;

    /// <param name="fileOffset">Where the input starts in the save file, so that errors can say where the problem is.</param>
    public SaveReader(byte[] input, long fileOffset = 0) : base(new MemoryStream(input))
    {
      _fileOffset = fileOffset;
    }

    /// <summary>Creates the error for data that isn't what the parser expects, with its place in the save file.</summary>
    /// <param name="position">Position in this reader of the unexpected data. The current position if left out.</param>
    public InvalidDataException Unexpected(string message, long? position = null)
    {
      return new InvalidDataException($"{message} File offset: 0x{_fileOffset + (position ?? CurrentPosition):X}.");
    }

    /// <summary>Creates the error for the property last peeked at, when its type isn't one the section can read.</summary>
    public InvalidDataException UnexpectedPropertyType(string sectionName, string propertyName, string type, params string[] expectedTypes)
    {
      return Unexpected($"Property '{propertyName}' in {sectionName} has type '{type}', expected one of: {string.Join(", ", expectedTypes)}.", Checkpoint);
    }

    public Header ReadHeader()
    {
      Header header = new Header
      {
        SaveVersion = ReadUInt32(),
        PackageFileVersion = ReadUInt32(),
        Version = ReadUInt32(),
        EngineMajor = ReadUInt16(),
        EngineMinor = ReadUInt16(),
        EnginePatch = ReadUInt16(),
        EngineChangeList = ReadUInt32(),
        Branch = ReadNullTerminatedString(),
        CustomVersionFormat = ReadUInt32(),
      };
      uint customVersionLen = ReadUInt32();
      for (int cv = 0; cv < customVersionLen; cv++)
      {
        header.CustomVersions.Add(new CustomVersion
        {
          Id = ReadGuid(),
          Version = ReadUInt32()
        });
      }
      return header;
    }

    public void SetCheckpoint()
    {
      Checkpoint = BaseStream.Position;
    }

    public void Reset()
    {
      BaseStream.Position = Checkpoint;
    }

    public byte[] CloneFromCheckpoint()
    {
      long currentOffset = BaseStream.Position;
      BaseStream.Position = Checkpoint;
      return ReadBytes((int)(currentOffset - Checkpoint));
    }

    /// <summary>
    /// Sets the checkpoint and looks at the next property without reading past it. Returns false at the
    /// "None" that ends a property list, which is then already read.
    /// </summary>
    public bool TryPeekProperty(out string name, out string type)
    {
      SetCheckpoint();
      name = ReadLengthPrefixedString();
      if (string.Equals(name, SaveConstants.None, StringComparison.Ordinal))
      {
        type = string.Empty;
        return false;
      }

      type = ReadLengthPrefixedString();
      Reset();
      return true;
    }

    /// <summary>Returns everything read since the checkpoint, so it can be written back unchanged.</summary>
    public SaveSection CloneSectionFromCheckpoint(string name, string type)
    {
      return new SaveSection
      {
        Name = name,
        Type = type,
        StartOffset = Checkpoint,
        EndOffset = CurrentPosition,
        Data = CloneFromCheckpoint()
      };
    }

    public void Skip(int count)
    {
      BaseStream.Position += count;
    }

    public void SkipArrayProperty(string propertyName)
    {
      ReadArrayProperty(propertyName, out _, out int length, out _);
      Skip(length - 4);//the length includes 4 bytes for the count
    }

    public void SkipMapProperty(string propertyName)
    {
      ReadMapProperty(propertyName, out _, out _, out int length, out _);
      Skip(length - 8);//the length includes 4 null pad bytes and 4 bytes for the count
    }

    public void SkipStructProperty(string propertyName)
    {
      ReadStructProperty(propertyName, out _, out int length, out _);
      Skip(length);
    }

    /// <summary>
    /// Skips a property that QuestData, GraveManager or EventListenerManager doesn't parse. These sections lose
    /// skipped data when they are written again, so types not listed here are rejected.
    /// </summary>
    public void SkipProperty(string propertyName, string type, string sectionName)
    {
      switch (type)
      {
        case SaveConstants.ArrayProperty:
          SkipArrayProperty(propertyName);
          break;
        case SaveConstants.StructProperty:
          SkipStructProperty(propertyName);
          break;
        case SaveConstants.BoolProperty:
          ReadBoolProperty(propertyName);
          break;
        case SaveConstants.NameProperty:
          ReadNameProperty(propertyName);
          break;
        case SaveConstants.IntProperty:
          ReadIntProperty(propertyName);
          break;
        default:
          throw UnexpectedPropertyType(sectionName, propertyName, type,
            SaveConstants.ArrayProperty, SaveConstants.StructProperty, SaveConstants.BoolProperty, SaveConstants.NameProperty, SaveConstants.IntProperty);
      }
    }

    public string ReadNullTerminatedString()
    {
      return ReadNullTerminatedString(Encoding.UTF8);
    }

    public string ReadNullTerminatedString(Encoding encoding)
    {
      List<byte> strBytes = new List<byte>();
      byte b;
      while ((b = ReadByte()) != 0x00)
      {
        strBytes.Add(b);
      }
      return encoding.GetString(strBytes.ToArray());
    }

    public string PeekLengthPrefixedString()
    {
      long currentOffset = CurrentPosition;
      string value = ReadLengthPrefixedString();
      BaseStream.Position = currentOffset;
      return value;
    }

    public string ReadLengthPrefixedString()
    {
      int stringLength = ReadInt32();
      bool isUnicode = stringLength < 0;
      stringLength = isUnicode ? (-1 * stringLength) * 2 : stringLength;

      string value = isUnicode
        ? Encoding.Unicode.GetString(ReadBytes(stringLength)).TrimEnd('\0')
        : Encoding.UTF8.GetString(ReadBytes(stringLength)).TrimEnd('\0');

      return value;
    }

    /// <summary>Reads an item id. An unknown one is rejected.</summary>
    public ItemId ReadItemId()
    {
      long itemOffset = CurrentPosition;
      string value = ReadLengthPrefixedString();
      try
      {
        return value.ToItemId();
      }
      catch (InvalidDataException ex)
      {
        throw Unexpected(ex.Message, itemOffset);
      }
    }

    /// <summary>Reads an item id and checks that it belongs to the category the save stores it under.</summary>
    public ItemId ReadItemId(ItemCategory expectedCategory)
    {
      long itemOffset = CurrentPosition;
      ItemId itemId = ReadItemId();
      ItemCategory itemIdCategory = itemId.GetCategory();
      if (itemIdCategory != expectedCategory)
      {
        throw Unexpected($"Item category ('{itemIdCategory}') does not match the inventory set category ('{expectedCategory}').", itemOffset);
      }

      return itemId;
    }

    public Guid ReadGuid()
    {
      return new Guid(ReadBytes(16));
    }

    public void ReadStructProperty(string propertyName,
      out string structName,
      out int length,
      out Guid structId)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.StructProperty);
      length = ReadInt32();
      VerifyNullPadBytes(4);
      structName = ReadLengthPrefixedString();
      structId = ReadGuid();
      VerifyNullPadBytes(1);
    }

    public DateTime ReadDateTimeStructProperty(string propertyName)
    {
      ReadStructProperty(propertyName, out _, out _, out _);
      int year = ReadIntProperty("Year");
      int month = ReadIntProperty("Month");
      int day = ReadIntProperty("Day");
      int hour = ReadIntProperty("Hour");
      int minute = ReadIntProperty("Minute");
      int second = ReadIntProperty("Second");
      VerifyAndReadLengthPrefixedString(SaveConstants.None);
      return DateTime.SpecifyKind(new DateTime(year, month, day, hour, minute, second), DateTimeKind.Local);
    }

    public string ReadStrProperty(string propertyName)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString("StrProperty");

      int strPropertyLength = ReadInt32();
      VerifyNullPadBytes(5);
      return ReadLengthPrefixedString();
    }

    public void ReadEnumProperty(string propertyName, out string enumType, out string enumValue)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString("EnumProperty");
      int length = ReadInt32();
      VerifyNullPadBytes(4);
      enumType = ReadLengthPrefixedString();
      VerifyNullPadBytes(1);
      enumValue = ReadLengthPrefixedString();
    }

    public int ReadIntProperty(string propertyName)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.IntProperty);

      long tagOffset = CurrentPosition;
      byte[] intTypeData = ReadBytes(9);
      if (!Enumerable.SequenceEqual(s_intPropertyBytes, intTypeData))
      {
        throw Unexpected($"Expected {{{s_intPropertyBytes.ToArray().ToHexString()}}} before the value of int property '{propertyName}' but read {{{intTypeData.ToHexString()}}}.", tagOffset);
      }

      return ReadInt32();
    }

    public bool ReadBoolProperty(string propertyName)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.BoolProperty);
      return ReadBytes(10).Any(b => b != 0);
    }

    public string ReadNameProperty(string propertyName)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.NameProperty);
      int namePropertyLength = ReadInt32();
      VerifyNullPadBytes(5);
      return ReadLengthPrefixedString();
    }

    public void ReadMapProperty(string propertyName,
      out string keyType,
      out string valueType,
      out int length,
      out int count)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.MapProperty);
      length = ReadInt32();
      VerifyNullPadBytes(4);
      keyType = ReadLengthPrefixedString();
      valueType = ReadLengthPrefixedString();
      VerifyNullPadBytes(5);
      count = ReadInt32();
    }

    public void ReadArrayProperty(string propertyName,
      out string arrayPropertyType,
      out int length,
      out int count)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.ArrayProperty);
      length = ReadInt32();
      VerifyNullPadBytes(4);
      arrayPropertyType = ReadLengthPrefixedString();
      VerifyNullPadBytes(1);
      count = ReadInt32();
    }

    /// <summary>Reads the start of an array property and checks its element type.</summary>
    public void ReadTypedArrayProperty(string propertyName,
      string expectedArrayType,
      out int length,
      out int count)
    {
      ReadArrayProperty(propertyName, out string arrayType, out length, out count);
      if (!string.Equals(arrayType, expectedArrayType, StringComparison.Ordinal))
      {
        throw Unexpected($"{propertyName} array type of '{arrayType}' is not correct, expected {expectedArrayType}.");
      }
    }

    public List<string> ReadNameArrayProperty(string propertyName)
    {
      ReadTypedArrayProperty(propertyName, SaveConstants.NameProperty, out int length, out int count);
      long arrayEnd = CurrentPosition - 4 + length;

      List<string> values = [];
      for (int i = 0; i < count; i++)
      {
        values.Add(ReadLengthPrefixedString());
      }

      BaseStream.Position = arrayEnd;
      return values;
    }

    public bool[] ReadBoolArrayProperty(string propertyName)
    {
      ReadTypedArrayProperty(propertyName, SaveConstants.BoolProperty, out _, out int count);

      bool[] values = new bool[count];
      for (int i = 0; i < count; i++)
      {
        values[i] = ReadByte() != 0;
      }

      return values;
    }

    /// <summary>Reads array elements only; the start of the array property must already be read.</summary>
    public int[] ReadInt32Values(int count)
    {
      int[] values = new int[count];
      for (int i = 0; i < count; i++)
      {
        values[i] = ReadInt32();
      }

      return values;
    }

    /// <summary>Skips a byte property including its value, which <see cref="ReadByteProperty"/> leaves unread.</summary>
    public void SkipByteProperty(string propertyName)
    {
      ReadBytePropertyTag(propertyName, out _, out int length);
      Skip(length);
    }

    /// <summary>Reads a byte property that holds a value of an enum with the same names as in the game.</summary>
    public TEnum ReadEnumByteProperty<TEnum>(string propertyName)
      where TEnum : struct, Enum
    {
      string expectedEnumType = typeof(TEnum).Name;
      ReadBytePropertyTag(propertyName, out string enumType, out int length);
      if (!string.Equals(enumType, expectedEnumType, StringComparison.Ordinal))
      {
        throw Unexpected($"{propertyName} enum type of '{enumType}' is not correct, expected {expectedEnumType}.");
      }

      long valueOffset = CurrentPosition;
      string value = ReadLengthPrefixedString();
      if (CurrentPosition - valueOffset != length)
      {
        throw Unexpected($"{propertyName} has invalid length specified, specified={length}, actual={CurrentPosition - valueOffset}.", valueOffset);
      }

      string prefix = $"{expectedEnumType}::";
      string? name = Enum.GetNames<TEnum>().SingleOrDefault(name => string.Equals($"{prefix}{name}", value, StringComparison.Ordinal));
      if (name == null)
      {
        throw Unexpected($"Expected a {propertyName} value of {prefix}{{{string.Join(", ", Enum.GetNames<TEnum>())}}} but read '{value}'.", valueOffset);
      }

      return Enum.Parse<TEnum>(name);
    }

    private void ReadBytePropertyTag(string propertyName, out string enumType, out int length)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.ByteProperty);
      length = ReadInt32();
      VerifyNullPadBytes(4);
      enumType = ReadLengthPrefixedString();
      VerifyNullPadBytes(1);
    }

    public byte[] ReadByteProperty(string propertyName)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString("ByteProperty");
      return ReadBytes(8);
    }

    public float ReadFloatProperty(string propertyName)
    {
      VerifyAndReadLengthPrefixedString(propertyName);
      VerifyAndReadLengthPrefixedString(SaveConstants.FloatProperty);
      long tagOffset = CurrentPosition;
      byte[] floatTypeData = ReadBytes(9);
      if (!Enumerable.SequenceEqual(s_floatPropertyBytes, floatTypeData))
      {
        throw Unexpected($"Expected {{{s_floatPropertyBytes.ToArray().ToHexString()}}} before the value of float property '{propertyName}' but read {{{floatTypeData.ToHexString()}}}.", tagOffset);
      }
      return ReadSingle();
    }

    public void VerifyAndReadLengthPrefixedString(string expectedValue)
    {
      long valueOffset = CurrentPosition;
      string actualValue = ReadLengthPrefixedString();
      if (!string.Equals(expectedValue, actualValue))
      {
        throw Unexpected($"Expected '{expectedValue}' but read '{actualValue}'.", valueOffset);
      }
    }

    public void VerifyEndOfElement(string elementName)
    {
      if (!EndOfStream)
      {
        throw Unexpected($"Expected end of '{elementName}' element.");
      }
    }

    /// <summary>Checks the length stored for an array, which covers everything from its count to the current position.</summary>
    public void VerifyArrayLength(string sectionName, long countOffset, int length)
    {
      int actualLength = (int)(CurrentPosition - countOffset);
      if (actualLength != length)
      {
        throw Unexpected($"{sectionName} section has invalid length specified, specifed={length}, actual={actualLength}.", countOffset);
      }
    }

    /// <summary>Checks the length and count stored for a byte array. The count doesn't include its own 4 bytes.</summary>
    public void VerifyByteArrayLength(string sectionName, long countOffset, int length, int count)
    {
      VerifyArrayLength(sectionName, countOffset, length);
      if (length - 4 != count)
      {
        throw Unexpected($"{sectionName} section has invalid count specified, specifed={count}, actual={(length - 4)}.", countOffset);
      }
    }

    public void VerifyNullPadBytes(int count)
    {
      long bytesOffset = CurrentPosition;
      byte[] bytes = ReadBytes(count);
      if (!bytes.All(b => b == 0))
      {
        throw Unexpected($"Expected {count} null bytes, read {{{bytes.ToHexString()}}}.", bytesOffset);
      }
    }
  }
}